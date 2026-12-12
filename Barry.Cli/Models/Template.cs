using System.Text.Json.Serialization;

namespace Barry.Cli.Models;

public sealed record Template
{
    [JsonIgnore]
    public string Name { get; init; } = "";

    public string? Description { get; init; }

    public string? Shell { get; init; }

    public IReadOnlyList<string> Parameters { get; init; } = [];

    public IReadOnlyList<string> Steps { get; init; } = [];
}
