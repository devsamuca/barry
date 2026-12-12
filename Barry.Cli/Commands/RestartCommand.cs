using System.CommandLine;
using Barry.Cli.Enums;
using Barry.Cli.Services;

namespace Barry.Cli.Commands;

public static class RestartCommand
{
    public static Command Build(SystemPower? power = null) =>
        PowerCommand.Build(PowerAction.Restart, "restart", "reboot", power);
}
