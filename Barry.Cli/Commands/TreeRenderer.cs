using Barry.Cli.Models;

namespace Barry.Cli.Commands;

public static class TreeRenderer
{
    public static IEnumerable<string> Render(IReadOnlyList<TreeNode> nodes, string indent = "")
    {
        for (var i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            var isLast = i == nodes.Count - 1;
            yield return indent + (isLast ? "└── " : "├── ") + Label(node);

            foreach (var line in Render(node.Children, indent + (isLast ? "    " : "│   ")))
                yield return line;
        }
    }

    private static string Label(TreeNode node) => node switch
    {
        { IsLink: true } => $"{node.Name}{Path.DirectorySeparatorChar} (link)",
        { IsInaccessible: true } => $"{node.Name}{Path.DirectorySeparatorChar} (access denied)",
        { IsDirectory: true } => $"{node.Name}{Path.DirectorySeparatorChar}",
        _ => node.Name
    };
}
