using System.Text.Json;
using System.Text.RegularExpressions;
using Barry.Cli.Enums;
using Barry.Cli.Models;

namespace Barry.Cli.Services;

public sealed partial class TemplateStore(string? directory = null)
{
    public string Directory { get; } = directory ?? System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "barry", "templates");

    public static bool IsValidName(string name) => NamePattern().IsMatch(name);

    public string PathOf(string name) => System.IO.Path.Combine(Directory, name + ".json");

    public bool Exists(string name) => File.Exists(PathOf(name));

    public IReadOnlyList<string> Names()
    {
        if (!System.IO.Directory.Exists(Directory))
            return [];

        return System.IO.Directory.EnumerateFiles(Directory, "*.json")
            .Select(System.IO.Path.GetFileNameWithoutExtension)
            .OfType<string>()
            .Where(IsValidName)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public TemplateLoadResult Load(string name)
    {
        var path = PathOf(name);
        if (!File.Exists(path))
            return new(TemplateLoadStatus.NotFound);

        try
        {
            var template = JsonSerializer.Deserialize(File.ReadAllText(path), TemplateJsonContext.Default.Template);
            if (template is null)
                return new(TemplateLoadStatus.Invalid, Error: "the file is empty");

            return new(TemplateLoadStatus.Found, template with
            {
                Name = name,
                Parameters = template.Parameters ?? [],
                Steps = template.Steps ?? []
            });
        }
        catch (JsonException ex)
        {
            return new(TemplateLoadStatus.Invalid, Error: ex.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new(TemplateLoadStatus.Invalid, Error: ex.Message);
        }
    }

    public string Save(Template template)
    {
        System.IO.Directory.CreateDirectory(Directory);
        var path = PathOf(template.Name);
        File.WriteAllText(path, JsonSerializer.Serialize(template, TemplateJsonContext.Default.Template) + Environment.NewLine);
        return path;
    }

    public bool Remove(string name)
    {
        var path = PathOf(name);
        if (!File.Exists(path))
            return false;

        File.Delete(path);
        return true;
    }

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9._-]*$")]
    private static partial Regex NamePattern();
}
