using Barry.Cli.Enums;
using Barry.Cli.Models;

namespace Barry.Cli.Services;

public sealed class TempCleaner
{
    public static IReadOnlyList<string> WindowsTempDirectories()
    {
        var userTemp = Path.GetFullPath(Environment.GetEnvironmentVariable("TEMP") ?? Path.GetTempPath());
        var systemRoot = Environment.GetEnvironmentVariable("SystemRoot") ?? @"C:\Windows";
        var windowsTemp = Path.GetFullPath(Path.Combine(systemRoot, "Temp"));

        return new[] { userTemp, windowsTemp }
            .Select(d => d.TrimEnd(Path.DirectorySeparatorChar))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public TempCleanResult Clean(string directory, bool dryRun = false)
    {
        var fullPath = Path.GetFullPath(directory);
        var root = new DirectoryInfo(fullPath);

        if (!root.Exists)
            return new(fullPath, TempCleanStatus.NotFound);

        var stats = new TempCleanStats();
        try
        {
            CleanContents(root, dryRun, stats);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return new(fullPath, TempCleanStatus.Failed, Error: ex.Message);
        }

        return new(fullPath, TempCleanStatus.Cleaned, stats.Files, stats.Directories, stats.Bytes, stats.Skipped);
    }

    private static void CleanContents(DirectoryInfo directory, bool dryRun, TempCleanStats stats)
    {
        foreach (var entry in directory.EnumerateFileSystemInfos())
        {
            switch (entry)
            {
                case FileInfo file:
                    DeleteFile(file, dryRun, stats);
                    break;
                case DirectoryInfo sub when sub.Attributes.HasFlag(FileAttributes.ReparsePoint):
                    TryDelete(() => sub.Delete(recursive: false), dryRun, stats, () => stats.Directories++);
                    break;
                case DirectoryInfo sub:
                    try
                    {
                        CleanContents(sub, dryRun, stats);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
                    {
                        stats.Skipped++;
                        break;
                    }
                    TryDelete(() => sub.Delete(recursive: false), dryRun, stats, () => stats.Directories++);
                    break;
            }
        }
    }

    private static void DeleteFile(FileInfo file, bool dryRun, TempCleanStats stats)
    {
        long size = 0;
        try
        {
            size = file.Length;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        TryDelete(() =>
        {
            if (file.IsReadOnly)
                file.IsReadOnly = false;
            file.Delete();
        }, dryRun, stats, () =>
        {
            stats.Files++;
            stats.Bytes += size;
        });
    }

    private static void TryDelete(Action delete, bool dryRun, TempCleanStats stats, Action onDeleted)
    {
        try
        {
            if (!dryRun)
                delete();
            onDeleted();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            stats.Skipped++;
        }
    }
}
