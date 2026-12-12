using Barry.Cli.Commands;
using Barry.Cli.Models;
using Barry.Cli.Services;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class IpCommandTests
{
    private static readonly NetworkAddress[] Local =
    [
        new("Wi-Fi", "192.168.0.10"),
        new("Ethernet 2", "10.0.0.5")
    ];

    private int _publicLookups;

    private CliResult Run(Func<CancellationToken, Task<string>> publicAddress, params string[] args) =>
        CliRunner.Run(
            IpCommand.Build(new NetworkInfo(() => Local, token =>
            {
                _publicLookups++;
                return publicAddress(token);
            })),
            ["ip", .. args]);

    [Fact]
    public void Shows_local_and_public_addresses()
    {
        var result = Run(_ => Task.FromResult("203.0.113.7"));

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(
        [
            "Local:",
            "  Wi-Fi       192.168.0.10",
            "  Ethernet 2  10.0.0.5",
            "Public: 203.0.113.7"
        ], result.OutputLines);
    }

    [Fact]
    public void Local_option_skips_public_lookup()
    {
        var result = Run(_ => Task.FromResult("203.0.113.7"), "--local");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(0, _publicLookups);
        Assert.DoesNotContain("Public", result.Output);
    }

    [Fact]
    public void Public_lookup_failure_is_reported()
    {
        var result = Run(_ => throw new HttpRequestException("No such host is known."));

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("192.168.0.10", result.Output);
        Assert.Contains("Public: unavailable (No such host is known.)", result.Error);
    }

    [Fact]
    public void Public_lookup_timeout_is_reported()
    {
        var result = Run(_ => Task.FromException<string>(new TaskCanceledException()));

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Public: unavailable (timed out)", result.Error);
    }
}
