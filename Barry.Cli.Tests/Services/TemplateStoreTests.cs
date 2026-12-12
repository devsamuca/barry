using Barry.Cli.Enums;
using Barry.Cli.Models;
using Barry.Cli.Services;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Services;

public sealed class TemplateStoreTests : IDisposable
{
    private readonly TempDirectory _temp = new();
    private readonly TemplateStore _store;

    public TemplateStoreTests() => _store = new TemplateStore(_temp.Combine("templates"));

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void Missing_directory_has_no_templates()
    {
        Assert.Empty(_store.Names());
    }

    [Fact]
    public void Saved_template_is_loaded_back()
    {
        _store.Save(new Template
        {
            Name = "ts",
            Description = "TypeScript",
            Shell = "cmd",
            Parameters = ["name"],
            Steps = ["mkdir {name}", "npm init -y"]
        });

        var result = _store.Load("ts");

        Assert.Equal(TemplateLoadStatus.Found, result.Status);
        Assert.Equal("ts", result.Template!.Name);
        Assert.Equal("TypeScript", result.Template.Description);
        Assert.Equal("cmd", result.Template.Shell);
        Assert.Equal(["name"], result.Template.Parameters);
        Assert.Equal(["mkdir {name}", "npm init -y"], result.Template.Steps);
    }

    [Fact]
    public void Names_are_sorted()
    {
        _temp.CreateFile("templates/zeta.json", "{}");
        _temp.CreateFile("templates/Alpha.json", "{}");
        _temp.CreateFile("templates/notes.txt", "");

        Assert.Equal(["Alpha", "zeta"], _store.Names());
    }

    [Fact]
    public void Missing_fields_become_empty_lists()
    {
        _temp.CreateFile("templates/empty.json", "{ \"parameters\": null }");

        var result = _store.Load("empty");

        Assert.Equal(TemplateLoadStatus.Found, result.Status);
        Assert.Empty(result.Template!.Parameters);
        Assert.Empty(result.Template.Steps);
    }

    [Fact]
    public void Trailing_commas_are_allowed()
    {
        _temp.CreateFile("templates/loose.json", """
            {
              "Steps": ["npm i",],
            }
            """);

        Assert.Equal(["npm i"], _store.Load("loose").Template!.Steps);
    }

    [Fact]
    public void Invalid_json_is_reported()
    {
        _temp.CreateFile("templates/broken.json", "{ steps: ");

        var result = _store.Load("broken");

        Assert.Equal(TemplateLoadStatus.Invalid, result.Status);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void Unknown_template_is_not_found()
    {
        Assert.Equal(TemplateLoadStatus.NotFound, _store.Load("nope").Status);
    }

    [Fact]
    public void Remove_deletes_the_file()
    {
        _store.Save(new Template { Name = "ts" });

        Assert.True(_store.Remove("ts"));
        Assert.False(_store.Exists("ts"));
        Assert.False(_store.Remove("ts"));
    }

    [Theory]
    [InlineData("typescript-project", true)]
    [InlineData("node_api.v2", true)]
    [InlineData("-x", false)]
    [InlineData("../evil", false)]
    [InlineData("a b", false)]
    [InlineData("", false)]
    public void Validates_names(string name, bool valid)
    {
        Assert.Equal(valid, TemplateStore.IsValidName(name));
    }
}
