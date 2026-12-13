using System.Globalization;
using Spectre.Console;

namespace Barry.Cli.Commands;

public static class Terminal
{
    private const int UnboundedWidth = 4096;

    public static IAnsiConsole Create(TextWriter writer)
    {
        var isTerminal =
            (ReferenceEquals(writer, Console.Out) && !Console.IsOutputRedirected) ||
            (ReferenceEquals(writer, Console.Error) && !Console.IsErrorRedirected);

        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = isTerminal ? AnsiSupport.Detect : AnsiSupport.No,
            ColorSystem = isTerminal ? ColorSystemSupport.Detect : ColorSystemSupport.NoColors,
            Interactive = InteractionSupport.No,
            Out = new AnsiConsoleOutput(writer),
            Enrichment = new ProfileEnrichment { UseDefaultEnrichers = isTerminal }
        });

        if (!isTerminal)
        {
            console.Profile.Width = UnboundedWidth;
            console.Profile.Capabilities.Ansi = false;
            console.Profile.Capabilities.ColorSystem = ColorSystem.NoColors;
        }

        return console;
    }

    public static void Error(this IAnsiConsole console, string message) =>
        console.MarkupLine($"[red]{Markup.Escape(message)}[/]");

    public static string Label(string label, int width) =>
        $"[grey]{Markup.Escape(label.PadRight(width))}[/] ";

    public static string Hint(string text) => $"[grey]{Markup.Escape(text)}[/]";

    public static string Percent(double percent) =>
        $"[{(percent >= 90 ? "red" : percent >= 75 ? "yellow" : "green")}]{percent.ToString("0", CultureInfo.InvariantCulture)}%[/]";
}
