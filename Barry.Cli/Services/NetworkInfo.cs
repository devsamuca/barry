using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Barry.Cli.Models;

namespace Barry.Cli.Services;

public sealed class NetworkInfo(
    Func<IReadOnlyList<NetworkAddress>>? localAddresses = null,
    Func<CancellationToken, Task<string>>? publicAddress = null)
{
    public const string PublicAddressUrl = "https://api.ipify.org";

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(5) };

    private readonly Func<IReadOnlyList<NetworkAddress>> _localAddresses = localAddresses ?? ReadLocalAddresses;
    private readonly Func<CancellationToken, Task<string>> _publicAddress = publicAddress ?? FetchPublicAddress;

    public IReadOnlyList<NetworkAddress> LocalAddresses() => _localAddresses();

    public Task<string> PublicAddress(CancellationToken cancellationToken) => _publicAddress(cancellationToken);

    private static IReadOnlyList<NetworkAddress> ReadLocalAddresses() =>
        NetworkInterface.GetAllNetworkInterfaces()
            .Where(nic => nic.OperationalStatus == OperationalStatus.Up
                          && nic.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel))
            .SelectMany(nic => nic.GetIPProperties().UnicastAddresses
                .Where(address => address.Address.AddressFamily == AddressFamily.InterNetwork)
                .Select(address => new NetworkAddress(nic.Name, address.Address.ToString())))
            .ToList();

    private static async Task<string> FetchPublicAddress(CancellationToken cancellationToken)
    {
        var text = (await Http.GetStringAsync(PublicAddressUrl, cancellationToken)).Trim();
        if (!IPAddress.TryParse(text, out var address))
            throw new InvalidOperationException($"unexpected answer from {PublicAddressUrl}");
        return address.ToString();
    }
}
