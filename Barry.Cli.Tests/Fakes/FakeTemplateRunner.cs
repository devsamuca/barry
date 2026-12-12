using Barry.Cli.Services;

namespace Barry.Cli.Tests.Fakes;

public sealed class FakeTemplateRunner
{
    public List<(string Shell, string Command)> Steps { get; } = [];

    public List<string> EditedPaths { get; } = [];

    public Dictionary<string, int> ExitCodes { get; } = [];

    public TemplateRunner Build() => new(
        (shell, command) =>
        {
            Steps.Add((shell, command));
            return ExitCodes.GetValueOrDefault(command);
        },
        path =>
        {
            EditedPaths.Add(path);
            return 0;
        },
        () => "default-shell");
}
