using Barry.Cli.Services;

namespace Barry.Cli.Tests.Services;

public sealed class SystemInfoReaderTests
{
    [Fact]
    public void Reads_the_current_machine()
    {
        var info = new SystemInfoReader().Read();

        Assert.False(string.IsNullOrWhiteSpace(info.OperatingSystem));
        Assert.False(string.IsNullOrWhiteSpace(info.Cpu));
        Assert.Equal(Environment.ProcessorCount, info.LogicalProcessors);
        Assert.NotEmpty(info.Drives);
        Assert.True(info.Uptime > TimeSpan.Zero);

        if (OperatingSystem.IsWindows())
        {
            Assert.True(info.TotalMemoryBytes > 0);
            Assert.InRange(info.AvailableMemoryBytes!.Value, 1, info.TotalMemoryBytes!.Value);
        }
    }
}
