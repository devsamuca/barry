using Barry.Cli.Models;

namespace Barry.Cli.Services;

public sealed class SystemSuspender(Func<SuspendResult>? suspend = null)
{
    private readonly Func<SuspendResult> _suspend = suspend ?? PowrProf.Sleep;

    public SuspendResult Suspend() => _suspend();
}
