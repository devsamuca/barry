using System.CommandLine;
using Spectre.Console;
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
            var output = Terminal.Create(parseResult.InvocationConfiguration.Output);
            var info = read();

            var drives = info.Drives.Select(drive => ($"Disk {drive.Name.TrimEnd('\\', '/')}", drive)).ToList();
            var width = drives.Select(d => d.Item1.Length).Append("Machine:".Length).Max();

            output.MarkupLine($"{Terminal.Label("OS:", width)}{Markup.Escape(info.OperatingSystem)}, {Markup.Escape(info.Architecture)}");
            output.MarkupLine($"{Terminal.Label("Machine:", width)}{Markup.Escape(info.MachineName)}");
            output.MarkupLine($"{Terminal.Label("CPU:", width)}{Markup.Escape(info.Cpu)} {Terminal.Hint($"({info.LogicalProcessors} logical processors)")}");

            if (info is { TotalMemoryBytes: { } total, AvailableMemoryBytes: { } available })
                output.MarkupLine($"{Terminal.Label("RAM:", width)}{Usage(total - available, total)}");

            foreach (var (label, drive) in drives)
                output.MarkupLine($"{Terminal.Label(label, width)}{Usage(drive.UsedBytes, drive.TotalBytes)}, [bold]{SizeFormatter.Format(drive.FreeBytes)}[/] free");

            output.MarkupLine($"{Terminal.Label("Uptime:", width)}{FormatUptime(info.Uptime)}");
            return 0;
        });

        return command;
    }

    private static string Usage(long used, long total)
    {
        var percent = total == 0 ? 0 : used * 100.0 / total;
        return $"[bold]{SizeFormatter.Format(used)}[/] used of [bold]{SizeFormatter.Format(total)}[/] ({Terminal.Percent(percent)})";
    }

    public static string FormatUptime(TimeSpan uptime) =>
        uptime.Days > 0
            ? $"{uptime.Days}d {uptime.Hours}h {uptime.Minutes}m"
            : uptime.Hours > 0
                ? $"{uptime.Hours}h {uptime.Minutes}m"
                : $"{uptime.Minutes}m";
}
