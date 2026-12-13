using System.CommandLine;
using Spectre.Console;
using Barry.Cli.Enums;
using Barry.Cli.Services;

namespace Barry.Cli.Commands;

public static class ListCommand
{
    public static Command Build(FileLister? lister = null)
    {
        lister ??= new FileLister();

        var directoryArgument = new Argument<string>("directory")
        {
            Description = "Directory to list. Defaults to the current directory.",
            Arity = ArgumentArity.ZeroOrOne,
            DefaultValueFactory = _ => "."
        };
        PathsArgument.RejectUnknownOptions(directoryArgument);

        var recursiveOption = new Option<bool>("--recursive", "-r")
        {
            Description = "Include files in subdirectories."
        };

        var patternOption = new Option<string>("--pattern", "-p")
        {
            Description = "Filter by file name (supports * and ?, e.g. \"*.cs\").",
            HelpName = "pattern",
            DefaultValueFactory = _ => "*"
        };

        var sizesOption = new Option<bool>("--sizes", "-a")
        {
            Description = "Show the size of each file and folder."
        };

        var command = new Command("list", "List the files in a directory.")
        {
            directoryArgument,
            recursiveOption,
            patternOption,
            sizesOption
        };
        command.Aliases.Add("ls");

        command.SetAction(parseResult =>
        {
            var directory = parseResult.GetValue(directoryArgument) ?? ".";
            var recursive = parseResult.GetValue(recursiveOption);
            var pattern = parseResult.GetValue(patternOption) ?? "*";
            var showSizes = parseResult.GetValue(sizesOption);
            var output = Terminal.Create(parseResult.InvocationConfiguration.Output);
            var error = Terminal.Create(parseResult.InvocationConfiguration.Error);

            var result = lister.List(directory, pattern, recursive, showSizes);
            switch (result.Status)
            {
                case FileListingStatus.Listed:
                    if (result.Files.Count == 0 && result.Folders.Count == 0)
                    {
                        output.MarkupLine(Terminal.Hint("No files found."));
                        return 0;
                    }

                    output.MarkupLineInterpolated($"[bold blue]{result.Directory}[/]");

                    var groups = result.Files
                        .GroupBy(file => Path.GetDirectoryName(file.Path) ?? string.Empty)
                        .OrderBy(group => group.Key.Length > 0)
                        .ThenBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
                        .ToList();

                    long FolderBytes(string folder) => result.Files
                        .Where(file => file.Path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                        .Sum(file => file.Bytes);

                    var width = showSizes
                        ? result.Files.Select(file => file.Bytes)
                            .Concat(groups.Where(group => group.Key.Length > 0).Select(group => FolderBytes(group.Key)))
                            .Concat(result.Folders.Select(folder => folder.Bytes))
                            .Max(bytes => SizeFormatter.Format(bytes).Length)
                        : 0;

                    string Size(long bytes, string style) => showSizes
                        ? $"[{style}]{Markup.Escape(SizeFormatter.Format(bytes).PadLeft(width))}[/]  "
                        : string.Empty;

                    foreach (var group in groups)
                    {
                        var indent = string.Empty;
                        if (group.Key.Length > 0)
                        {
                            output.WriteLine();
                            output.MarkupLine($"  {Size(FolderBytes(group.Key), "bold")}[blue]{Markup.Escape(group.Key + Path.DirectorySeparatorChar)}[/]");
                            indent = "  ";
                        }

                        foreach (var file in group)
                        {
                            var name = Path.GetFileName(file.Path);
                            output.MarkupLine($"  {Size(file.Bytes, "grey")}{indent}[{FileColors.For(name)}]{Markup.Escape(name)}[/]");
                        }
                    }

                    foreach (var folder in result.Folders)
                        output.MarkupLine($"  {Size(folder.Bytes, "bold")}[blue]{Markup.Escape(folder.Path + Path.DirectorySeparatorChar)}[/]");

                    var counts = result.Folders.Count > 0
                        ? $"{result.Files.Count} file(s), {result.Folders.Count} folder(s)"
                        : $"{result.Files.Count} file(s)";
                    var total = result.Files.Sum(file => file.Bytes) + result.Folders.Sum(folder => folder.Bytes);

                    output.WriteLine();
                    output.MarkupLine(showSizes
                        ? $"{Terminal.Hint(counts + ",")} [bold green]{SizeFormatter.Format(total)}[/]"
                        : Terminal.Hint(counts));
                    return 0;
                case FileListingStatus.NotFound:
                    error.Error($"Directory not found: {result.Directory}");
                    return 1;
                case FileListingStatus.Failed:
                    error.Error($"Error listing {result.Directory}: {result.Error}");
                    return 1;
                default:
                    throw new ArgumentOutOfRangeException(nameof(result.Status), result.Status, null);
            }
        });

        return command;
    }
}
