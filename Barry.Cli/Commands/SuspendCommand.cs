using System.CommandLine;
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
            var output = parseResult.InvocationConfiguration.Output;
            var error = parseResult.InvocationConfiguration.Error;

            if (!OperatingSystem.IsWindows())
            {
                error.WriteLine("suspend only works on Windows.");
                return 1;
            }

            output.WriteLine("Suspending the computer.");
            output.Flush();

            var result = suspender.Suspend();
            if (!result.Success)
            {
                error.WriteLine($"Could not suspend: {result.Error}");
                return 1;
            }

            return 0;
        });

        return command;
    }
}
