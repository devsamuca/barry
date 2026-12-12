using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class CreateCommandTests : IDisposable
{
    private readonly TempDirectory _dir = new();

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Creates_empty_file_and_missing_directories()
    {
        var path = _dir.Combine("a", "b", "file.txt");

        var result = CliRunner.Run("create", path);

        Assert.Equal(0, result.ExitCode);
        Assert.True(File.Exists(path));
        Assert.Equal(string.Empty, File.ReadAllText(path));
        Assert.Contains("Created", result.Output);
    }

    [Fact]
    public void Writes_content_option()
    {
        var path = _dir.Combine("hello.txt");

        CliRunner.Run("create", path, "--content", "hello world");

        Assert.Equal("hello world", File.ReadAllText(path));
    }

    [Fact]
    public void Creates_multiple_files_with_alias()
    {
        var a = _dir.Combine("a.txt");
        var b = _dir.Combine("b.txt");

        var result = CliRunner.Run("new", a, b);

        Assert.Equal(0, result.ExitCode);
        Assert.True(File.Exists(a));
        Assert.True(File.Exists(b));
    }

    [Fact]
    public void Does_not_overwrite_existing_file_without_force()
    {
        var path = _dir.CreateFile("keep.txt", "original");

        var result = CliRunner.Run("create", path, "-c", "new");

        Assert.Equal(1, result.ExitCode);
        Assert.Equal("original", File.ReadAllText(path));
        Assert.Contains("--force", result.Error);
    }

    [Fact]
    public void Overwrites_existing_file_with_force()
    {
        var path = _dir.CreateFile("replace.txt", "original");

        var result = CliRunner.Run("create", path, "-c", "new", "--force");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("new", File.ReadAllText(path));
        Assert.Contains("Overwritten", result.Output);
    }

    [Fact]
    public void Requires_at_least_one_path()
    {
        var result = CliRunner.Run("create");

        Assert.NotEqual(0, result.ExitCode);
    }

    [Theory]
    [InlineData("--bogus")]
    [InlineData("-x")]
    public void Rejects_unknown_option_and_creates_nothing(string option)
    {
        var path = _dir.Combine("a.txt");

        var result = CliRunner.Run("create", path, option);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains($"Unknown option: '{option}'.", result.Error);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void File_name_starting_with_dash_can_be_created_with_path_prefix()
    {
        var path = _dir.Combine("-file.txt");

        var result = CliRunner.Run("create", path);

        Assert.Equal(0, result.ExitCode);
        Assert.True(File.Exists(path));
    }
}
