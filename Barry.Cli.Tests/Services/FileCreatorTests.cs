using Barry.Cli.Enums;
using Barry.Cli.Services;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Services;

public sealed class FileCreatorTests : IDisposable
{
    private readonly TempDirectory _dir = new();

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Fails_when_path_is_a_directory()
    {
        var result = new FileCreator().Create(_dir.Path, force: true);

        Assert.Equal(FileCreationStatus.Failed, result.Status);
        Assert.True(Directory.Exists(_dir.Path));
    }
}
