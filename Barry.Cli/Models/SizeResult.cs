using Barry.Cli.Enums;

namespace Barry.Cli.Models;

public sealed record SizeResult(
    string Path,
    SizeStatus Status,
    bool IsDirectory = false,
    long Bytes = 0,
    int Files = 0,
    int Directories = 0,
    int Skipped = 0,
    string? Error = null);
