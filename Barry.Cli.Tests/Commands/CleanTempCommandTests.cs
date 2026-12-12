using Barry.Cli.Commands;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class CleanTempCommandTests : IDisposable
{
    private readonly TempDirectory _dir = new();
    private readonly string _temp;
    private readonly string _outside;

    public CleanTempCommandTests()
    {
        _temp = _dir.CreateDirectory("temp");
        _outside = _dir.CreateDirectory("outside");
        _dir.CreateFile(Path.Combine("temp", "a.tmp"), "12345");
        _dir.CreateFile(Path.Combine("temp", "sub", "b.tmp"), "123");
        _dir.CreateFile(Path.Combine("temp", "sub", "deep", "c.tmp"));
        _dir.CreateFile(Path.Combine("outside", "keep.txt"), "important");
    }

    public void Dispose() => _dir.Dispose();

    private static CliResult Run(string directory, params string[] args) =>
        CliRunner.Run(CleanTempCommand.Build(directories: [directory]), ["clean-temp", .. args]);

    [Fact]
    public void Deletes_contents_but_keeps_the_folder()
    {
        var result = Run(_temp);

        Assert.Equal(0, result.ExitCode);
        Assert.True(Directory.Exists(_temp));
        Assert.Empty(Directory.EnumerateFileSystemEntries(_temp));
        Assert.Contains("Deleted 3 file(s) and 2 folder(s), 8 B.", result.Output);
    }

    [Fact]
    public void Dry_run_deletes_nothing()
    {
        var result = Run(_temp, "--dry-run");

        Assert.Equal(0, result.ExitCode);
        Assert.True(File.Exists(Path.Combine(_temp, "a.tmp")));
        Assert.True(File.Exists(Path.Combine(_temp, "sub", "deep", "c.tmp")));
        Assert.Contains("Would delete 3 file(s) and 2 folder(s), 8 B.", result.Output);
    }

    [Fact]
    public void Deletes_read_only_files()
    {
        var file = Path.Combine(_temp, "a.tmp");
        File.SetAttributes(file, FileAttributes.ReadOnly);

        Run(_temp);

        Assert.False(File.Exists(file));
    }

    [Fact]
    public void Skips_files_in_use_and_keeps_their_folder()
    {
        var locked = Path.Combine(_temp, "sub", "b.tmp");
        using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var result = Run(_temp);

            Assert.Equal(0, result.ExitCode);
            Assert.Contains("Skipped 2 item(s)", result.Output);
        }

        Assert.True(File.Exists(locked));
        Assert.False(File.Exists(Path.Combine(_temp, "a.tmp")));
        Assert.False(Directory.Exists(Path.Combine(_temp, "sub", "deep")));
    }

    [Fact]
    public void Removes_link_without_deleting_its_target()
    {
        var link = Path.Combine(_temp, "link");
        try
        {
            Directory.CreateSymbolicLink(link, _outside);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return;
        }

        Run(_temp);

        Assert.False(Directory.Exists(link));
        Assert.True(File.Exists(Path.Combine(_outside, "keep.txt")));
    }

    [Fact]
    public void Missing_folder_is_reported_without_error()
    {
        var result = Run(_dir.Combine("nope"));

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Folder not found", result.Output);
    }
}
