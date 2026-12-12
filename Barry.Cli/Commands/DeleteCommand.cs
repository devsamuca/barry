using System.CommandLine;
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
            var output = parseResult.InvocationConfiguration.Output;
            var error = parseResult.InvocationConfiguration.Error;

            var exitCode = 0;
            foreach (var path in paths)
            {
                var result = deleter.Delete(path);
                switch (result.Status)
                {
                    case FileDeletionStatus.Deleted:
                        output.WriteLine($"Deleted: {result.Path}");
                        break;
                    case FileDeletionStatus.NotFound when force:
                        break;
                    case FileDeletionStatus.NotFound:
                        error.WriteLine($"Not found: {result.Path}");
                        exitCode = 1;
                        break;
                    case FileDeletionStatus.Failed:
                        error.WriteLine($"Error deleting {result.Path}: {result.Error}");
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
