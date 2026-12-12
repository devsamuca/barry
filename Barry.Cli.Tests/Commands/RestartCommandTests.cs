using Barry.Cli.Commands;
using Barry.Cli.Services;
using Barry.Cli.Tests.Fakes;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class RestartCommandTests
{
    private readonly FakeProcessRunner _runner = new();

    private CliResult Run(params string[] args) => Run(_runner, args);

    private static CliResult Run(FakeProcessRunner runner, params string[] args) =>
        CliRunner.Run(RestartCommand.Build(new SystemPower(runner.Run)), ["restart", .. args]);

    [Fact]
    public void Restarts_with_default_delay()
    {
        var result = Run();

        Assert.Equal(0, result.ExitCode);
        var call = Assert.Single(_runner.Calls);
        Assert.Equal("shutdown.exe", call.FileName);
        Assert.Equal(["/r", "/t", "30"], call.Arguments.Take(3));
        Assert.DoesNotContain("/f", call.Arguments);
        Assert.Contains("Restarting in 30 second(s)", result.Output);
        Assert.Contains("barry restart --cancel", result.Output);
    }

    [Fact]
    public void Now_restarts_immediately()
    {
        var result = Run("--now");

        Assert.Equal(["/r", "/t", "0"], _runner.Calls.Single().Arguments.Take(3));
        Assert.Contains("Restarting now.", result.Output);
    }

    [Fact]
    public void Delay_and_force_are_passed_to_shutdown()
    {
        Run("-t", "120", "--force");

        var arguments = _runner.Calls.Single().Arguments;
        Assert.Equal(["/r", "/t", "120"], arguments.Take(3));
        Assert.Contains("/f", arguments);
    }

    [Fact]
    public void Cancel_aborts_pending_restart()
    {
        var result = Run("--cancel");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(["/a"], _runner.Calls.Single().Arguments);
        Assert.Contains("Pending restart or shutdown cancelled.", result.Output);
    }

    [Fact]
    public void Failure_is_reported()
    {
        var runner = new FakeProcessRunner(exitCode: 1116, error: "Unable to abort the system shutdown because no shutdown was in progress.");

        var result = Run(runner, "--cancel");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Could not cancel: Unable to abort", result.Error);
    }

    [Theory]
    [InlineData("--now", "--delay", "10")]
    [InlineData("--cancel", "--now")]
    [InlineData("--cancel", "--force")]
    [InlineData("--delay", "-1")]
    [InlineData("--delay", "abc")]
    public void Invalid_combinations_do_not_run_shutdown(params string[] args)
    {
        var result = Run(args);

        Assert.NotEqual(0, result.ExitCode);
        Assert.Empty(_runner.Calls);
    }
}
