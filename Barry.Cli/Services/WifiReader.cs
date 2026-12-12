using Barry.Cli.Models;

namespace Barry.Cli.Services;

public sealed class WifiReader(
    Func<WifiResult>? connections = null,
    Func<WifiConnection, WifiPasswordResult>? password = null)
{
    private readonly Func<WifiResult> _connections = connections ?? WlanApi.Connections;
    private readonly Func<WifiConnection, WifiPasswordResult> _password = password ?? WlanApi.Password;

    public WifiResult Connections() => _connections();

    public WifiPasswordResult Password(WifiConnection connection) => _password(connection);
}
