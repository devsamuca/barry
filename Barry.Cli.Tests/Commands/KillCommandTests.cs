using Barry.Cli.Commands;
using Barry.Cli.Models;
using Barry.Cli.Services;
using Barry.Cli.Tests.Fakes;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class KillCommandTests
{
    private readonly FakeProcessTable _processes = new(
        new ProcessEntry(10, "node"),
        new ProcessEntry(20, "node"),
        new ProcessEntry(30, "code"));

    private CliResult Run(string? answer, params string[] args) =>
        CliRunner.Run(
            KillCommand.Build(new ProcessKiller(_processes.Find, _processes.Kill), new StringReader(answer ?? string.Empty)),
            ["kill", .. args]);

    [Theory]
    [InlineData("y")]
    [InlineData("YES")]
    public void Kills_all_matches_after_confirmation(string answer)
    {
        var result = Run(answer, "node");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal([(10, false), (20, false)], _processes.Killed);
        Assert.Contains("Found 2 process(es) matching 'node':", result.Output);
        Assert.Contains("Kill them all? [y/N]", result.Output);
        Assert.Contains("Killed node (PID 20).", result.Output);
    }

    [Theory]
    [InlineData("n")]
    [InlineData("")]
    [InlineData(null)]
    public void Kills_nothing_without_confirmation(string? answer)
    {
        var result = Run(answer, "node");

        Assert.Equal(1, result.ExitCode);
        Assert.Empty(_processes.Killed);
        Assert.Contains("Cancelled. Nothing was killed.", result.Output);
    }

    [Fact]
    public void Kills_by_pid_with_yes_and_tree()
    {
        var result = Run(null, "30", "--yes", "--tree");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal([(30, true)], _processes.Killed);
        Assert.DoesNotContain("[y/N]", result.Output);
    }

    [Fact]
    public void Unknown_process_is_an_error()
    {
        var result = Run("y", "nope");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("No process found matching 'nope'.", result.Error);
        Assert.Empty(_processes.Killed);
    }

    [Fact]
    public void Kill_failure_is_reported_and_others_are_still_killed()
    {
        _processes.Failures[10] = "Access is denied.";

        var result = Run(null, "node", "-y");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Could not kill node (PID 10): Access is denied.", result.Error);
        Assert.Equal([(20, false)], _processes.Killed);
    }
}
