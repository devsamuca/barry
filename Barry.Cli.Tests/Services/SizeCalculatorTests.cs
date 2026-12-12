using Barry.Cli.Enums;
using Barry.Cli.Services;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Services;

public sealed class SizeCalculatorTests : IDisposable
{
    private readonly TempDirectory _dir = new();
    private readonly SizeCalculator _calculator = new();

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Measures_a_file()
    {
        var path = _dir.CreateFile("a.txt", "12345");

        var result = _calculator.Calculate(path);

        Assert.Equal(SizeStatus.Calculated, result.Status);
        Assert.False(result.IsDirectory);
        Assert.Equal(5, result.Bytes);
    }

    [Fact]
    public void Measures_a_directory_recursively()
    {
        _dir.CreateFile("a.txt", "12345");
        _dir.CreateFile(Path.Combine("sub", "b.txt"), "123");
        _dir.CreateFile(Path.Combine("sub", "deep", "c.txt"), "12");
        _dir.CreateDirectory("empty");

        var result = _calculator.Calculate(_dir.Path);

        Assert.Equal(SizeStatus.Calculated, result.Status);
        Assert.True(result.IsDirectory);
        Assert.Equal(10, result.Bytes);
        Assert.Equal(3, result.Files);
        Assert.Equal(3, result.Directories);
        Assert.Equal(0, result.Skipped);
    }

    [Fact]
    public void Includes_hidden_files()
    {
        var hidden = _dir.CreateFile("hidden.txt", "1234");
        File.SetAttributes(hidden, FileAttributes.Hidden);

        var result = _calculator.Calculate(_dir.Path);

        Assert.Equal(4, result.Bytes);
    }

    [Fact]
    public void Does_not_follow_links()
    {
        var target = _dir.CreateDirectory("target");
        _dir.CreateFile(Path.Combine("target", "big.txt"), new string('x', 100));
        var measured = _dir.CreateDirectory("measured");
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(measured, "link"), target);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return;
        }

        var result = _calculator.Calculate(measured);

        Assert.Equal(0, result.Bytes);
    }

    [Fact]
    public void Reports_not_found()
    {
        var result = _calculator.Calculate(_dir.Combine("nope"));

        Assert.Equal(SizeStatus.NotFound, result.Status);
    }
}
