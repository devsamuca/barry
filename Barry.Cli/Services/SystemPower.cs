using System.Globalization;
using Barry.Cli.Enums;
using Barry.Cli.Models;

namespace Barry.Cli.Services;

public sealed class SystemPower(Func<string, IReadOnlyList<string>, ProcessResult>? runProcess = null)
{
    public const string ShutdownExe = "shutdown.exe";

    private readonly Func<string, IReadOnlyList<string>, ProcessResult> _runProcess = runProcess ?? ProcessRunner.Run;

    public ProcessResult Schedule(PowerAction action, int delaySeconds, bool force)
    {
        var (flag, comment) = action switch
        {
            PowerAction.Restart => ("/r", "Restart requested by Barry CLI."),
            PowerAction.Shutdown => ("/s", "Shutdown requested by Barry CLI."),
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, null)
        };

        List<string> arguments = [flag, "/t", delaySeconds.ToString(CultureInfo.InvariantCulture)];
        if (force)
            arguments.Add("/f");
        arguments.AddRange(["/c", comment]);
        return _runProcess(ShutdownExe, arguments);
    }

    public ProcessResult Cancel() => _runProcess(ShutdownExe, ["/a"]);
}
