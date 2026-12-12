using System.ComponentModel;
using System.Diagnostics;
using Barry.Cli.Models;

namespace Barry.Cli.Services;

public static class SystemProcesses
{
    public static IReadOnlyList<ProcessEntry> Find(string nameOrId)
    {
        if (int.TryParse(nameOrId, out var id))
        {
            var name = NameOf(id);
            return name is null || id == Environment.ProcessId ? [] : [new ProcessEntry(id, name)];
        }

        var processName = nameOrId.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? nameOrId[..^4] : nameOrId;
        var processes = Process.GetProcessesByName(processName);
        try
        {
            return processes
                .Where(process => process.Id != Environment.ProcessId)
                .Select(process => new ProcessEntry(process.Id, process.ProcessName))
                .OrderBy(process => process.Id)
                .ToList();
        }
        finally
        {
            foreach (var process in processes)
                process.Dispose();
        }
    }

    public static string? NameOf(int id)
    {
        try
        {
            using var process = Process.GetProcessById(id);
            return process.ProcessName;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    public static string? Kill(int id, bool entireTree)
    {
        try
        {
            using var process = Process.GetProcessById(id);
            process.Kill(entireTree);
            process.WaitForExit(TimeSpan.FromSeconds(5));
            return null;
        }
        catch (ArgumentException)
        {
            return "the process is no longer running";
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            return ex.Message;
        }
    }
}
