namespace Barry.Cli.Models;

public sealed record PortLookupResult(bool Success, IReadOnlyList<PortUsage> Usages, string? Error = null);
