using Barry.Cli.Commands;
using Barry.Cli.Models;
using Barry.Cli.Services;
using Barry.Cli.Tests.Fakes;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class TemplateCommandTests : IDisposable
{
    private readonly TempDirectory _temp = new();
    private readonly TemplateStore _store;
    private readonly FakeTemplateRunner _runner = new();

    public TemplateCommandTests() => _store = new TemplateStore(_temp.Combine("templates"));

    public void Dispose() => _temp.Dispose();

    private CliResult Run(params string[] args) =>
        CliRunner.Run(TemplateCommand.Build(_store, _runner.Build()), ["template", .. args]);

    private void Save(string name, IReadOnlyList<string> steps, IReadOnlyList<string>? parameters = null, string? shell = null, string? description = null) =>
        _store.Save(new Template
        {
            Name = name,
            Steps = steps,
            Parameters = parameters ?? [],
            Shell = shell,
            Description = description
        });

    [Fact]
    public void Runs_every_step_in_order_with_the_default_shell()
    {
        Save("ts", ["npm init -y", "npx tsc --init"]);

        var result = Run("ts");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal([("default-shell", "npm init -y"), ("default-shell", "npx tsc --init")], _runner.Steps);
        Assert.Equal(["[1/2] npm init -y", "[2/2] npx tsc --init", "Template 'ts' finished."], result.OutputLines);
    }

    [Fact]
    public void Uses_the_shell_of_the_template()
    {
        Save("ts", ["dir"], shell: "cmd");

        Run("ts");

        Assert.Equal("cmd", _runner.Steps.Single().Shell);
    }

    [Fact]
    public void Fills_in_the_parameters()
    {
        Save("ts", ["echo {name} {kind} {other}"], ["name", "kind"]);

        var result = Run("ts", "my-app", "lib");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("echo my-app lib {other}", _runner.Steps.Single().Command);
    }

    [Fact]
    public void Missing_values_are_an_error()
    {
        Save("ts", ["echo {name}"], ["name"]);

        var result = Run("ts");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("expects 1 value(s): <name>", result.Error);
        Assert.Empty(_runner.Steps);
    }

    [Fact]
    public void Extra_values_are_an_error()
    {
        Save("ts", ["echo"]);

        var result = Run("ts", "extra");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("takes no values", result.Error);
    }

    [Fact]
    public void Stops_at_the_first_failing_step()
    {
        Save("ts", ["one", "two", "three"]);
        _runner.ExitCodes["two"] = 3;

        var result = Run("ts");

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(["one", "two"], _runner.Steps.Select(s => s.Command));
        Assert.Contains("Step 2 failed with exit code 3: two", result.Error);
    }

    [Fact]
    public void Continue_on_error_runs_the_remaining_steps()
    {
        Save("ts", ["one", "two", "three"]);
        _runner.ExitCodes["two"] = 3;

        var result = Run("ts", "--continue-on-error");

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(["one", "two", "three"], _runner.Steps.Select(s => s.Command));
        Assert.Contains("finished with 1 failed step(s)", result.Error);
    }

    [Fact]
    public void Dry_run_prints_the_commands_without_running_them()
    {
        Save("ts", ["mkdir {name}", "git init"], ["name"]);

        var result = Run("ts", "app", "--dry-run");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(["mkdir app", "git init"], result.OutputLines);
        Assert.Empty(_runner.Steps);
    }

    [Fact]
    public void Unknown_template_is_an_error()
    {
        var result = Run("nope");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("No template named 'nope'", result.Error);
    }

    [Fact]
    public void Template_without_steps_is_an_error()
    {
        Save("empty", []);

        var result = Run("empty");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("has no steps", result.Error);
    }

    [Fact]
    public void Add_with_steps_saves_the_template()
    {
        var result = Run("add", "ts", "-s", "mkdir {name}", "-s", "git init", "-p", "name", "-d", "TypeScript");

        Assert.Equal(0, result.ExitCode);
        var template = _store.Load("ts").Template!;
        Assert.Equal(["mkdir {name}", "git init"], template.Steps);
        Assert.Equal(["name"], template.Parameters);
        Assert.Equal("TypeScript", template.Description);
        Assert.Empty(_runner.EditedPaths);
    }

    [Fact]
    public void Add_without_steps_opens_the_editor()
    {
        var result = Run("add", "ts");

        Assert.Equal(0, result.ExitCode);
        Assert.True(_store.Exists("ts"));
        Assert.Equal([_store.PathOf("ts")], _runner.EditedPaths);
    }

    [Fact]
    public void Add_does_not_overwrite()
    {
        Save("ts", ["old"]);

        var result = Run("add", "ts", "-s", "new");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("already exists", result.Error);
        Assert.Equal(["old"], _store.Load("ts").Template!.Steps);
    }

    [Theory]
    [InlineData("list")]
    [InlineData("rm")]
    [InlineData("bad/name")]
    public void Add_rejects_invalid_names(string name)
    {
        var result = Run("add", name, "-s", "echo");

        Assert.Equal(1, result.ExitCode);
        Assert.Empty(_store.Names());
    }

    [Fact]
    public void List_shows_names_and_descriptions()
    {
        Save("ts", ["a"], description: "TypeScript");
        Save("go-api", ["a"]);

        var result = Run("list");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(["go-api", "ts      TypeScript"], result.OutputLines);
    }

    [Fact]
    public void Without_a_name_lists_the_templates()
    {
        var result = Run();

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("No templates yet", result.Output);
    }

    [Fact]
    public void Show_prints_the_steps()
    {
        Save("ts", ["mkdir {name}", "git init"], ["name"], description: "TypeScript");

        var result = Run("show", "ts");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Shell:       default-shell (default)", result.OutputLines);
        Assert.Contains("Parameters:  <name>", result.OutputLines);
        Assert.Equal(["  1. mkdir {name}", "  2. git init"], result.OutputLines[^2..]);
    }

    [Fact]
    public void Edit_opens_an_existing_template()
    {
        Save("ts", ["a"]);

        var result = Run("edit", "ts");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal([_store.PathOf("ts")], _runner.EditedPaths);
    }

    [Fact]
    public void Edit_of_unknown_template_is_an_error()
    {
        var result = Run("edit", "nope");

        Assert.Equal(1, result.ExitCode);
        Assert.Empty(_runner.EditedPaths);
    }

    [Fact]
    public void Remove_deletes_the_template()
    {
        Save("ts", ["a"]);

        var result = Run("remove", "ts");

        Assert.Equal(0, result.ExitCode);
        Assert.False(_store.Exists("ts"));
    }

    [Fact]
    public void Remove_of_unknown_template_is_an_error()
    {
        Assert.Equal(1, Run("rm", "nope").ExitCode);
    }
}
