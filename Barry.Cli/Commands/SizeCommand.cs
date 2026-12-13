using System.CommandLine;
using Spectre.Console;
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
            var output = Terminal.Create(parseResult.InvocationConfiguration.Output);
            var error = Terminal.Create(parseResult.InvocationConfiguration.Error);

            string Format(long bytes) => exactBytes
                ? bytes.ToString("N0", CultureInfo.InvariantCulture) + " bytes"
                : SizeFormatter.Format(bytes);

            var exitCode = 0;
            var measured = new List<SizeResult>();
            foreach (var path in paths)
            {
                var result = calculator.Calculate(path);
                switch (result.Status)
                {
                    case SizeStatus.Calculated:
                        measured.Add(result);
                        break;
                    case SizeStatus.NotFound:
                        error.Error($"Not found: {result.Path}");
                        exitCode = 1;
                        break;
                    case SizeStatus.Failed:
                        error.Error($"Error measuring {result.Path}: {result.Error}");
                        exitCode = 1;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(result.Status), result.Status, null);
                }
            }

            var total = Format(measured.Sum(result => result.Bytes));
            var width = measured.Select(result => Format(result.Bytes).Length).Append(measured.Count > 1 ? total.Length : 0).DefaultIfEmpty(0).Max();
            var indent = new string(' ', width + 2);

            foreach (var result in measured)
            {
                output.MarkupLine($"[bold]{Markup.Escape(Format(result.Bytes).PadLeft(width))}[/]  [blue]{Markup.Escape(result.Path)}[/]{Details(result)}");
                if (result.Skipped > 0)
                    output.MarkupLineInterpolated($"{indent}[yellow]Skipped {result.Skipped} item(s) without permission; the real size may be larger.[/]");
            }

            if (measured.Count > 1)
                output.MarkupLineInterpolated($"[bold green]{total.PadLeft(width)}[/]  [bold]Total[/]");

            return exitCode;
        });

        return command;
    }

    private static string Details(SizeResult result) =>
        result.IsDirectory ? " " + Terminal.Hint($"({result.Files} file(s), {result.Directories} folder(s))") : string.Empty;
}
