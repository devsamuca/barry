using Barry.Cli.Enums;
using Barry.Cli.Models;

namespace Barry.Cli.Services;

public sealed class FileDeleter
{
    public FileDeletionResult Delete(string path)
    {
        var fullPath = Path.GetFullPath(path);

        try
        {
            if (Directory.Exists(fullPath))
                return new(fullPath, FileDeletionStatus.Failed, "it is a directory, not a file");

            if (!File.Exists(fullPath))
                return new(fullPath, FileDeletionStatus.NotFound);

            File.Delete(fullPath);
            return new(fullPath, FileDeletionStatus.Deleted);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new(fullPath, FileDeletionStatus.Failed, ex.Message);
        }
    }
}
