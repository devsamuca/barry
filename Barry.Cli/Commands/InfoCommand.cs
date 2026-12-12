using System.CommandLine;
using System.Globalization;
using Barry.Cli.Models;
using Barry.Cli.Services;

namespace Barry.Cli.Commands;

public static class InfoCommand
{
    public static Command Build(Func<SystemInfo>? read = null)
    {
        read ??= new SystemInfoReader().Read;

        var command = new Command("info", "Show the operating system, CPU, RAM and disk usage, and uptime.");

        command.SetAction(parseResult =>
        {
            var output = parseResult.InvocationConfiguration.Output;
            var info = read();

            output.WriteLine($"OS:      {info.OperatingSystem}, {info.Architecture}");
            output.WriteLine($"Machine: {info.MachineName}");
            output.WriteLine($"CPU:     {info.Cpu} ({info.LogicalProcessors} logical processors)");

            if (info is { TotalMemoryBytes: { } total, AvailableMemoryBytes: { } available })
                output.WriteLine($"RAM:     {Usage(total - available, total)}");

            foreach (var drive in info.Drives)
                output.WriteLine($"Disk {drive.Name.TrimEnd('\\', '/'),-3} {Usage(drive.UsedBytes, drive.TotalBytes)}, {SizeFormatter.Format(drive.FreeBytes)} free");

            output.WriteLine($"Uptime:  {FormatUptime(info.Uptime)}");
            return 0;
        });

        return command;
    }

    private static string Usage(long used, long total)
    {
        var percent = total == 0 ? 0 : used * 100.0 / total;
        return $"{SizeFormatter.Format(used)} used of {SizeFormatter.Format(total)} ({percent.ToString("0", CultureInfo.InvariantCulture)}%)";
    }

    public static string FormatUptime(TimeSpan uptime) =>
        uptime.Days > 0
            ? $"{uptime.Days}d {uptime.Hours}h {uptime.Minutes}m"
            : uptime.Hours > 0
                ? $"{uptime.Hours}h {uptime.Minutes}m"
                : $"{uptime.Minutes}m";
}
