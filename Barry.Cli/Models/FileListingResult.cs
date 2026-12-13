using Barry.Cli.Enums;

namespace Barry.Cli.Models;

public sealed record FileListingResult(
    string Directory,
    FileListingStatus Status,
    IReadOnlyList<ListedFile> Files,
    string? Error = null)
{
    public IReadOnlyList<ListedFolder> Folders { get; init; } = [];
}
