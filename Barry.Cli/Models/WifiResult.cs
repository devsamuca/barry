using Barry.Cli.Enums;

namespace Barry.Cli.Models;

public sealed record WifiResult(
    WifiStatus Status,
    IReadOnlyList<WifiConnection> Connections,
    string? Error = null);
