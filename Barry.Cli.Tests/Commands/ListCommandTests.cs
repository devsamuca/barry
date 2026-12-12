using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class ListCommandTests : IDisposable
{
    private readonly TempDirectory _dir = new();

    public ListCommandTests()
    {
        _dir.CreateFile("b.txt");
        _dir.CreateFile("a.cs");
        _dir.CreateFile(Path.Combine("sub", "c.cs"));
    }

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Lists_files_of_directory_sorted_without_subdirectories()
    {
        var result = CliRunner.Run("list", _dir.Path);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(["a.cs", "b.txt"], result.OutputLines);
    }

    [Fact]
    public void Recursive_includes_subdirectories()
    {
        var result = CliRunner.Run("ls", _dir.Path, "-r");

        Assert.Equal(["a.cs", "b.txt", Path.Combine("sub", "c.cs")], result.OutputLines);
    }

    [Fact]
    public void Pattern_filters_files()
    {
        var result = CliRunner.Run("list", _dir.Path, "--recursive", "--pattern", "*.cs");

        Assert.Equal(["a.cs", Path.Combine("sub", "c.cs")], result.OutputLines);
    }

    [Fact]
    public void Reports_when_nothing_matches()
    {
        var result = CliRunner.Run("list", _dir.Path, "-p", "*.md");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(["No files found."], result.OutputLines);
    }

    [Fact]
    public void Missing_directory_is_an_error()
    {
        var result = CliRunner.Run("list", _dir.Combine("nope"));

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Directory not found", result.Error);
    }

    [Fact]
    public void Rejects_unknown_option_as_directory()
    {
        var result = CliRunner.Run("list", "--bogus");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Unknown option: '--bogus'.", result.Error);
    }

    [Fact]
    public void Rejects_unknown_option_after_directory()
    {
        var result = CliRunner.Run("list", _dir.Path, "--bogus");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("--bogus", result.Error);
    }
}
