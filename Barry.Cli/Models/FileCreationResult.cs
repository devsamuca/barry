using Barry.Cli.Enums;

namespace Barry.Cli.Models;

public sealed record FileCreationResult(string Path, FileCreationStatus Status, string? Error = null);
