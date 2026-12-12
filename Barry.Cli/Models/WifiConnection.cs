namespace Barry.Cli.Models;

public sealed record WifiConnection(
    Guid InterfaceId,
    string Adapter,
    string Ssid,
    string Profile,
    int Signal,
    string Security);
