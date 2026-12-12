using Barry.Cli.Commands;
using Barry.Cli.Models;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class InfoCommandTests
{
    private const long GB = 1024L * 1024 * 1024;

    private static readonly SystemInfo Info = new(
        "Windows 11 Pro 25H2 (build 26300)",
        "X64",
        "MY-PC",
        "Some CPU 3000",
        8,
        16 * GB,
        4 * GB,
        [new DriveUsage(@"C:\", 100 * GB, 25 * GB)],
        new TimeSpan(2, 3, 15, 0));

    [Fact]
    public void Shows_system_information()
    {
        var result = CliRunner.Run(InfoCommand.Build(() => Info), "info");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(
        [
            "OS:      Windows 11 Pro 25H2 (build 26300), X64",
            "Machine: MY-PC",
            "CPU:     Some CPU 3000 (8 logical processors)",
            "RAM:     12 GB used of 16 GB (75%)",
            "Disk C:  75 GB used of 100 GB (75%), 25 GB free",
            "Uptime:  2d 3h 15m"
        ], result.OutputLines);
    }

    [Fact]
    public void Skips_memory_when_unknown()
    {
        var info = Info with { TotalMemoryBytes = null, AvailableMemoryBytes = null };

        var result = CliRunner.Run(InfoCommand.Build(() => info), "info");

        Assert.DoesNotContain("RAM", result.Output);
    }

    [Theory]
    [InlineData(0, 0, 5, "5m")]
    [InlineData(0, 3, 0, "3h 0m")]
    [InlineData(1, 0, 1, "1d 0h 1m")]
    public void Formats_uptime(int days, int hours, int minutes, string expected)
    {
        Assert.Equal(expected, InfoCommand.FormatUptime(new TimeSpan(days, hours, minutes, 0)));
    }
}
