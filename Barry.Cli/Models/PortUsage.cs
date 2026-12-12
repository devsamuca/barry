namespace Barry.Cli.Models;

public sealed record PortUsage(string Protocol, string LocalAddress, string? State, int ProcessId, string? ProcessName);
