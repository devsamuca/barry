using System.CommandLine;
using Spectre.Console;
using Barry.Cli.Enums;
using Barry.Cli.Services;

namespace Barry.Cli.Commands;

public static class CreateCommand
{
    public static Command Build(FileCreator? creator = null)
    {
        creator ??= new FileCreator();

        var pathsArgument = PathsArgument.Create(
            "Path(s) of the file(s) to create. Missing directories are created.");

        var contentOption = new Option<string?>("--content", "-c")
        {
            Description = "Initial content of the file.",
            HelpName = "content"
        };

        var forceOption = new Option<bool>("--force", "-f")
        {
            Description = "Overwrite files that already exist."
        };

        var command = new Command("create", "Create one or more files.")
        {
            pathsArgument,
            contentOption,
            forceOption
        };
        command.Aliases.Add("new");

        command.SetAction(parseResult =>
        {
            var paths = parseResult.GetValue(pathsArgument) ?? [];
            var content = parseResult.GetValue(contentOption);
            var force = parseResult.GetValue(forceOption);
            var output = Terminal.Create(parseResult.InvocationConfiguration.Output);
            var error = Terminal.Create(parseResult.InvocationConfiguration.Error);

            var exitCode = 0;
            foreach (var path in paths)
            {
                var result = creator.Create(path, content, force);
                switch (result.Status)
                {
                    case FileCreationStatus.Created:
                        output.MarkupLineInterpolated($"[green]Created[/]     [blue]{result.Path}[/]");
                        break;
                    case FileCreationStatus.Overwritten:
                        output.MarkupLineInterpolated($"[yellow]Overwritten[/] [blue]{result.Path}[/]");
                        break;
                    case FileCreationStatus.AlreadyExists:
                        error.Error($"Already exists (use --force to overwrite): {result.Path}");
                        exitCode = 1;
                        break;
                    case FileCreationStatus.Failed:
                        error.Error($"Error creating {result.Path}: {result.Error}");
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
