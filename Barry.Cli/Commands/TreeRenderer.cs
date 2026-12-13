using Barry.Cli.Models;
using Markup = Spectre.Console.Markup;

namespace Barry.Cli.Commands;

public static class TreeRenderer
{
    public static IEnumerable<string> Render(IReadOnlyList<TreeNode> nodes, string indent = "")
    {
        for (var i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            var isLast = i == nodes.Count - 1;
            yield return Terminal.Hint(indent + (isLast ? "└── " : "├── ")) + Label(node);

            foreach (var line in Render(node.Children, indent + (isLast ? "    " : "│   ")))
                yield return line;
        }
    }

    private static string Label(TreeNode node)
    {
        var directory = Markup.Escape($"{node.Name}{Path.DirectorySeparatorChar}");
        return node switch
        {
            { IsLink: true } => $"[cyan]{directory}[/] {Terminal.Hint("(link)")}",
            { IsInaccessible: true } => $"[blue]{directory}[/] [red](access denied)[/]",
            { IsDirectory: true } => $"[bold blue]{directory}[/]",
            _ => Markup.Escape(node.Name)
        };
    }
}
