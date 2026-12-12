using Barry.Cli.Enums;
using Barry.Cli.Models;

namespace Barry.Cli.Services;

public sealed class TreeBuilder
{
    public static readonly IReadOnlySet<string> IgnoredDirectories =
        new HashSet<string>(["bin", "obj", "node_modules", ".git"], StringComparer.OrdinalIgnoreCase);

    public TreeResult Build(string directory, int? maxDepth = null, bool includeIgnored = false)
    {
        var fullPath = Path.GetFullPath(directory);

        try
        {
            if (!Directory.Exists(fullPath))
                return new(fullPath, TreeStatus.NotFound, []);

            var counts = new TreeCounts();
            var entries = ReadChildren(new DirectoryInfo(fullPath), 1, maxDepth, includeIgnored, counts);
            return new(fullPath, TreeStatus.Built, entries, counts.Files, counts.Directories, counts.Skipped);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Security.SecurityException)
        {
            return new(fullPath, TreeStatus.Failed, [], Error: ex.Message);
        }
    }

    private static List<TreeNode> ReadChildren(DirectoryInfo directory, int depth, int? maxDepth, bool includeIgnored, TreeCounts counts)
    {
        var entries = directory.GetFileSystemInfos()
            .Where(entry => includeIgnored || entry is not DirectoryInfo || !IgnoredDirectories.Contains(entry.Name))
            .OrderBy(entry => entry is DirectoryInfo ? 0 : 1)
            .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase);

        var nodes = new List<TreeNode>();
        foreach (var entry in entries)
        {
            if (entry is not DirectoryInfo sub)
            {
                counts.Files++;
                nodes.Add(new(entry.Name, false, []));
                continue;
            }

            counts.Directories++;
            if (sub.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                nodes.Add(new(sub.Name, true, [], IsLink: true));
                continue;
            }

            if (maxDepth is { } max && depth >= max)
            {
                nodes.Add(new(sub.Name, true, []));
                continue;
            }

            try
            {
                nodes.Add(new(sub.Name, true, ReadChildren(sub, depth + 1, maxDepth, includeIgnored, counts)));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                counts.Skipped++;
                nodes.Add(new(sub.Name, true, [], IsInaccessible: true));
            }
        }

        return nodes;
    }
}
