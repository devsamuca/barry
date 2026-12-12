namespace Barry.Cli.Services;

public sealed class TemplateRunner(
    Func<string, string, int>? runStep = null,
    Func<string, int>? openEditor = null,
    Func<string>? defaultShell = null)
{
    private readonly Func<string, string, int> _runStep = runStep ?? ShellRunner.Run;
    private readonly Func<string, int> _openEditor = openEditor ?? ShellRunner.OpenEditor;
    private readonly Func<string> _defaultShell = defaultShell ?? ShellRunner.DefaultShell;

    public int RunStep(string shell, string command) => _runStep(shell, command);

    public int OpenEditor(string path) => _openEditor(path);

    public string DefaultShell() => _defaultShell();
}
