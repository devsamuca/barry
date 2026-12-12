using Barry.Cli.Commands;
using Barry.Cli.Enums;
using Barry.Cli.Models;
using Barry.Cli.Services;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class WifiCommandTests
{
    private static readonly WifiConnection Home =
        new(Guid.NewGuid(), "Wi-Fi", "Home", "Home", 82, "WPA2-Personal");

    private int _passwordLookups;

    private CliResult Run(WifiResult connections, WifiPasswordResult password, params string[] args) =>
        CliRunner.Run(
            WifiCommand.Build(new WifiReader(() => connections, _ =>
            {
                _passwordLookups++;
                return password;
            })),
            ["wifi", .. args]);

    private CliResult Run(WifiResult connections, params string[] args) =>
        Run(connections, new WifiPasswordResult(WifiPasswordStatus.Found, "secret"), args);

    [Fact]
    public void Shows_the_current_network_without_password()
    {
        var result = Run(new WifiResult(WifiStatus.Connected, [Home]));

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(
        [
            "Network:  Home",
            "Signal:   82%",
            "Security: WPA2-Personal",
            "Adapter:  Wi-Fi"
        ], result.OutputLines);
        Assert.Equal(0, _passwordLookups);
    }

    [Fact]
    public void Password_option_shows_the_password()
    {
        var result = Run(new WifiResult(WifiStatus.Connected, [Home]), "--password");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("Password: secret", result.OutputLines[^1]);
    }

    [Fact]
    public void Open_network_has_no_password()
    {
        var result = Run(new WifiResult(WifiStatus.Connected, [Home]), new WifiPasswordResult(WifiPasswordStatus.None), "-p");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("Password: none (open or enterprise network)", result.OutputLines[^1]);
    }

    [Fact]
    public void Encrypted_password_is_an_error()
    {
        var result = Run(new WifiResult(WifiStatus.Connected, [Home]), new WifiPasswordResult(WifiPasswordStatus.Protected), "-p");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Try running as administrator", result.Error);
    }

    [Fact]
    public void Password_failure_is_reported()
    {
        var result = Run(new WifiResult(WifiStatus.Connected, [Home]), new WifiPasswordResult(WifiPasswordStatus.Failed, Error: "boom"), "-p");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Could not read the password: boom", result.Error);
    }

    [Fact]
    public void Not_connected_is_not_an_error()
    {
        var result = Run(new WifiResult(WifiStatus.NotConnected, []));

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(["Not connected to a Wi-Fi network."], result.OutputLines);
    }

    [Fact]
    public void Not_connected_with_password_is_an_error()
    {
        var result = Run(new WifiResult(WifiStatus.NotConnected, []), "--password");

        Assert.Equal(1, result.ExitCode);
    }

    [Theory]
    [InlineData(WifiStatus.NoAdapter, "No Wi-Fi adapter found.")]
    [InlineData(WifiStatus.Unavailable, "WLAN AutoConfig service")]
    public void Missing_wifi_is_an_error(WifiStatus status, string message)
    {
        var result = Run(new WifiResult(status, []));

        Assert.Equal(1, result.ExitCode);
        Assert.Contains(message, result.Error);
    }

    [Fact]
    public void Read_failure_is_reported()
    {
        var result = Run(new WifiResult(WifiStatus.Failed, [], "Access is denied."));

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Could not read the Wi-Fi status: Access is denied.", result.Error);
    }
}
