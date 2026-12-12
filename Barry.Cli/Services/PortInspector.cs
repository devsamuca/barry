using Barry.Cli.Models;

namespace Barry.Cli.Services;

public sealed class PortInspector(
    Func<string, IReadOnlyList<string>, ProcessResult>? runProcess = null,
    Func<int, string?>? processName = null)
{
    private readonly Func<string, IReadOnlyList<string>, ProcessResult> _runProcess = runProcess ?? ProcessRunner.Run;
    private readonly Func<int, string?> _processName = processName ?? SystemProcesses.NameOf;

    public PortLookupResult Find(int port)
    {
        ProcessResult netstat;
        try
        {
            netstat = _runProcess("netstat.exe", ["-ano"]);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return new(false, [], ex.Message);
        }

        if (netstat.ExitCode != 0)
            return new(false, [], string.IsNullOrWhiteSpace(netstat.Error) ? $"netstat exited with code {netstat.ExitCode}." : netstat.Error);

        var names = new Dictionary<int, string?>();
        var usages = netstat.Output
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Parse)
            .OfType<(string Protocol, string Local, string? State, int Pid, int Port)>()
            .Where(entry => entry.Port == port)
            .Distinct()
            .Select(entry => new PortUsage(
                entry.Protocol,
                entry.Local,
                entry.State,
                entry.Pid,
                names.TryGetValue(entry.Pid, out var name) ? name : names[entry.Pid] = _processName(entry.Pid)))
            .ToList();

        return new(true, usages);
    }

    private static (string Protocol, string Local, string? State, int Pid, int Port)? Parse(string line)
    {
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4)
            return null;

        var protocol = parts[0].ToUpperInvariant();
        var (state, pidText) = protocol switch
        {
            "TCP" when parts.Length >= 5 => (parts[3], parts[4]),
            "UDP" => ((string?)null, parts[3]),
            _ => ((string?)null, (string?)null)
        };

        if (pidText is null || !int.TryParse(pidText, out var pid))
            return null;

        var local = parts[1];
        var separator = local.LastIndexOf(':');
        if (separator < 0 || !int.TryParse(local[(separator + 1)..], out var port))
            return null;

        return (protocol, local, state, pid, port);
    }
}
