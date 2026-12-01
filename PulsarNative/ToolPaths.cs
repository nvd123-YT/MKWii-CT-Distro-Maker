using System.Diagnostics;

namespace Pulsar_Pack_Creator;

public static class ToolPaths
{
    private static readonly string ToolDirectory =
        Path.Combine(AppContext.BaseDirectory, "Tools");

    public static void PrepareEnvironment()
    {
        if (!Directory.Exists(ToolDirectory))
            return;

        string current = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        if (!current.Split(Path.PathSeparator).Contains(ToolDirectory, StringComparer.Ordinal))
            Environment.SetEnvironmentVariable("PATH", ToolDirectory + Path.PathSeparator + current);
    }

    public static string Get(string tool)
    {
        PrepareEnvironment();

        string candidate = Path.Combine(ToolDirectory, tool);
        if (OperatingSystem.IsWindows())
        {
            string windowsCandidate = candidate + ".exe";
            if (File.Exists(windowsCandidate))
                return windowsCandidate;
        }

        if (File.Exists(candidate))
            return candidate;

        // Allows developers to run from a terminal with the same tools installed in PATH.
        return tool;
    }

    public static ProcessStartInfo StartInfo(string tool, IEnumerable<string> arguments, string workingDirectory)
    {
        var info = new ProcessStartInfo
        {
            FileName = Get(tool),
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        foreach (string argument in arguments)
            info.ArgumentList.Add(argument);

        return info;
    }
}