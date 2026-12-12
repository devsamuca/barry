using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class TreeCommandTests : IDisposable
{
    private readonly TempDirectory _dir = new();
    private static readonly char Sep = Path.DirectorySeparatorChar;

    public TreeCommandTests()
    {
        _dir.CreateFile("b.txt");
        _dir.CreateFile(Path.Combine("src", "app", "main.cs"));
        _dir.CreateFile(Path.Combine("src", "util.cs"));
        _dir.CreateFile(Path.Combine("bin", "out.dll"));
    }

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Draws_the_tree()
    {
        var result = CliRunner.Run("tree", _dir.Path);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(
        [
            Path.GetFullPath(_dir.Path),
            $"├── src{Sep}",
            $"│   ├── app{Sep}",
            "│   │   └── main.cs",
            "│   └── util.cs",
            "└── b.txt",
            "2 folder(s), 3 file(s)"
        ], result.OutputLines);
    }

    [Fact]
    public void Depth_option_limits_levels()
    {
        var result = CliRunner.Run("tree", _dir.Path, "-d", "1");

        Assert.Equal(
        [
            Path.GetFullPath(_dir.Path),
            $"├── src{Sep}",
            "└── b.txt",
            "1 folder(s), 1 file(s)"
        ], result.OutputLines);
    }

    [Fact]
    public void All_option_includes_ignored_folders()
    {
        var result = CliRunner.Run("tree", _dir.Path, "--all", "--depth", "1");

        Assert.Contains($"├── bin{Sep}", result.OutputLines);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public void Rejects_depth_below_one(string depth)
    {
        var result = CliRunner.Run("tree", _dir.Path, "--depth", depth);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("--depth must be 1 or more.", result.Error);
    }

    [Fact]
    public void Missing_directory_is_an_error()
    {
        var result = CliRunner.Run("tree", _dir.Combine("nope"));

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Directory not found", result.Error);
    }

    [Fact]
    public void Rejects_unknown_option()
    {
        var result = CliRunner.Run("tree", "--bogus");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("--bogus", result.Error);
    }
}
