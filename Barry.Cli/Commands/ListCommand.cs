using System.CommandLine;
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

        var command = new Command("list", "List the files in a directory.")
        {
            directoryArgument,
            recursiveOption,
            patternOption
        };
        command.Aliases.Add("ls");

        command.SetAction(parseResult =>
        {
            var directory = parseResult.GetValue(directoryArgument) ?? ".";
            var recursive = parseResult.GetValue(recursiveOption);
            var pattern = parseResult.GetValue(patternOption) ?? "*";
            var output = parseResult.InvocationConfiguration.Output;
            var error = parseResult.InvocationConfiguration.Error;

            var result = lister.List(directory, pattern, recursive);
            switch (result.Status)
            {
                case FileListingStatus.Listed:
                    if (result.Files.Count == 0)
                        output.WriteLine("No files found.");
                    foreach (var file in result.Files)
                        output.WriteLine(file);
                    return 0;
                case FileListingStatus.NotFound:
                    error.WriteLine($"Directory not found: {result.Directory}");
                    return 1;
                case FileListingStatus.Failed:
                    error.WriteLine($"Error listing {result.Directory}: {result.Error}");
                    return 1;
                default:
                    throw new ArgumentOutOfRangeException(nameof(result.Status), result.Status, null);
            }
        });

        return command;
    }
}
