using Barry.Cli.Models;

namespace Barry.Cli.Services;

public sealed class ProcessKiller(
    Func<string, IReadOnlyList<ProcessEntry>>? find = null,
    Func<int, bool, string?>? kill = null)
{
    private readonly Func<string, IReadOnlyList<ProcessEntry>> _find = find ?? SystemProcesses.Find;
    private readonly Func<int, bool, string?> _kill = kill ?? SystemProcesses.Kill;

    public IReadOnlyList<ProcessEntry> Find(string nameOrId) => _find(nameOrId);

    public string? Kill(int id, bool entireTree) => _kill(id, entireTree);
}
