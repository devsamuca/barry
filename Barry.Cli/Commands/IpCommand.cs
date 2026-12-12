using System.CommandLine;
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
            var output = parseResult.InvocationConfiguration.Output;
            var error = parseResult.InvocationConfiguration.Error;

            var local = network.LocalAddresses();
            if (local.Count == 0)
            {
                output.WriteLine("Local:  no active network connection");
            }
            else
            {
                var width = local.Max(address => address.Interface.Length);
                output.WriteLine("Local:");
                foreach (var address in local)
                    output.WriteLine($"  {address.Interface.PadRight(width)}  {address.Address}");
            }

            if (parseResult.GetValue(localOption))
                return 0;

            try
            {
                output.WriteLine($"Public: {await network.PublicAddress(cancellationToken)}");
                return 0;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
            {
                var reason = ex is TaskCanceledException ? "timed out" : ex.Message;
                error.WriteLine($"Public: unavailable ({reason})");
                return 1;
            }
        });

        return command;
    }
}
