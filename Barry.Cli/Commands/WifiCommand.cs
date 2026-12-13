using System.CommandLine;
using Spectre.Console;
using Barry.Cli.Enums;
using Barry.Cli.Services;

namespace Barry.Cli.Commands;

public static class WifiCommand
{
    private const int LabelWidth = 9;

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
            var output = Terminal.Create(parseResult.InvocationConfiguration.Output);
            var error = Terminal.Create(parseResult.InvocationConfiguration.Error);

            if (!OperatingSystem.IsWindows())
            {
                error.Error("wifi only works on Windows.");
                return 1;
            }

            var result = reader.Connections();
            switch (result.Status)
            {
                case WifiStatus.Connected:
                    break;
                case WifiStatus.NotConnected:
                    output.MarkupLine("[yellow]Not connected to a Wi-Fi network.[/]");
                    return showPassword ? 1 : 0;
                case WifiStatus.NoAdapter:
                    error.Error("No Wi-Fi adapter found.");
                    return 1;
                case WifiStatus.Unavailable:
                    error.Error("Wi-Fi is not available: the WLAN AutoConfig service (wlansvc) is not running.");
                    return 1;
                case WifiStatus.Failed:
                    error.Error($"Could not read the Wi-Fi status: {result.Error}");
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

                output.MarkupLine($"{Terminal.Label("Network:", LabelWidth)}[bold cyan]{Markup.Escape(connection.Ssid)}[/]");
                output.MarkupLine($"{Terminal.Label("Signal:", LabelWidth)}{Signal(connection.Signal)}");
                output.MarkupLine($"{Terminal.Label("Security:", LabelWidth)}{Markup.Escape(connection.Security)}");
                output.MarkupLine($"{Terminal.Label("Adapter:", LabelWidth)}{Markup.Escape(connection.Adapter)}");

                if (!showPassword)
                    continue;

                var password = reader.Password(connection);
                switch (password.Status)
                {
                    case WifiPasswordStatus.Found:
                        output.MarkupLine($"{Terminal.Label("Password:", LabelWidth)}[bold green]{Markup.Escape(password.Password ?? "")}[/]");
                        break;
                    case WifiPasswordStatus.None:
                        output.MarkupLine($"{Terminal.Label("Password:", LabelWidth)}{Terminal.Hint("none (open or enterprise network)")}");
                        break;
                    case WifiPasswordStatus.Protected:
                        error.Error("Could not read the password: Windows only returned it encrypted. Try running as administrator.");
                        exitCode = 1;
                        break;
                    case WifiPasswordStatus.Failed:
                        error.Error($"Could not read the password: {password.Error}");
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

    private static string Signal(int signal) =>
        $"[{(signal >= 60 ? "green" : signal >= 30 ? "yellow" : "red")}]{signal}%[/]";
}
