using Barry.Cli.Enums;

namespace Barry.Cli.Models;

public sealed record TreeResult(
    string Directory,
    TreeStatus Status,
    IReadOnlyList<TreeNode> Entries,
    int Files = 0,
    int Directories = 0,
    int Skipped = 0,
    string? Error = null);
