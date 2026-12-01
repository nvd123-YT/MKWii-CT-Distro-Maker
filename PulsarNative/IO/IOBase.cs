using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Pulsar_Pack_Creator.IO;

public enum Result
{
    Success,
    AlreadyInUse,
    FileNotFound,
    NoDate,
    NoWiimmfi,
    NoModName,
    NoIcon,
    InvalidConfigFile,
    BadInfo,
    BadCups,
    BadText,
    BadBMG,
    BadFile,
    WBMGT,
    WIMGT,
    WSZST,
    UnknownError
}

public enum BMGIds : uint
{
    BMG_CUPS = 0x10000,
    BMG_TRACKS = 0x20000,
    BMG_AUTHORS = 0x30000
}

abstract class IOBase
{
    protected IOBase(MainWindow window)
    {
        parameters = window.parameters;
        ctsCupCount = window.ctsCupCount;
    }

    protected MainWindow.Parameters parameters;
    protected readonly ushort ctsCupCount;
    protected const int configMagic = 0x50554C53;
    protected const int infoMagic = 0x494E464F;
    protected const int cupsMagic = 0x43555053;
    protected const int textMagic = 0x54455854;
    protected const int fileMagic = 0x46494C45;
    protected const ulong bmgMagic = 0x4D455347626D6731;
    protected static string wiimmFolderPath = string.Empty;

    protected static readonly uint SECTIONCOUNT = 4;
    protected static readonly uint CONFIGVERSION = 3;
    protected static readonly uint INFOVERSION = 1;
    protected static readonly uint CUPSVERSION = 3;
    protected static readonly uint TEXTVERSION = 1;

    public string error = string.Empty;
    public static CancellationTokenSource cancelToken = new();

    protected Result RequestBMGAction(bool isEncode)
    {
        string workingDirectory = Path.GetFullPath("temp");
        var info = ToolPaths.StartInfo(
            "wbmgt",
            isEncode
                ? new[] { "encode", "BMG.txt" }
                : new[] { "decode", "bmg.bmg", "--no-header", "--export" },
            workingDirectory);

        using var process = new Process { StartInfo = info };
        process.Start();
        string stderr = process.StandardError.ReadToEnd();
        string stdout = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        error = string.IsNullOrWhiteSpace(stderr) ? stdout : stderr;
        return process.ExitCode == 0 ? Result.Success : Result.WBMGT;
    }

    public long RoundUp(long value, uint alignment) =>
        (value + (alignment - 1)) & ~(alignment - 1);

    public static void OpenDir(string path)
    {
        string command = OperatingSystem.IsMacOS() ? "open" :
            OperatingSystem.IsWindows() ? "explorer" : "xdg-open";
        var info = new ProcessStartInfo(command) { UseShellExecute = false };
        info.ArgumentList.Add(Path.GetFullPath(path));
        Process.Start(info);
    }

    public static string DisplayTimes(PulsarGame.TimeEntry[] entries, int idx)
    {
        var output = new StringBuilder();
        for (int i = 0; i < 11; i++)
        {
            PulsarGame.TimeEntry entry = entries[i + 11 * idx];
            if (entry.isActive == 0)
                break;

            string character = Enum.IsDefined(typeof(PulsarGame.MarioKartWii.CharacterId), entry.character)
                ? ((PulsarGame.MarioKartWii.CharacterId)entry.character).ToString()
                : "Unknown";
            string kart = Enum.IsDefined(typeof(PulsarGame.MarioKartWii.KartId), entry.kart)
                ? ((PulsarGame.MarioKartWii.KartId)entry.kart).ToString()
                : "Unknown";
            output.AppendLine($"{i + 1,2}. {entry.minutes}:{entry.seconds:00}.{entry.milliseconds:000} on {character} + {kart}");
        }
        return output.ToString();
    }

    public static T CreateSubCat<T>(byte[] raw, int offset) where T : struct
    {
        int size = Marshal.SizeOf(typeof(T));
        if (offset < 0 || offset + size > raw.Length)
            throw new InvalidDataException($"Pulsar config section extends beyond the file (offset {offset}, size {size}).");

        byte[] part = raw.Skip(offset).Take(size).ToArray();
        return PulsarGame.BytesToStruct<T>(part);
    }

    public static void ExtractDefaultTPLs()
    {
        Directory.CreateDirectory("temp");
        File.WriteAllBytes(Path.Combine("temp", "UIAssets.szs"), PulsarRes.UIAssets);

        RunTool("wszst", new[] { "extract", "UIAssets.szs" }, "temp");

        for (int i = 0; i < MainWindow.Cup.maxCupIcons; i++)
        {
            string template = Path.Combine("temp", "UIAssets.d", "button", "timg", $"icon_{i:D3}.tpl");
            string destination = Path.Combine("temp", $"{MainWindow.Cup.defaultNames[i]}.png");
            RunTool("wimgt", new[] { "decode", template, "--dest", destination, "-o" }, Environment.CurrentDirectory);
        }
    }

    protected static void RunTool(string tool, IEnumerable<string> arguments, string workingDirectory)
    {
        var info = ToolPaths.StartInfo(tool, arguments, Path.GetFullPath(workingDirectory));
        using var process = Process.Start(info) ?? throw new InvalidOperationException($"Could not start {tool}.");
        string stdout = process.StandardOutput.ReadToEnd();
        string stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"{tool} failed with exit code {process.ExitCode}: {stderr}{stdout}");
    }
}