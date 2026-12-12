using Barry.Cli.Enums;
using Barry.Cli.Models;

namespace Barry.Cli.Services;

public sealed class SizeCalculator
{
    public SizeResult Calculate(string path)
    {
        var fullPath = Path.GetFullPath(path);

        try
        {
            if (File.Exists(fullPath))
                return new(fullPath, SizeStatus.Calculated, Bytes: new FileInfo(fullPath).Length, Files: 1);

            if (!Directory.Exists(fullPath))
                return new(fullPath, SizeStatus.NotFound);

            return CalculateDirectory(new DirectoryInfo(fullPath));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new(fullPath, SizeStatus.Failed, Error: ex.Message);
        }
    }

    private static SizeResult CalculateDirectory(DirectoryInfo root)
    {
        long bytes = 0;
        int files = 0, directories = 0, skipped = 0;
        var pending = new Stack<DirectoryInfo>([root]);

        while (pending.TryPop(out var directory))
        {
            FileSystemInfo[] entries;
            try
            {
                entries = directory.GetFileSystemInfos();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                if (directory == root)
                    throw;
                skipped++;
                continue;
            }

            foreach (var entry in entries)
            {
                switch (entry)
                {
                    case FileInfo file:
                        try
                        {
                            bytes += file.Length;
                            files++;
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                        {
                            skipped++;
                        }
                        break;
                    case DirectoryInfo sub:
                        directories++;
                        if (!sub.Attributes.HasFlag(FileAttributes.ReparsePoint))
                            pending.Push(sub);
                        break;
                }
            }
        }

        return new(root.FullName, SizeStatus.Calculated, IsDirectory: true, bytes, files, directories, skipped);
    }
}
