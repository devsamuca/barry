using System.CommandLine;

namespace Barry.Cli.Commands;

public static class HelpCommand
{
    public static Command Build(RootCommand root)
    {
        var commandArgument = new Argument<string[]>("command")
        {
            Description = "Command to show help for (e.g. create).",
            Arity = ArgumentArity.ZeroOrMore
        };

        var command = new Command("help", "Show help for Barry or for a command.")
        {
            commandArgument
        };

        command.SetAction(parseResult =>
        {
            var names = parseResult.GetValue(commandArgument) ?? [];

            Command target = root;
            foreach (var name in names)
            {
                var next = target.Subcommands.FirstOrDefault(c => c.Name == name || c.Aliases.Contains(name));
                if (next is null)
                {
                    Terminal.Create(parseResult.InvocationConfiguration.Error).Error(
                        $"Unknown command: {string.Join(' ', names)}. Run 'barry help' to see the available commands.");
                    return 1;
                }
                target = next;
            }

            return root.Parse([.. names, "--help"]).Invoke(parseResult.InvocationConfiguration);
        });

        return command;
    }
}
