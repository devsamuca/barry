using Barry.Cli.Enums;
using Barry.Cli.Models;

namespace Barry.Cli.Services;

public sealed class FileLister
{
    public FileListingResult List(string directory, string pattern = "*", bool recursive = false)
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

            var files = Directory.EnumerateFiles(fullPath, pattern, options)
                .Select(file => Path.GetRelativePath(fullPath, file))
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToList();

            return new(fullPath, FileListingStatus.Listed, files);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new(fullPath, FileListingStatus.Failed, [], ex.Message);
        }
    }
}
