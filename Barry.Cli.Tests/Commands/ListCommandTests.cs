using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class ListCommandTests : IDisposable
{
    private readonly TempDirectory _dir = new();

    public ListCommandTests()
    {
        _dir.CreateFile("b.txt");
        _dir.CreateFile("a.cs", new string('x', 1536));
        _dir.CreateFile(Path.Combine("sub", "c.cs"), "abc");
    }

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Lists_files_of_directory_sorted_without_subdirectories()
    {
        var result = CliRunner.Run("list", _dir.Path);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal([Path.GetFullPath(_dir.Path), "  a.cs", "  b.txt", "2 file(s)"], result.OutputLines);
    }

    [Fact]
    public void Recursive_includes_subdirectories()
    {
        var result = CliRunner.Run("ls", _dir.Path, "-r");

        Assert.Equal([Path.GetFullPath(_dir.Path), "  a.cs", "  b.txt", $"  sub{Path.DirectorySeparatorChar}", "    c.cs", "3 file(s)"], result.OutputLines);
    }

    [Fact]
    public void Pattern_filters_files()
    {
        var result = CliRunner.Run("list", _dir.Path, "--recursive", "--pattern", "*.cs");

        Assert.Equal([Path.GetFullPath(_dir.Path), "  a.cs", $"  sub{Path.DirectorySeparatorChar}", "    c.cs", "2 file(s)"], result.OutputLines);
    }

    [Fact]
    public void Lists_files_of_the_directory_before_subdirectories()
    {
        _dir.CreateFile("z.txt");

        var result = CliRunner.Run("ls", _dir.Path, "-r");

        Assert.Equal(["  a.cs", "  b.txt", "  z.txt", $"  sub{Path.DirectorySeparatorChar}", "    c.cs"], result.OutputLines[1..^1]);
    }

    [Fact]
    public void Sizes_option_shows_file_and_folder_sizes()
    {
        _dir.CreateFile(Path.Combine("sub", "deep", "d.txt"), "12345");

        var result = CliRunner.Run("ls", _dir.Path, "-r", "-a");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(
        [
            Path.GetFullPath(_dir.Path),
            "  1.5 KB  a.cs",
            "     0 B  b.txt",
            $"     8 B  sub{Path.DirectorySeparatorChar}",
            "     3 B    c.cs",
            $"     5 B  {Path.Combine("sub", "deep")}{Path.DirectorySeparatorChar}",
            "     5 B    d.txt",
            "4 file(s), 1.5 KB"
        ], result.OutputLines);
    }

    [Fact]
    public void Sizes_option_without_recursion_shows_folders_with_their_total_size()
    {
        _dir.CreateFile(Path.Combine("sub", "deep", "d.txt"), "12345");

        var result = CliRunner.Run("list", _dir.Path, "--sizes");

        Assert.Equal(
        [
            Path.GetFullPath(_dir.Path),
            "  1.5 KB  a.cs",
            "     0 B  b.txt",
            $"     8 B  sub{Path.DirectorySeparatorChar}",
            "2 file(s), 1 folder(s), 1.5 KB"
        ], result.OutputLines);
    }

    [Fact]
    public void Sizes_option_with_pattern_hides_folders_without_matches()
    {
        _dir.CreateFile(Path.Combine("docs", "readme.md"), "hello");

        var result = CliRunner.Run("ls", _dir.Path, "-a", "-p", "*.cs");

        Assert.Equal(
        [
            Path.GetFullPath(_dir.Path),
            "  1.5 KB  a.cs",
            $"     3 B  sub{Path.DirectorySeparatorChar}",
            "1 file(s), 1 folder(s), 1.5 KB"
        ], result.OutputLines);
    }

    [Fact]
    public void Without_sizes_option_folders_are_not_listed()
    {
        var result = CliRunner.Run("ls", _dir.Path);

        Assert.DoesNotContain(result.OutputLines, line => line.Contains("sub"));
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
