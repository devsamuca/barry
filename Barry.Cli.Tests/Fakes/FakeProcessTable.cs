using Barry.Cli.Models;

namespace Barry.Cli.Tests.Fakes;

public sealed class FakeProcessTable(params ProcessEntry[] processes)
{
    public List<(int Id, bool EntireTree)> Killed { get; } = [];

    public Dictionary<int, string> Failures { get; } = [];

    public IReadOnlyList<ProcessEntry> Find(string nameOrId) =>
        processes.Where(process => process.Name.Equals(nameOrId, StringComparison.OrdinalIgnoreCase)
                                   || process.Id.ToString() == nameOrId).ToList();

    public string? Kill(int id, bool entireTree)
    {
        if (Failures.TryGetValue(id, out var failure))
            return failure;

        Killed.Add((id, entireTree));
        return null;
    }
}
