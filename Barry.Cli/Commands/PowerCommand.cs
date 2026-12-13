using System.CommandLine;
using Spectre.Console;
using Barry.Cli.Enums;
using Barry.Cli.Models;
using Barry.Cli.Services;

namespace Barry.Cli.Commands;

public static class PowerCommand
{
    public const int DefaultDelaySeconds = 30;
    private const int MaxDelaySeconds = 315_360_000;

    public static Command Build(PowerAction action, string name, string alias, SystemPower? power = null)
    {
        power ??= new SystemPower();

        var (verb, gerund, noun) = action switch
        {
            PowerAction.Restart => ("restart", "Restarting", "Restart"),
            PowerAction.Shutdown => ("shut down", "Shutting down", "Shutdown"),
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, null)
        };

        var delayOption = new Option<int>("--delay", "-t")
        {
            Description = $"Seconds to wait before the {noun.ToLowerInvariant()}. Windows shows a warning meanwhile.",
            HelpName = "seconds",
            DefaultValueFactory = _ => DefaultDelaySeconds
        };
        delayOption.Validators.Add(result =>
        {
            if (result.Tokens is [{ Value: var text }] && int.TryParse(text, out var value) && value is < 0 or > MaxDelaySeconds)
                result.AddError($"--delay must be between 0 and {MaxDelaySeconds}.");
        });

        var nowOption = new Option<bool>("--now")
        {
            Description = $"{Capitalize(verb)} immediately (same as --delay 0)."
        };

        var forceOption = new Option<bool>("--force", "-f")
        {
            Description = "Close running apps without waiting for them. Unsaved work is lost."
        };

        var cancelOption = new Option<bool>("--cancel", "-c")
        {
            Description = "Cancel a pending restart or shutdown."
        };

        var command = new Command(name, $"{Capitalize(verb)} the computer.")
        {
            delayOption,
            nowOption,
            forceOption,
            cancelOption
        };
        command.Aliases.Add(alias);

        command.Validators.Add(result =>
        {
            var delayGiven = result.GetResult(delayOption) is { Implicit: false };
            var now = result.GetValue(nowOption);
            var cancel = result.GetValue(cancelOption);

            if (now && delayGiven)
                result.AddError("Use either --now or --delay, not both.");
            if (cancel && (now || delayGiven || result.GetValue(forceOption)))
                result.AddError("--cancel cannot be combined with other options.");
        });

        command.SetAction(parseResult =>
        {
            var output = Terminal.Create(parseResult.InvocationConfiguration.Output);
            var error = Terminal.Create(parseResult.InvocationConfiguration.Error);

            if (!OperatingSystem.IsWindows())
            {
                error.Error($"{name} only works on Windows.");
                return 1;
            }

            if (parseResult.GetValue(cancelOption))
            {
                var cancelled = power.Cancel();
                if (cancelled.ExitCode != 0)
                {
                    error.Error($"Could not cancel: {Message(cancelled)}");
                    return 1;
                }
                output.MarkupLine("[green]Pending restart or shutdown cancelled.[/]");
                return 0;
            }

            var delay = parseResult.GetValue(nowOption) ? 0 : parseResult.GetValue(delayOption);
            var result = power.Schedule(action, delay, parseResult.GetValue(forceOption));
            if (result.ExitCode != 0)
            {
                error.Error($"Could not {verb}: {Message(result)}");
                return 1;
            }

            if (delay == 0)
                output.MarkupLineInterpolated($"[yellow]{gerund} now.[/]");
            else
                output.MarkupLine($"[yellow]{gerund} in [bold]{delay}[/] second(s).[/] {Terminal.Hint($"Run 'barry {name} --cancel' to abort.")}");
            return 0;
        });

        return command;
    }

    private static string Capitalize(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    private static string Message(ProcessResult result)
    {
        var text = string.IsNullOrWhiteSpace(result.Error) ? result.Output : result.Error;
        return string.IsNullOrWhiteSpace(text) ? $"{SystemPower.ShutdownExe} exited with code {result.ExitCode}." : text;
    }
}
