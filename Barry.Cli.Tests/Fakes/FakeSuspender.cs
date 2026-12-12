using Barry.Cli.Models;

namespace Barry.Cli.Tests.Fakes;

public sealed class FakeSuspender(bool success = true, string? error = null)
{
    public int Calls { get; private set; }

    public SuspendResult Suspend()
    {
        Calls++;
        return new(success, error);
    }
}
