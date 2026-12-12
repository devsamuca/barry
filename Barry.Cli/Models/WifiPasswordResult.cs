using Barry.Cli.Enums;

namespace Barry.Cli.Models;

public sealed record WifiPasswordResult(
    WifiPasswordStatus Status,
    string? Password = null,
    string? Error = null);
