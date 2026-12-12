using Barry.Cli.Enums;
using Barry.Cli.Services;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Services;

public sealed class FileDeleterTests : IDisposable
{
    private readonly TempDirectory _dir = new();

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Reports_not_found()
    {
        var result = new FileDeleter().Delete(_dir.Combine("nope.txt"));

        Assert.Equal(FileDeletionStatus.NotFound, result.Status);
    }
}
