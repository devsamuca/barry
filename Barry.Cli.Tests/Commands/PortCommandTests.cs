using Barry.Cli.Commands;
using Barry.Cli.Services;
using Barry.Cli.Tests.Fakes;
using Barry.Cli.Tests.Helpers;

namespace Barry.Cli.Tests.Commands;

public sealed class PortCommandTests
{
    private const string Netstat = """

        Active Connections

          Proto  Local Address          Foreign Address        State           PID
          TCP    0.0.0.0:5000           0.0.0.0:0              LISTENING       1234
          TCP    [::]:5000              [::]:0                 LISTENING       1234
          TCP    127.0.0.1:50000        127.0.0.1:5000         ESTABLISHED     999
        """;

    private static CliResult Run(string netstat, params string[] args)
    {
        var runner = new FakeProcessRunner(output: netstat);
        var inspector = new PortInspector(runner.Run, pid => pid == 1234 ? "node" : null);
        return CliRunner.Run(PortCommand.Build(inspector), ["port", .. args]);
    }

    [Fact]
    public void Shows_the_process_using_the_port()
    {
        var result = Run(Netstat, "5000");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(
        [
            "Port 5000 is used by:",
            "  node (PID 1234)  TCP 0.0.0.0:5000  LISTENING",
            "  node (PID 1234)  TCP [::]:5000  LISTENING",
            "Run 'barry kill 1234' to stop it."
        ], result.OutputLines);
    }

    [Fact]
    public void Reports_free_port()
    {
        var result = Run(Netstat, "8080");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(["No process is using port 8080."], result.OutputLines);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("65536")]
    [InlineData("abc")]
    public void Rejects_invalid_port(string port)
    {
        var result = Run(Netstat, port);

        Assert.NotEqual(0, result.ExitCode);
    }

    [Fact]
    public void Netstat_failure_is_reported()
    {
        var runner = new FakeProcessRunner(exitCode: 1, error: "boom");

        var result = CliRunner.Run(PortCommand.Build(new PortInspector(runner.Run, _ => null)), "port", "80");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Could not check port 80: boom", result.Error);
    }
}
