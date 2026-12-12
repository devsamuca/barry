using System.CommandLine;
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
            var output = parseResult.InvocationConfiguration.Output;
            var error = parseResult.InvocationConfiguration.Error;

            if (!OperatingSystem.IsWindows())
            {
                error.WriteLine("port only works on Windows.");
                return 1;
            }

            var result = inspector.Find(port);
            if (!result.Success)
            {
                error.WriteLine($"Could not check port {port}: {result.Error}");
                return 1;
            }

            if (result.Usages.Count == 0)
            {
                output.WriteLine($"No process is using port {port}.");
                return 0;
            }

            output.WriteLine($"Port {port} is used by:");
            foreach (var usage in result.Usages)
            {
                var name = usage.ProcessName ?? "unknown";
                var state = usage.State is null ? string.Empty : $"  {usage.State}";
                output.WriteLine($"  {name} (PID {usage.ProcessId})  {usage.Protocol} {usage.LocalAddress}{state}");
            }

            var pids = result.Usages.Select(usage => usage.ProcessId).Where(pid => pid > 4).Distinct().ToList();
            if (pids.Count == 1)
                output.WriteLine($"Run 'barry kill {pids[0]}' to stop it.");

            return 0;
        });

        return command;
    }
}
