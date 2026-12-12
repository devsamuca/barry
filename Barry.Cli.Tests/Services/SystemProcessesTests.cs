using Barry.Cli.Services;

namespace Barry.Cli.Tests.Services;

public sealed class SystemProcessesTests
{
    [Fact]
    public void Never_finds_the_current_process()
    {
        Assert.Empty(SystemProcesses.Find(Environment.ProcessId.ToString()));
    }

    [Fact]
    public void Unknown_process_is_not_found()
    {
        Assert.Empty(SystemProcesses.Find("barry-no-such-process-xyz"));
        Assert.Null(SystemProcesses.NameOf(int.MaxValue));
    }
}
