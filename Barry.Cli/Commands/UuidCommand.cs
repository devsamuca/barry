using System.CommandLine;
using Spectre.Console;

namespace Barry.Cli.Commands;

public static class UuidCommand
{
    private const int MaxCount = 10_000;

    public static Command Build(Func<Guid>? newGuid = null)
    {
        newGuid ??= Guid.NewGuid;

        var countOption = new Option<int>("--count", "-n")
        {
            Description = $"How many UUIDs to generate (1-{MaxCount}).",
            HelpName = "count",
            DefaultValueFactory = _ => 1
        };
        countOption.Validators.Add(result =>
        {
            if (result.Tokens is [{ Value: var text }] && int.TryParse(text, out var value) && value is < 1 or > MaxCount)
                result.AddError($"--count must be between 1 and {MaxCount}.");
        });

        var upperOption = new Option<bool>("--upper", "-u")
        {
            Description = "Use uppercase letters."
        };

        var command = new Command("uuid", "Generate random UUIDs (version 4).")
        {
            countOption,
            upperOption
        };
        command.Aliases.Add("guid");

        command.SetAction(parseResult =>
        {
            var count = parseResult.GetValue(countOption);
            var upper = parseResult.GetValue(upperOption);
            var output = Terminal.Create(parseResult.InvocationConfiguration.Output);

            for (var i = 0; i < count; i++)
            {
                var text = newGuid().ToString("D");
                output.MarkupLineInterpolated($"[cyan]{(upper ? text.ToUpperInvariant() : text)}[/]");
            }

            return 0;
        });

        return command;
    }
}
