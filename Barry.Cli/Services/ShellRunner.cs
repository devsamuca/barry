using System.Diagnostics;

namespace Barry.Cli.Services;

public static class ShellRunner
{
    public static string DefaultShell()
    {
        if (!OperatingSystem.IsWindows())
            return "sh";

        return IsOnPath("pwsh.exe") ? "pwsh" : "powershell";
    }

    public static int Run(string shell, string command)
    {
        var startInfo = new ProcessStartInfo(shell) { UseShellExecute = false };
        switch (Path.GetFileNameWithoutExtension(shell).ToLowerInvariant())
        {
            case "cmd":
                startInfo.Arguments = $"/d /s /c \"{command}\"";
                break;
            case "pwsh":
            case "powershell":
                startInfo.ArgumentList.Add("-NoLogo");
                startInfo.ArgumentList.Add("-NoProfile");
                startInfo.ArgumentList.Add("-Command");
                startInfo.ArgumentList.Add(command);
                break;
            default:
                startInfo.ArgumentList.Add("-c");
                startInfo.ArgumentList.Add(command);
                break;
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Could not start {shell}.");
        process.WaitForExit();
        return process.ExitCode;
    }

    public static int OpenEditor(string path)
    {
        var editor = Environment.GetEnvironmentVariable("VISUAL") ?? Environment.GetEnvironmentVariable("EDITOR");
        if (!string.IsNullOrWhiteSpace(editor))
            return Run(DefaultShell(), $"{editor} \"{path}\"");

        var startInfo = new ProcessStartInfo(OperatingSystem.IsWindows() ? "notepad" : "vi") { UseShellExecute = false };
        startInfo.ArgumentList.Add(path);

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Could not start {startInfo.FileName}.");
        process.WaitForExit();
        return process.ExitCode;
    }

    private static bool IsOnPath(string fileName) =>
        (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Any(directory => File.Exists(Path.Combine(directory.Trim('"'), fileName)));
}
