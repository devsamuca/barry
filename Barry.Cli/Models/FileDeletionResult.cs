using Barry.Cli.Enums;

namespace Barry.Cli.Models;

public sealed record FileDeletionResult(string Path, FileDeletionStatus Status, string? Error = null);
