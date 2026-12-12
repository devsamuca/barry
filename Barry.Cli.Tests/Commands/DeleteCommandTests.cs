using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class DeleteCommandTests : IDisposable
{
    private readonly TempDirectory _dir = new();

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Deletes_file()
    {
        var path = _dir.CreateFile("a.txt", "x");

        var result = CliRunner.Run("delete", path);

        Assert.Equal(0, result.ExitCode);
        Assert.False(File.Exists(path));
        Assert.Contains("Deleted", result.Output);
    }

    [Fact]
    public void Deletes_multiple_files_with_alias()
    {
        var a = _dir.CreateFile("a.txt", "x");
        var b = _dir.CreateFile("b.txt", "x");

        var result = CliRunner.Run("rm", a, b);

        Assert.Equal(0, result.ExitCode);
        Assert.False(File.Exists(a));
        Assert.False(File.Exists(b));
    }

    [Fact]
    public void Missing_file_is_an_error_but_other_files_are_deleted()
    {
        var existing = _dir.CreateFile("a.txt", "x");

        var result = CliRunner.Run("delete", _dir.Combine("nope.txt"), existing);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Not found", result.Error);
        Assert.False(File.Exists(existing));
    }

    [Fact]
    public void Missing_file_is_ignored_with_force()
    {
        var result = CliRunner.Run("delete", _dir.Combine("nope.txt"), "--force");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(string.Empty, result.Error);
    }

    [Fact]
    public void Does_not_delete_directories()
    {
        var folder = _dir.CreateDirectory("folder");

        var result = CliRunner.Run("delete", folder, "--force");

        Assert.Equal(1, result.ExitCode);
        Assert.True(Directory.Exists(folder));
        Assert.Contains("is a directory", result.Error);
    }

    [Fact]
    public void Rejects_unknown_option_and_deletes_nothing()
    {
        var path = _dir.CreateFile("a.txt", "x");

        var result = CliRunner.Run("delete", path, "--bogus");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Unknown option: '--bogus'.", result.Error);
        Assert.True(File.Exists(path));
    }
}
