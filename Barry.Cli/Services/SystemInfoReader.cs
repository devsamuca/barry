using System.Runtime.InteropServices;
using Barry.Cli.Models;
using Microsoft.Win32;

namespace Barry.Cli.Services;

public sealed class SystemInfoReader
{
    public SystemInfo Read()
    {
        var memory = OperatingSystem.IsWindows() ? Kernel32.MemoryStatus() : null;

        return new(
            OperatingSystemName(),
            RuntimeInformation.OSArchitecture.ToString(),
            Environment.MachineName,
            CpuName(),
            Environment.ProcessorCount,
            memory?.Total,
            memory?.Available,
            Drives(),
            TimeSpan.FromMilliseconds(Environment.TickCount64));
    }

    private static string OperatingSystemName()
    {
        if (!OperatingSystem.IsWindows())
            return RuntimeInformation.OSDescription.Trim();

        using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        var product = key?.GetValue("ProductName") as string;
        if (string.IsNullOrWhiteSpace(product))
            return RuntimeInformation.OSDescription.Trim();

        var build = Environment.OSVersion.Version.Build;
        if (build >= 22000)
            product = product.Replace("Windows 10", "Windows 11");

        var displayVersion = key?.GetValue("DisplayVersion") as string;
        return string.IsNullOrWhiteSpace(displayVersion)
            ? $"{product} (build {build})"
            : $"{product} {displayVersion} (build {build})";
    }

    private static string CpuName()
    {
        if (OperatingSystem.IsWindows())
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            if (key?.GetValue("ProcessorNameString") is string name && !string.IsNullOrWhiteSpace(name))
                return name.Trim();
        }

        return RuntimeInformation.ProcessArchitecture.ToString();
    }

    private static IReadOnlyList<DriveUsage> Drives() =>
        DriveInfo.GetDrives()
            .Where(drive => drive.DriveType == DriveType.Fixed && drive.IsReady)
            .Select(drive => new DriveUsage(drive.Name, drive.TotalSize, drive.TotalFreeSpace))
            .ToList();
}
