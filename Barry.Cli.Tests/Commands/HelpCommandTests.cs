using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class HelpCommandTests
{
    [Fact]
    public void Lists_available_commands()
    {
        var result = CliRunner.Run("help");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("create", result.Output);
        Assert.Contains("help", result.Output);
    }

    [Fact]
    public void Shows_options_of_a_command()
    {
        var result = CliRunner.Run("help", "create");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("--content", result.Output);
        Assert.Contains("--force", result.Output);
    }

    [Fact]
    public void Accepts_command_alias()
    {
        var result = CliRunner.Run("help", "new");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("--content", result.Output);
    }

    [Fact]
    public void Unknown_command_fails()
    {
        var result = CliRunner.Run("help", "nope");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Unknown command", result.Error);
    }
}
