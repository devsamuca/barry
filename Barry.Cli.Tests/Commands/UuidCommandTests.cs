using Barry.Cli.Commands;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class UuidCommandTests
{
    [Fact]
    public void Generates_one_uuid_by_default()
    {
        var result = CliRunner.Run("uuid");

        Assert.Equal(0, result.ExitCode);
        var line = Assert.Single(result.OutputLines);
        Assert.Matches("^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$", line);
    }

    [Fact]
    public void Count_generates_distinct_uuids()
    {
        var result = CliRunner.Run("guid", "-n", "5");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(5, result.OutputLines.Distinct().Count());
    }

    [Fact]
    public void Upper_uses_uppercase()
    {
        var guid = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");

        var result = CliRunner.Run(UuidCommand.Build(() => guid), "uuid", "--upper");

        Assert.Equal(["0F8FAD5B-D9CB-469F-A165-70867728950E"], result.OutputLines);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("10001")]
    public void Rejects_count_out_of_range(string count)
    {
        var result = CliRunner.Run("uuid", "--count", count);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("--count must be between 1 and 10000.", result.Error);
    }
}
