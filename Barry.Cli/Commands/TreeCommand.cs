using System.CommandLine;
using Spectre.Console;
using Barry.Cli.Enums;
using Barry.Cli.Services;

namespace Barry.Cli.Commands;

public static class TreeCommand
{
    public static Command Build(TreeBuilder? builder = null)
    {
        builder ??= new TreeBuilder();

        var directoryArgument = new Argument<string>("directory")
        {
            Description = "Directory to show. Defaults to the current directory.",
            Arity = ArgumentArity.ZeroOrOne,
            DefaultValueFactory = _ => "."
        };
        PathsArgument.RejectUnknownOptions(directoryArgument);

        var depthOption = new Option<int?>("--depth", "-d")
        {
            Description = "How many levels to show (1 = only the directory's own entries). Unlimited by default.",
            HelpName = "depth"
        };
        depthOption.Validators.Add(result =>
        {
            if (result.Tokens is [{ Value: var text }] && int.TryParse(text, out var value) && value < 1)
                result.AddError("--depth must be 1 or more.");
        });

        var allOption = new Option<bool>("--all", "-a")
        {
            Description = $"Also show {string.Join(", ", TreeBuilder.IgnoredDirectories.Order(StringComparer.Ordinal))}."
        };

        var command = new Command("tree", "Show the files and folders of a directory as a tree.")
        {
            directoryArgument,
            depthOption,
            allOption
        };

        command.SetAction(parseResult =>
        {
            var directory = parseResult.GetValue(directoryArgument) ?? ".";
            var depth = parseResult.GetValue(depthOption);
            var all = parseResult.GetValue(allOption);
            var output = Terminal.Create(parseResult.InvocationConfiguration.Output);
            var error = Terminal.Create(parseResult.InvocationConfiguration.Error);

            var result = builder.Build(directory, depth, all);
            switch (result.Status)
            {
                case TreeStatus.Built:
                    output.MarkupLineInterpolated($"[bold blue]{result.Directory}[/]");
                    foreach (var line in TreeRenderer.Render(result.Entries))
                        output.MarkupLine(line);
                    output.WriteLine();
                    output.MarkupLine(Terminal.Hint($"{result.Directories} folder(s), {result.Files} file(s)"));
                    if (result.Skipped > 0)
                        output.MarkupLineInterpolated($"[yellow]Skipped {result.Skipped} folder(s) without permission.[/]");
                    return 0;
                case TreeStatus.NotFound:
                    error.Error($"Directory not found: {result.Directory}");
                    return 1;
                case TreeStatus.Failed:
                    error.Error($"Error reading {result.Directory}: {result.Error}");
                    return 1;
                default:
                    throw new ArgumentOutOfRangeException(nameof(result.Status), result.Status, null);
            }
        });

        return command;
    }
}
