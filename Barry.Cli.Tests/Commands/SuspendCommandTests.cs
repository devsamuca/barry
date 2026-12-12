using Barry.Cli.Commands;
using Barry.Cli.Services;
using Barry.Cli.Tests.Fakes;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class SuspendCommandTests
{
    private static CliResult Run(FakeSuspender suspender, params string[] args) =>
        CliRunner.Run(SuspendCommand.Build(new SystemSuspender(suspender.Suspend)), args);

    [Theory]
    [InlineData("suspend")]
    [InlineData("sleep")]
    public void Suspends_the_computer(string name)
    {
        var suspender = new FakeSuspender();

        var result = Run(suspender, name);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(1, suspender.Calls);
        Assert.Contains("Suspending the computer.", result.Output);
    }

    [Fact]
    public void Failure_is_reported()
    {
        var suspender = new FakeSuspender(success: false, error: "Access is denied.");

        var result = Run(suspender, "suspend");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Could not suspend: Access is denied.", result.Error);
    }

    [Fact]
    public void Unknown_option_does_not_suspend()
    {
        var suspender = new FakeSuspender();

        var result = Run(suspender, "suspend", "--bogus");

        Assert.NotEqual(0, result.ExitCode);
        Assert.Equal(0, suspender.Calls);
    }
}
