using Barry.Cli.Enums;
using Barry.Cli.Models;

namespace Barry.Cli.Services;

public sealed class FileCreator
{
    public FileCreationResult Create(string path, string? content = null, bool force = false)
    {
        var fullPath = Path.GetFullPath(path);

        try
        {
            if (Directory.Exists(fullPath))
                return new(fullPath, FileCreationStatus.Failed, "a directory with this name already exists");

            var existed = File.Exists(fullPath);
            if (existed && !force)
                return new(fullPath, FileCreationStatus.AlreadyExists);

            var directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllText(fullPath, content ?? string.Empty);

            return new(fullPath, existed ? FileCreationStatus.Overwritten : FileCreationStatus.Created);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new(fullPath, FileCreationStatus.Failed, ex.Message);
        }
    }
}
