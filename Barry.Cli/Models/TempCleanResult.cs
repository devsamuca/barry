using Barry.Cli.Enums;

namespace Barry.Cli.Models;

public sealed record TempCleanResult(
    string Directory,
    TempCleanStatus Status,
    int FilesDeleted = 0,
    int DirectoriesDeleted = 0,
    long BytesFreed = 0,
    int Skipped = 0,
    string? Error = null);
