using System.CommandLine;
using Barry.Cli.Enums;
using Barry.Cli.Services;

namespace Barry.Cli.Commands;

public static class WifiCommand
{
    public static Command Build(WifiReader? reader = null)
    {
        reader ??= new WifiReader();

        var passwordOption = new Option<bool>("--password", "-p")
        {
            Description = "Also show the saved password of the network."
        };

        var command = new Command("wifi", "Show the Wi-Fi network you are connected to.")
        {
            passwordOption
        };

        command.SetAction(parseResult =>
        {
            var showPassword = parseResult.GetValue(passwordOption);
            var output = parseResult.InvocationConfiguration.Output;
            var error = parseResult.InvocationConfiguration.Error;

            if (!OperatingSystem.IsWindows())
            {
                error.WriteLine("wifi only works on Windows.");
                return 1;
            }

            var result = reader.Connections();
            switch (result.Status)
            {
                case WifiStatus.Connected:
                    break;
                case WifiStatus.NotConnected:
                    output.WriteLine("Not connected to a Wi-Fi network.");
                    return showPassword ? 1 : 0;
                case WifiStatus.NoAdapter:
                    error.WriteLine("No Wi-Fi adapter found.");
                    return 1;
                case WifiStatus.Unavailable:
                    error.WriteLine("Wi-Fi is not available: the WLAN AutoConfig service (wlansvc) is not running.");
                    return 1;
                case WifiStatus.Failed:
                    error.WriteLine($"Could not read the Wi-Fi status: {result.Error}");
                    return 1;
                default:
                    throw new ArgumentOutOfRangeException(nameof(result.Status), result.Status, null);
            }

            var exitCode = 0;
            for (var i = 0; i < result.Connections.Count; i++)
            {
                var connection = result.Connections[i];
                if (i > 0)
                    output.WriteLine();

                output.WriteLine($"Network:  {connection.Ssid}");
                output.WriteLine($"Signal:   {connection.Signal}%");
                output.WriteLine($"Security: {connection.Security}");
                output.WriteLine($"Adapter:  {connection.Adapter}");

                if (!showPassword)
                    continue;

                var password = reader.Password(connection);
                switch (password.Status)
                {
                    case WifiPasswordStatus.Found:
                        output.WriteLine($"Password: {password.Password}");
                        break;
                    case WifiPasswordStatus.None:
                        output.WriteLine("Password: none (open or enterprise network)");
                        break;
                    case WifiPasswordStatus.Protected:
                        error.WriteLine("Could not read the password: Windows only returned it encrypted. Try running as administrator.");
                        exitCode = 1;
                        break;
                    case WifiPasswordStatus.Failed:
                        error.WriteLine($"Could not read the password: {password.Error}");
                        exitCode = 1;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(password.Status), password.Status, null);
                }
            }

            return exitCode;
        });

        return command;
    }
}
