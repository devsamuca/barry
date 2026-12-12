using Barry.Cli.Enums;

namespace Barry.Cli.Models;

public sealed record TemplateLoadResult(
    TemplateLoadStatus Status,
    Template? Template = null,
    string? Error = null);
