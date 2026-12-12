using Barry.Cli.Enums;
using Barry.Cli.Services;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Services;

public sealed class TempCleanerTests : IDisposable
{
    private readonly TempDirectory _dir = new();

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Reports_not_found()
    {
        var result = new TempCleaner().Clean(_dir.Combine("nope"));

        Assert.Equal(TempCleanStatus.NotFound, result.Status);
    }

    [Fact]
    public void Windows_temp_directories_are_user_and_system_temp()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var directories = TempCleaner.WindowsTempDirectories();

        Assert.Contains(directories, d => d.Equals(
            FullPath(Environment.GetEnvironmentVariable("TEMP")!), StringComparison.OrdinalIgnoreCase));
        Assert.Contains(directories, d => d.Equals(
            FullPath(Path.Combine(Environment.GetEnvironmentVariable("SystemRoot")!, "Temp")), StringComparison.OrdinalIgnoreCase));
    }

    private static string FullPath(string path) => Path.GetFullPath(path).TrimEnd('\\');
}
