using Barry.Cli.Enums;

namespace Barry.Cli.Models;

public sealed record FileListingResult(
    string Directory,
    FileListingStatus Status,
    IReadOnlyList<string> Files,
    string? Error = null);
