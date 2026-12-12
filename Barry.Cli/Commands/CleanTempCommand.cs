using System.CommandLine;
using Barry.Cli.Enums;
using Barry.Cli.Services;

namespace Barry.Cli.Commands;

public static class CleanTempCommand
{
    public static Command Build(TempCleaner? cleaner = null, IReadOnlyList<string>? directories = null)
    {
        cleaner ??= new TempCleaner();

        var dryRunOption = new Option<bool>("--dry-run", "-n")
        {
            Description = "Show what would be deleted, without deleting anything."
        };

        var command = new Command("clean-temp",
            "Delete the contents of the Windows temp folders (%TEMP% and %SystemRoot%\\Temp). " +
            "Files in use are skipped.")
        {
            dryRunOption
        };

        command.SetAction(parseResult =>
        {
            var dryRun = parseResult.GetValue(dryRunOption);
            var output = parseResult.InvocationConfiguration.Output;
            var error = parseResult.InvocationConfiguration.Error;

            if (directories is null && !OperatingSystem.IsWindows())
            {
                error.WriteLine("clean-temp only works on Windows.");
                return 1;
            }

            var exitCode = 0;
            foreach (var directory in directories ?? TempCleaner.WindowsTempDirectories())
            {
                var result = cleaner.Clean(directory, dryRun);
                switch (result.Status)
                {
                    case TempCleanStatus.Cleaned:
                        var verb = dryRun ? "Would delete" : "Deleted";
                        output.WriteLine($"{result.Directory}");
                        output.WriteLine($"  {verb} {result.FilesDeleted} file(s) and {result.DirectoriesDeleted} folder(s), {SizeFormatter.Format(result.BytesFreed)}.");
                        if (result.Skipped > 0)
                            output.WriteLine($"  Skipped {result.Skipped} item(s) in use or without permission.");
                        break;
                    case TempCleanStatus.NotFound:
                        output.WriteLine($"{result.Directory}");
                        output.WriteLine("  Folder not found, nothing to clean.");
                        break;
                    case TempCleanStatus.Failed:
                        error.WriteLine($"Error cleaning {result.Directory}: {result.Error}");
                        exitCode = 1;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(result.Status), result.Status, null);
                }
            }

            return exitCode;
        });

        return command;
    }
}
