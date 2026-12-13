using System.CommandLine;
using Spectre.Console;
using Barry.Cli.Services;

namespace Barry.Cli.Commands;

public static class PortCommand
{
    public static Command Build(PortInspector? inspector = null)
    {
        inspector ??= new PortInspector();

        var portArgument = new Argument<int>("port")
        {
            Description = "Port number (1-65535)."
        };
        portArgument.Validators.Add(result =>
        {
            if (result.Tokens is [{ Value: var text }] && int.TryParse(text, out var value) && value is < 1 or > 65535)
                result.AddError("The port must be between 1 and 65535.");
        });

        var command = new Command("port", "Show which process is using a port.")
        {
            portArgument
        };

        command.SetAction(parseResult =>
        {
            var port = parseResult.GetValue(portArgument);
            var output = Terminal.Create(parseResult.InvocationConfiguration.Output);
            var error = Terminal.Create(parseResult.InvocationConfiguration.Error);

            if (!OperatingSystem.IsWindows())
            {
                error.Error("port only works on Windows.");
                return 1;
            }

            var result = inspector.Find(port);
            if (!result.Success)
            {
                error.Error($"Could not check port {port}: {result.Error}");
                return 1;
            }

            if (result.Usages.Count == 0)
            {
                output.MarkupLineInterpolated($"No process is using port [cyan]{port}[/].");
                return 0;
            }

            output.MarkupLineInterpolated($"Port [cyan]{port}[/] is used by:");
            foreach (var usage in result.Usages)
            {
                var name = usage.ProcessName ?? "unknown";
                var state = usage.State is null ? string.Empty : $"  [yellow]{Markup.Escape(usage.State)}[/]";
                output.MarkupLine($"  [bold]{Markup.Escape(name)}[/] [grey](PID {usage.ProcessId})[/]  {Markup.Escape(usage.Protocol)} [cyan]{Markup.Escape(usage.LocalAddress)}[/]{state}");
            }

            var pids = result.Usages.Select(usage => usage.ProcessId).Where(pid => pid > 4).Distinct().ToList();
            if (pids.Count == 1)
                output.MarkupLine(Terminal.Hint($"Run 'barry kill {pids[0]}' to stop it."));

            return 0;
        });

        return command;
    }
}
