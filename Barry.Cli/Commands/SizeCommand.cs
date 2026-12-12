using System.CommandLine;
using System.Globalization;
using Barry.Cli.Enums;
using Barry.Cli.Models;
using Barry.Cli.Services;

namespace Barry.Cli.Commands;

public static class SizeCommand
{
    public static Command Build(SizeCalculator? calculator = null)
    {
        calculator ??= new SizeCalculator();

        var pathsArgument = new Argument<string[]>("paths")
        {
            Description = "File(s) or directory(ies) to measure. Defaults to the current directory.",
            Arity = ArgumentArity.ZeroOrMore
        };
        PathsArgument.RejectUnknownOptions(pathsArgument);

        var bytesOption = new Option<bool>("--bytes", "-b")
        {
            Description = "Show exact sizes in bytes."
        };

        var command = new Command("size", "Show the size of files and directories (including subdirectories).")
        {
            pathsArgument,
            bytesOption
        };
        command.Aliases.Add("du");

        command.SetAction(parseResult =>
        {
            var paths = parseResult.GetValue(pathsArgument) is { Length: > 0 } given ? given : ["."];
            var exactBytes = parseResult.GetValue(bytesOption);
            var output = parseResult.InvocationConfiguration.Output;
            var error = parseResult.InvocationConfiguration.Error;

            string Format(long bytes) => exactBytes
                ? bytes.ToString("N0", CultureInfo.InvariantCulture) + " bytes"
                : SizeFormatter.Format(bytes);

            var exitCode = 0;
            long total = 0;
            var measured = 0;
            foreach (var path in paths)
            {
                var result = calculator.Calculate(path);
                switch (result.Status)
                {
                    case SizeStatus.Calculated:
                        output.WriteLine($"{Format(result.Bytes)}\t{result.Path}{Details(result)}");
                        if (result.Skipped > 0)
                            output.WriteLine($"\tSkipped {result.Skipped} item(s) without permission; the real size may be larger.");
                        total += result.Bytes;
                        measured++;
                        break;
                    case SizeStatus.NotFound:
                        error.WriteLine($"Not found: {result.Path}");
                        exitCode = 1;
                        break;
                    case SizeStatus.Failed:
                        error.WriteLine($"Error measuring {result.Path}: {result.Error}");
                        exitCode = 1;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(result.Status), result.Status, null);
                }
            }

            if (measured > 1)
                output.WriteLine($"{Format(total)}\tTotal");

            return exitCode;
        });

        return command;
    }

    private static string Details(SizeResult result) =>
        result.IsDirectory ? $" ({result.Files} file(s), {result.Directories} folder(s))" : string.Empty;
}
