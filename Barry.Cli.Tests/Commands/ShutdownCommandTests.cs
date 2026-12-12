using Barry.Cli.Commands;
using Barry.Cli.Services;
using Barry.Cli.Tests.Fakes;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class ShutdownCommandTests
{
    private readonly FakeProcessRunner _runner = new();

    private CliResult Run(params string[] args) => Run(_runner, ["shutdown", .. args]);

    private static CliResult Run(FakeProcessRunner runner, params string[] args) =>
        CliRunner.Run(ShutdownCommand.Build(new SystemPower(runner.Run)), args);

    [Fact]
    public void Shuts_down_with_default_delay()
    {
        var result = Run();

        Assert.Equal(0, result.ExitCode);
        var call = Assert.Single(_runner.Calls);
        Assert.Equal("shutdown.exe", call.FileName);
        Assert.Equal(["/s", "/t", "30"], call.Arguments.Take(3));
        Assert.DoesNotContain("/r", call.Arguments);
        Assert.DoesNotContain("/f", call.Arguments);
        Assert.Contains("Shutting down in 30 second(s)", result.Output);
        Assert.Contains("barry shutdown --cancel", result.Output);
    }

    [Fact]
    public void Alias_now_and_force_are_supported()
    {
        var result = Run(_runner, "poweroff", "--now", "-f");

        var arguments = _runner.Calls.Single().Arguments;
        Assert.Equal(["/s", "/t", "0"], arguments.Take(3));
        Assert.Contains("/f", arguments);
        Assert.Contains("Shutting down now.", result.Output);
    }

    [Fact]
    public void Cancel_aborts_pending_shutdown()
    {
        var result = Run("--cancel");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(["/a"], _runner.Calls.Single().Arguments);
        Assert.Contains("Pending restart or shutdown cancelled.", result.Output);
    }

    [Fact]
    public void Failure_is_reported()
    {
        var runner = new FakeProcessRunner(exitCode: 5, error: "Access is denied.");

        var result = Run(runner, "shutdown", "--now");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Could not shut down: Access is denied.", result.Error);
    }

    [Theory]
    [InlineData("--now", "--delay", "10")]
    [InlineData("--cancel", "--force")]
    [InlineData("--delay", "-1")]
    public void Invalid_combinations_do_not_run_shutdown(params string[] args)
    {
        var result = Run(args);

        Assert.NotEqual(0, result.ExitCode);
        Assert.Empty(_runner.Calls);
    }
}
