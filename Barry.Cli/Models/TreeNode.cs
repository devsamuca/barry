namespace Barry.Cli.Models;

public sealed record TreeNode(
    string Name,
    bool IsDirectory,
    IReadOnlyList<TreeNode> Children,
    bool IsLink = false,
    bool IsInaccessible = false);
