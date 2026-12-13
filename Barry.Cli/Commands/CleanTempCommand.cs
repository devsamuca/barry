using System.CommandLine;
using Spectre.Console;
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
            var output = Terminal.Create(parseResult.InvocationConfiguration.Output);
            var error = Terminal.Create(parseResult.InvocationConfiguration.Error);

            if (directories is null && !OperatingSystem.IsWindows())
            {
                error.Error("clean-temp only works on Windows.");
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
                        output.MarkupLineInterpolated($"[bold blue]{result.Directory}[/]");
                        output.MarkupLineInterpolated($"  [green]{verb}[/] {result.FilesDeleted} file(s) and {result.DirectoriesDeleted} folder(s), [bold]{SizeFormatter.Format(result.BytesFreed)}[/].");
                        if (result.Skipped > 0)
                            output.MarkupLineInterpolated($"  [yellow]Skipped {result.Skipped} item(s) in use or without permission.[/]");
                        break;
                    case TempCleanStatus.NotFound:
                        output.MarkupLineInterpolated($"[bold blue]{result.Directory}[/]");
                        output.MarkupLine(Terminal.Hint("  Folder not found, nothing to clean."));
                        break;
                    case TempCleanStatus.Failed:
                        error.Error($"Error cleaning {result.Directory}: {result.Error}");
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
