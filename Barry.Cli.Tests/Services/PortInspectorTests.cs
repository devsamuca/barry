using Barry.Cli.Services;
using Barry.Cli.Tests.Fakes;

namespace Barry.Cli.Tests.Services;

public sealed class PortInspectorTests
{
    private const string Netstat = """
          TCP    0.0.0.0:5000           0.0.0.0:0              OUVINDO         1234
          TCP    [::]:50000             [::]:0                 OUVINDO         777
          TCP    127.0.0.1:50001        127.0.0.1:5000         ESTABELECIDA    888
          UDP    0.0.0.0:5000           *:*                                    555
          UDP    [fe80::1%12]:5000      *:*                                    555
        """;

    [Fact]
    public void Finds_tcp_and_udp_usages_of_the_local_port_only()
    {
        var runner = new FakeProcessRunner(output: Netstat);
        var inspector = new PortInspector(runner.Run, pid => $"p{pid}");

        var result = inspector.Find(5000);

        Assert.True(result.Success);
        Assert.Equal([1234, 555, 555], result.Usages.Select(usage => usage.ProcessId));
        Assert.Equal("OUVINDO", result.Usages[0].State);
        Assert.Null(result.Usages[1].State);
        Assert.Equal("[fe80::1%12]:5000", result.Usages[2].LocalAddress);
        Assert.Equal("p555", result.Usages[1].ProcessName);
        Assert.Equal(["-ano"], runner.Calls.Single().Arguments);
    }

    [Fact]
    public void Looks_up_each_process_name_once()
    {
        var lookups = 0;
        var inspector = new PortInspector(new FakeProcessRunner(output: Netstat).Run, pid =>
        {
            lookups++;
            return null;
        });

        inspector.Find(5000);

        Assert.Equal(2, lookups);
    }
}
