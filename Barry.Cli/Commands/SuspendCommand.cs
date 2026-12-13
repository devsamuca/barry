using System.CommandLine;
using Spectre.Console;
using Barry.Cli.Services;

namespace Barry.Cli.Commands;

public static class SuspendCommand
{
    public static Command Build(SystemSuspender? suspender = null)
    {
        suspender ??= new SystemSuspender();

        var command = new Command("suspend", "Put the computer to sleep.");
        command.Aliases.Add("sleep");

        command.SetAction(parseResult =>
        {
            var writer = parseResult.InvocationConfiguration.Output;
            var output = Terminal.Create(writer);
            var error = Terminal.Create(parseResult.InvocationConfiguration.Error);

            if (!OperatingSystem.IsWindows())
            {
                error.Error("suspend only works on Windows.");
                return 1;
            }

            output.MarkupLine("[yellow]Suspending the computer.[/]");
            writer.Flush();

            var result = suspender.Suspend();
            if (!result.Success)
            {
                error.Error($"Could not suspend: {result.Error}");
                return 1;
            }

            return 0;
        });

        return command;
    }
}
