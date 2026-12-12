namespace Barry.Cli.Models;

public sealed record SystemInfo(
    string OperatingSystem,
    string Architecture,
    string MachineName,
    string Cpu,
    int LogicalProcessors,
    long? TotalMemoryBytes,
    long? AvailableMemoryBytes,
    IReadOnlyList<DriveUsage> Drives,
    TimeSpan Uptime);
