using Barry.Cli.Enums;
using Barry.Cli.Models;

namespace Barry.Cli.Services;

public sealed class FileLister
{
    public FileListingResult List(string directory, string pattern = "*", bool recursive = false, bool folderSizes = false)
    {
        var fullPath = Path.GetFullPath(directory);

        try
        {
            if (!Directory.Exists(fullPath))
                return new(fullPath, FileListingStatus.NotFound, []);

            var options = new EnumerationOptions
            {
                RecurseSubdirectories = recursive,
                IgnoreInaccessible = true,
                MatchCasing = MatchCasing.CaseInsensitive
            };

            var files = new DirectoryInfo(fullPath).EnumerateFiles(pattern, options)
                .Select(file => new ListedFile(Path.GetRelativePath(fullPath, file.FullName), file.Length))
                .OrderBy(file => file.Path, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var folders = folderSizes && !recursive
                ? new DirectoryInfo(fullPath).EnumerateDirectories("*", options)
                    .Select(folder => Measure(folder, pattern))
                    .Where(folder => pattern == "*" || folder.Files > 0)
                    .Select(folder => folder with { Path = Path.GetRelativePath(fullPath, folder.Path) })
                    .OrderBy(folder => folder.Path, StringComparer.OrdinalIgnoreCase)
                    .ToList()
                : [];

            return new(fullPath, FileListingStatus.Listed, files) { Folders = folders };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new(fullPath, FileListingStatus.Failed, [], ex.Message);
        }
    }

    private static ListedFolder Measure(DirectoryInfo folder, string pattern)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            MatchCasing = MatchCasing.CaseInsensitive
        };

        long bytes = 0;
        var files = 0;
        foreach (var file in folder.EnumerateFiles(pattern, options))
        {
            bytes += file.Length;
            files++;
        }

        return new ListedFolder(folder.FullName, bytes, files);
    }
}
