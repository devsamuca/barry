namespace Barry.Cli.Models;

public sealed record DriveUsage(string Name, long TotalBytes, long FreeBytes)
{
    public long UsedBytes => TotalBytes - FreeBytes;
}
