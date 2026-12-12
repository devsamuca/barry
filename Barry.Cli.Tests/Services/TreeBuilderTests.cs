using Barry.Cli.Enums;
using Barry.Cli.Services;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Services;

public sealed class TreeBuilderTests : IDisposable
{
    private readonly TempDirectory _dir = new();
    private readonly TreeBuilder _builder = new();

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Lists_directories_first_then_files_sorted_by_name()
    {
        _dir.CreateFile("b.txt");
        _dir.CreateFile("A.txt");
        _dir.CreateFile(Path.Combine("zeta", "c.txt"));
        _dir.CreateDirectory("alpha");

        var result = _builder.Build(_dir.Path);

        Assert.Equal(TreeStatus.Built, result.Status);
        Assert.Equal(["alpha", "zeta", "A.txt", "b.txt"], result.Entries.Select(e => e.Name));
        Assert.Equal(["c.txt"], result.Entries[1].Children.Select(e => e.Name));
        Assert.Equal(3, result.Files);
        Assert.Equal(2, result.Directories);
    }

    [Fact]
    public void Depth_limits_the_levels()
    {
        _dir.CreateFile(Path.Combine("a", "b", "c.txt"));

        var result = _builder.Build(_dir.Path, maxDepth: 2);

        var a = Assert.Single(result.Entries);
        var b = Assert.Single(a.Children);
        Assert.Equal("b", b.Name);
        Assert.Empty(b.Children);
        Assert.Equal(0, result.Files);
        Assert.Equal(2, result.Directories);
    }

    [Theory]
    [InlineData("bin")]
    [InlineData("obj")]
    [InlineData("node_modules")]
    [InlineData(".git")]
    public void Skips_build_and_dependency_folders(string name)
    {
        _dir.CreateFile(Path.Combine(name, "x.txt"));
        _dir.CreateFile("keep.txt");

        var result = _builder.Build(_dir.Path);

        Assert.Equal(["keep.txt"], result.Entries.Select(e => e.Name));
    }

    [Fact]
    public void Include_ignored_shows_them()
    {
        _dir.CreateFile(Path.Combine("bin", "x.txt"));

        var result = _builder.Build(_dir.Path, includeIgnored: true);

        Assert.Equal("bin", Assert.Single(result.Entries).Name);
        Assert.Equal(1, result.Files);
    }

    [Fact]
    public void Does_not_follow_links()
    {
        var target = _dir.CreateDirectory("target");
        _dir.CreateFile(Path.Combine("target", "x.txt"));
        var root = _dir.CreateDirectory("root");
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(root, "link"), target);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return;
        }

        var result = _builder.Build(root);

        var link = Assert.Single(result.Entries);
        Assert.True(link.IsLink);
        Assert.Empty(link.Children);
        Assert.Equal(0, result.Files);
    }

    [Fact]
    public void Reports_not_found()
    {
        var result = _builder.Build(_dir.Combine("nope"));

        Assert.Equal(TreeStatus.NotFound, result.Status);
    }
}
