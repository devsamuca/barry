using System.Text.Json;
using System.Text.Json.Serialization;
using Barry.Cli.Models;

namespace Barry.Cli.Services;

[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(Template))]
internal sealed partial class TemplateJsonContext : JsonSerializerContext;
