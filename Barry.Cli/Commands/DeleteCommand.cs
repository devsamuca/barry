using System.CommandLine;
using Spectre.Console;
using Barry.Cli.Enums;
using Barry.Cli.Services;

namespace Barry.Cli.Commands;

public static class DeleteCommand
{
    public static Command Build(FileDeleter? deleter = null)
    {
        deleter ??= new FileDeleter();

        var pathsArgument = PathsArgument.Create("Path(s) of the file(s) to delete. Directories are never deleted.");

        var forceOption = new Option<bool>("--force", "-f")
        {
            Description = "Ignore files that do not exist, without an error."
        };

        var command = new Command("delete", "Delete one or more files.")
        {
            pathsArgument,
            forceOption
        };
        command.Aliases.Add("rm");

        command.SetAction(parseResult =>
        {
            var paths = parseResult.GetValue(pathsArgument) ?? [];
            var force = parseResult.GetValue(forceOption);
            var output = Terminal.Create(parseResult.InvocationConfiguration.Output);
            var error = Terminal.Create(parseResult.InvocationConfiguration.Error);

            var exitCode = 0;
            foreach (var path in paths)
            {
                var result = deleter.Delete(path);
                switch (result.Status)
                {
                    case FileDeletionStatus.Deleted:
                        output.MarkupLineInterpolated($"[green]Deleted[/] [blue]{result.Path}[/]");
                        break;
                    case FileDeletionStatus.NotFound when force:
                        break;
                    case FileDeletionStatus.NotFound:
                        error.Error($"Not found: {result.Path}");
                        exitCode = 1;
                        break;
                    case FileDeletionStatus.Failed:
                        error.Error($"Error deleting {result.Path}: {result.Error}");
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
