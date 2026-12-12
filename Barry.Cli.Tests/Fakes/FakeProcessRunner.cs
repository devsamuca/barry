using Barry.Cli.Models;

namespace Barry.Cli.Tests.Fakes;

public sealed class FakeProcessRunner(int exitCode = 0, string error = "", string output = "")
{
    public List<(string FileName, IReadOnlyList<string> Arguments)> Calls { get; } = [];

    public ProcessResult Run(string fileName, IReadOnlyList<string> arguments)
    {
        Calls.Add((fileName, arguments));
        return new(exitCode, output, error);
    }
}