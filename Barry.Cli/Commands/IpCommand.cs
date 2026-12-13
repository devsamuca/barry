using System.CommandLine;
using Spectre.Console;
using Barry.Cli.Services;

namespace Barry.Cli.Commands;

public static class IpCommand
{
    public static Command Build(NetworkInfo? network = null)
    {
        network ??= new NetworkInfo();

        var localOption = new Option<bool>("--local", "-l")
        {
            Description = "Only show local addresses, without looking up the public IP."
        };

        var command = new Command("ip", $"Show the local IPv4 addresses and the public IP (looked up at {NetworkInfo.PublicAddressUrl}).")
        {
            localOption
        };

        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var output = Terminal.Create(parseResult.InvocationConfiguration.Output);
            var error = Terminal.Create(parseResult.InvocationConfiguration.Error);

            var local = network.LocalAddresses();
            if (local.Count == 0)
            {
                output.MarkupLine($"[bold]Local:[/]  {Terminal.Hint("no active network connection")}");
            }
            else
            {
                var width = local.Max(address => address.Interface.Length);
                output.MarkupLine("[bold]Local:[/]");
                foreach (var address in local)
                    output.MarkupLineInterpolated($"  [grey]{address.Interface.PadRight(width)}[/]  [cyan]{address.Address}[/]");
            }

            if (parseResult.GetValue(localOption))
                return 0;

            try
            {
                var address = await network.PublicAddress(cancellationToken);
                output.MarkupLineInterpolated($"[bold]Public:[/] [cyan]{address}[/]");
                return 0;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
            {
                var reason = ex is TaskCanceledException ? "timed out" : ex.Message;
                error.Error($"Public: unavailable ({reason})");
                return 1;
            }
        });

        return command;
    }
}
