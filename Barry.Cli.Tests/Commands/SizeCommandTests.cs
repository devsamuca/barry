using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class SizeCommandTests : IDisposable
{
    private readonly TempDirectory _dir = new();

    public SizeCommandTests()
    {
        _dir.CreateFile("a.txt", new string('x', 1536));
        _dir.CreateFile(Path.Combine("sub", "b.txt"), "123");
    }

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Shows_directory_size_with_counts()
    {
        var result = CliRunner.Run("size", _dir.Path);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal([$"1.5 KB\t{_dir.Path} (2 file(s), 1 folder(s))"], result.OutputLines);
    }

    [Fact]
    public void Shows_file_size()
    {
        var result = CliRunner.Run("du", _dir.Combine("sub", "b.txt"));

        Assert.Equal([$"3 B\t{_dir.Combine("sub", "b.txt")}"], result.OutputLines);
    }

    [Fact]
    public void Bytes_option_shows_exact_size()
    {
        var result = CliRunner.Run("size", _dir.Path, "--bytes");

        Assert.StartsWith("1,539 bytes\t", result.Output);
    }

    [Fact]
    public void Multiple_paths_show_a_total()
    {
        var result = CliRunner.Run("size", _dir.Combine("a.txt"), _dir.Combine("sub"), "-b");

        Assert.Equal(3, result.OutputLines.Length);
        Assert.Equal("1,539 bytes\tTotal", result.OutputLines[^1]);
    }

    [Fact]
    public void Missing_path_is_an_error_but_others_are_measured()
    {
        var result = CliRunner.Run("size", _dir.Combine("nope"), _dir.Combine("a.txt"));

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Not found", result.Error);
        Assert.Contains("1.5 KB", result.Output);
    }

    [Fact]
    public void Rejects_unknown_option()
    {
        var result = CliRunner.Run("size", "--bogus");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Unknown option: '--bogus'.", result.Error);
    }
}
