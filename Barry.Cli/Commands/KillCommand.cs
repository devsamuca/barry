using System.CommandLine;
using Barry.Cli.Services;

namespace Barry.Cli.Commands;

public static class KillCommand
{
    public static Command Build(ProcessKiller? killer = null, TextReader? input = null)
    {
        killer ??= new ProcessKiller();

        var targetArgument = new Argument<string>("target")
        {
            Description = "Process name (e.g. node or node.exe) or PID."
        };
        PathsArgument.RejectUnknownOptions(targetArgument);

        var yesOption = new Option<bool>("--yes", "-y")
        {
            Description = "Do not ask for confirmation."
        };

        var treeOption = new Option<bool>("--tree", "-t")
        {
            Description = "Also kill the child processes."
        };

        var command = new Command("kill", "End a process by name or PID, after confirmation.")
        {
            targetArgument,
            yesOption,
            treeOption
        };

        command.SetAction(parseResult =>
        {
            var target = parseResult.GetValue(targetArgument)!;
            var output = parseResult.InvocationConfiguration.Output;
            var error = parseResult.InvocationConfiguration.Error;

            var processes = killer.Find(target);
            if (processes.Count == 0)
            {
                error.WriteLine($"No process found matching '{target}'.");
                return 1;
            }

            output.WriteLine($"Found {processes.Count} process(es) matching '{target}':");
            foreach (var process in processes)
                output.WriteLine($"  {process.Name} (PID {process.Id})");

            if (!parseResult.GetValue(yesOption))
            {
                output.Write(processes.Count == 1 ? "Kill it? [y/N] " : "Kill them all? [y/N] ");
                output.Flush();
                var answer = (input ?? Console.In).ReadLine()?.Trim();
                if (answer is null || !(answer.Equals("y", StringComparison.OrdinalIgnoreCase) || answer.Equals("yes", StringComparison.OrdinalIgnoreCase)))
                {
                    output.WriteLine("Cancelled. Nothing was killed.");
                    return 1;
                }
            }

            var tree = parseResult.GetValue(treeOption);
            var exitCode = 0;
            foreach (var process in processes)
            {
                var failure = killer.Kill(process.Id, tree);
                if (failure is null)
                {
                    output.WriteLine($"Killed {process.Name} (PID {process.Id}).");
                }
                else
                {
                    error.WriteLine($"Could not kill {process.Name} (PID {process.Id}): {failure}");
                    exitCode = 1;
                }
            }

            return exitCode;
        });

        return command;
    }
}
