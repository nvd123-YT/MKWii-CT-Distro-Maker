using System.Diagnostics;

namespace Pulsar_Pack_Creator;

public static class ToolPaths
{
    private static readonly string[] ToolDirectories =
    {
        Path.Combine(AppContext.BaseDirectory, "Tools"),
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Resources", "Tools"))
    };

    public static void PrepareEnvironment()
    {
        string current = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        var paths = ToolDirectories
            .Where(Directory.Exists)
            .Where(path => !current.Split(Path.PathSeparator).Contains(path, StringComparer.Ordinal))
            .ToArray();

        if (paths.Length > 0)
            Environment.SetEnvironmentVariable("PATH", string.Join(Path.PathSeparator, paths) + Path.PathSeparator + current);
    }

    public static string Get(string tool)
    {
        PrepareEnvironment();

        foreach (string directory in ToolDirectories)
        {
            string candidate = Path.Combine(directory, tool);
            if (OperatingSystem.IsWindows())
            {
                string windowsCandidate = candidate + ".exe";
                if (File.Exists(windowsCandidate))
                    return windowsCandidate;
            }

            if (File.Exists(candidate))
                return candidate;
        }

        // Allows development builds with Wiimm tools already installed in PATH.
        return tool;
    }

    public static bool Exists(string tool)
    {
        string resolved = Get(tool);
        if (Path.IsPathRooted(resolved))
            return File.Exists(resolved);

        foreach (string directory in ToolDirectories)
            if (File.Exists(Path.Combine(directory, resolved)))
                return true;

        return Environment.GetEnvironmentVariable("PATH")?
            .Split(Path.PathSeparator)
            .Any(directory => File.Exists(Path.Combine(directory, resolved))) == true;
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