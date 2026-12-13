using System.CommandLine;
using System.ComponentModel;
using Spectre.Console;
using Barry.Cli.Enums;
using Barry.Cli.Models;
using Barry.Cli.Services;

namespace Barry.Cli.Commands;

public static class TemplateCommand
{
    private static readonly string[] ReservedNames = ["add", "list", "ls", "show", "edit", "remove", "rm"];

    public static Command Build(TemplateStore? store = null, TemplateRunner? runner = null)
    {
        store ??= new TemplateStore();
        runner ??= new TemplateRunner();

        var nameArgument = new Argument<string?>("name")
        {
            Description = "Template to run. Without a name, lists the templates.",
            Arity = ArgumentArity.ZeroOrOne
        };

        var valuesArgument = new Argument<string[]>("values")
        {
            Description = "Values for the template's parameters, in order.",
            Arity = ArgumentArity.ZeroOrMore
        };

        var dryRunOption = new Option<bool>("--dry-run", "-n")
        {
            Description = "Show the commands without running them."
        };

        var continueOption = new Option<bool>("--continue-on-error", "-k")
        {
            Description = "Keep going when a step fails."
        };

        var command = new Command("template", "Run a saved sequence of commands in the current directory.")
        {
            nameArgument,
            valuesArgument,
            dryRunOption,
            continueOption
        };
        command.Subcommands.Add(BuildAdd(store, runner));
        command.Subcommands.Add(BuildList(store));
        command.Subcommands.Add(BuildShow(store, runner));
        command.Subcommands.Add(BuildEdit(store, runner));
        command.Subcommands.Add(BuildRemove(store));

        command.SetAction(parseResult =>
        {
            var name = parseResult.GetValue(nameArgument);
            var writer = parseResult.InvocationConfiguration.Output;
            var output = Terminal.Create(writer);
            var error = Terminal.Create(parseResult.InvocationConfiguration.Error);

            if (name is null)
                return List(store, output);

            var template = Load(store, name, error);
            if (template is null)
                return 1;

            if (template.Steps.Count == 0)
            {
                error.Error($"Template '{name}' has no steps. Run 'barry template edit {name}' to add them.");
                return 1;
            }

            var values = parseResult.GetValue(valuesArgument) ?? [];
            if (values.Length != template.Parameters.Count)
            {
                error.Error(template.Parameters.Count == 0
                    ? $"Template '{name}' takes no values, but {values.Length} were given."
                    : $"Template '{name}' expects {template.Parameters.Count} value(s): {string.Join(' ', template.Parameters.Select(p => $"<{p}>"))}.");
                return 1;
            }

            var steps = template.Steps.Select(step => Expand(step, template.Parameters, values)).ToList();

            if (parseResult.GetValue(dryRunOption))
            {
                foreach (var step in steps)
                    output.MarkupLineInterpolated($"[bold]{step}[/]");
                return 0;
            }

            var shell = template.Shell ?? runner.DefaultShell();
            var keepGoing = parseResult.GetValue(continueOption);
            var failures = 0;

            for (var i = 0; i < steps.Count; i++)
            {
                output.MarkupLineInterpolated($"[blue][[{i + 1}/{steps.Count}]][/] [bold]{steps[i]}[/]");
                writer.Flush();

                int exitCode;
                try
                {
                    exitCode = runner.RunStep(shell, steps[i]);
                }
                catch (Win32Exception ex)
                {
                    error.Error($"Could not start the shell '{shell}': {ex.Message}");
                    return 1;
                }

                if (exitCode == 0)
                    continue;

                failures++;
                error.Error($"Step {i + 1} failed with exit code {exitCode}: {steps[i]}");
                if (!keepGoing)
                {
                    error.Error("Stopped. Use --continue-on-error to run the remaining steps anyway.");
                    return 1;
                }
            }

            if (failures > 0)
            {
                error.Error($"Template '{name}' finished with {failures} failed step(s).");
                return 1;
            }

            output.MarkupLineInterpolated($"[green]Template '[bold]{name}[/]' finished.[/]");
            return 0;
        });

        return command;
    }

    private static Command BuildAdd(TemplateStore store, TemplateRunner runner)
    {
        var nameArgument = new Argument<string>("name") { Description = "Name of the new template." };
        PathsArgument.RejectUnknownOptions(nameArgument);

        var stepOption = new Option<string[]>("--step", "-s")
        {
            Description = "A command to run. Repeat it for each step. Without steps, the template opens in your editor."
        };

        var descriptionOption = new Option<string?>("--description", "-d")
        {
            Description = "What the template does."
        };

        var parameterOption = new Option<string[]>("--param", "-p")
        {
            Description = "A parameter name, used as {name} in the steps. Repeat it for each parameter."
        };

        var command = new Command("add", "Create a template.")
        {
            nameArgument,
            stepOption,
            descriptionOption,
            parameterOption
        };

        command.SetAction(parseResult =>
        {
            var name = parseResult.GetValue(nameArgument)!;
            var writer = parseResult.InvocationConfiguration.Output;
            var output = Terminal.Create(writer);
            var error = Terminal.Create(parseResult.InvocationConfiguration.Error);

            if (!TemplateStore.IsValidName(name))
            {
                error.Error($"Invalid template name: '{name}'. Use letters, digits, '.', '-' and '_'.");
                return 1;
            }

            if (ReservedNames.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                error.Error($"'{name}' is a template subcommand and cannot be used as a template name.");
                return 1;
            }

            if (store.Exists(name))
            {
                error.Error($"Template '{name}' already exists. Run 'barry template edit {name}' to change it.");
                return 1;
            }

            var steps = parseResult.GetValue(stepOption) ?? [];
            var template = new Template
            {
                Name = name,
                Description = parseResult.GetValue(descriptionOption) ?? (steps.Length == 0 ? "" : null),
                Parameters = parseResult.GetValue(parameterOption) ?? [],
                Steps = steps
            };

            string path;
            try
            {
                path = store.Save(template);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                error.Error($"Could not save template '{name}': {ex.Message}");
                return 1;
            }

            output.MarkupLineInterpolated($"[green]Created template[/] '[bold]{name}[/]' at [blue]{path}[/].");
            return steps.Length == 0 ? Edit(runner, path, writer, error) : 0;
        });

        return command;
    }

    private static Command BuildList(TemplateStore store)
    {
        var command = new Command("list", "List the templates.");
        command.Aliases.Add("ls");
        command.SetAction(parseResult => List(store, Terminal.Create(parseResult.InvocationConfiguration.Output)));
        return command;
    }

    private static Command BuildShow(TemplateStore store, TemplateRunner runner)
    {
        var nameArgument = new Argument<string>("name") { Description = "Template to show." };

        var command = new Command("show", "Show the steps of a template.") { nameArgument };

        command.SetAction(parseResult =>
        {
            var output = Terminal.Create(parseResult.InvocationConfiguration.Output);
            var template = Load(store, parseResult.GetValue(nameArgument)!, Terminal.Create(parseResult.InvocationConfiguration.Error));
            if (template is null)
                return 1;

            const int width = 12;
            var shell = template.Shell is null
                ? $"{Markup.Escape(runner.DefaultShell())} {Terminal.Hint("(default)")}"
                : Markup.Escape(template.Shell);

            output.MarkupLine($"{Terminal.Label("Template:", width)}[bold cyan]{Markup.Escape(template.Name)}[/]");
            if (!string.IsNullOrWhiteSpace(template.Description))
                output.MarkupLine($"{Terminal.Label("Description:", width)}{Markup.Escape(template.Description)}");
            output.MarkupLine($"{Terminal.Label("Shell:", width)}{shell}");
            if (template.Parameters.Count > 0)
                output.MarkupLine($"{Terminal.Label("Parameters:", width)}[yellow]{Markup.Escape(string.Join(' ', template.Parameters.Select(p => $"<{p}>")))}[/]");
            output.MarkupLine($"{Terminal.Label("File:", width)}[blue]{Markup.Escape(store.PathOf(template.Name))}[/]");
            output.MarkupLine("[grey]Steps:[/]");
            if (template.Steps.Count == 0)
                output.MarkupLine(Terminal.Hint("  (none)"));
            for (var i = 0; i < template.Steps.Count; i++)
                output.MarkupLineInterpolated($"  [grey]{i + 1}.[/] [bold]{template.Steps[i]}[/]");
            return 0;
        });

        return command;
    }

    private static Command BuildEdit(TemplateStore store, TemplateRunner runner)
    {
        var nameArgument = new Argument<string>("name") { Description = "Template to edit." };

        var command = new Command("edit", "Open a template in your editor ($VISUAL, $EDITOR or Notepad).") { nameArgument };

        command.SetAction(parseResult =>
        {
            var name = parseResult.GetValue(nameArgument)!;
            var error = Terminal.Create(parseResult.InvocationConfiguration.Error);

            if (!TemplateStore.IsValidName(name) || !store.Exists(name))
            {
                error.Error($"No template named '{name}'. Run 'barry template list' to see them.");
                return 1;
            }

            return Edit(runner, store.PathOf(name), parseResult.InvocationConfiguration.Output, error);
        });

        return command;
    }

    private static Command BuildRemove(TemplateStore store)
    {
        var nameArgument = new Argument<string>("name") { Description = "Template to remove." };

        var command = new Command("remove", "Delete a template.") { nameArgument };
        command.Aliases.Add("rm");

        command.SetAction(parseResult =>
        {
            var name = parseResult.GetValue(nameArgument)!;
            var error = Terminal.Create(parseResult.InvocationConfiguration.Error);

            try
            {
                if (!TemplateStore.IsValidName(name) || !store.Remove(name))
                {
                    error.Error($"No template named '{name}'.");
                    return 1;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                error.Error($"Could not remove template '{name}': {ex.Message}");
                return 1;
            }

            Terminal.Create(parseResult.InvocationConfiguration.Output).MarkupLineInterpolated($"[green]Removed template[/] '[bold]{name}[/]'.");
            return 0;
        });

        return command;
    }

    private static int List(TemplateStore store, IAnsiConsole output)
    {
        var names = store.Names();
        if (names.Count == 0)
        {
            output.MarkupLine(Terminal.Hint("No templates yet. Create one with 'barry template add <name>'."));
            return 0;
        }

        var width = names.Max(n => n.Length);
        foreach (var name in names)
        {
            var description = store.Load(name).Template?.Description;
            if (string.IsNullOrWhiteSpace(description))
                output.MarkupLineInterpolated($"[bold cyan]{name}[/]");
            else
                output.MarkupLineInterpolated($"[bold cyan]{name.PadRight(width)}[/]  [grey]{description}[/]");
        }

        return 0;
    }

    private static Template? Load(TemplateStore store, string name, IAnsiConsole error)
    {
        if (!TemplateStore.IsValidName(name))
        {
            error.Error($"No template named '{name}'. Run 'barry template list' to see them.");
            return null;
        }

        var result = store.Load(name);
        switch (result.Status)
        {
            case TemplateLoadStatus.Found:
                return result.Template;
            case TemplateLoadStatus.NotFound:
                error.Error($"No template named '{name}'. Run 'barry template list' to see them.");
                return null;
            case TemplateLoadStatus.Invalid:
                error.Error($"Template '{name}' could not be read: {result.Error}");
                return null;
            default:
                throw new ArgumentOutOfRangeException(nameof(result.Status), result.Status, null);
        }
    }

    private static int Edit(TemplateRunner runner, string path, TextWriter output, IAnsiConsole error)
    {
        output.Flush();
        try
        {
            runner.OpenEditor(path);
            return 0;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            error.Error($"Could not open an editor: {ex.Message}. Edit {path} by hand.");
            return 1;
        }
    }

    private static string Expand(string step, IReadOnlyList<string> parameters, IReadOnlyList<string> values)
    {
        for (var i = 0; i < parameters.Count; i++)
            step = step.Replace("{" + parameters[i] + "}", values[i]);
        return step;
    }
}
