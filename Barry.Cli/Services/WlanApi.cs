using System.ComponentModel;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using Barry.Cli.Enums;
using Barry.Cli.Models;

namespace Barry.Cli.Services;

internal static class WlanApi
{
    private const uint ClientVersion = 2;
    private const uint ErrorServiceNotActive = 1062;
    private const int ConnectedState = 1;
    private const int CurrentConnectionOpcode = 7;
    private const uint GetPlaintextKey = 4;
    private const int InterfaceListHeaderSize = 8;

    [DllImport("wlanapi.dll")]
    private static extern uint WlanOpenHandle(uint clientVersion, IntPtr reserved, out uint negotiatedVersion, out IntPtr clientHandle);

    [DllImport("wlanapi.dll")]
    private static extern uint WlanCloseHandle(IntPtr clientHandle, IntPtr reserved);

    [DllImport("wlanapi.dll")]
    private static extern uint WlanEnumInterfaces(IntPtr clientHandle, IntPtr reserved, out IntPtr interfaceList);

    [DllImport("wlanapi.dll")]
    private static extern uint WlanQueryInterface(
        IntPtr clientHandle, ref Guid interfaceGuid, int opcode, IntPtr reserved,
        out uint dataSize, out IntPtr data, IntPtr opcodeValueType);

    [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)]
    private static extern uint WlanGetProfile(
        IntPtr clientHandle, ref Guid interfaceGuid, string profileName, IntPtr reserved,
        out IntPtr profileXml, ref uint flags, out uint grantedAccess);

    [DllImport("wlanapi.dll")]
    private static extern void WlanFreeMemory(IntPtr memory);

    public static WifiResult Connections()
    {
        uint code;
        IntPtr client;
        try
        {
            code = WlanOpenHandle(ClientVersion, IntPtr.Zero, out _, out client);
        }
        catch (DllNotFoundException)
        {
            return new(WifiStatus.Unavailable, []);
        }

        if (code == ErrorServiceNotActive)
            return new(WifiStatus.Unavailable, []);
        if (code != 0)
            return new(WifiStatus.Failed, [], Message(code));

        try
        {
            code = WlanEnumInterfaces(client, IntPtr.Zero, out var list);
            if (code != 0)
                return new(WifiStatus.Failed, [], Message(code));

            try
            {
                var count = Marshal.ReadInt32(list);
                if (count == 0)
                    return new(WifiStatus.NoAdapter, []);

                var size = Marshal.SizeOf<WlanInterfaceInfo>();
                var connections = new List<WifiConnection>();
                for (var i = 0; i < count; i++)
                {
                    var info = Marshal.PtrToStructure<WlanInterfaceInfo>(list + InterfaceListHeaderSize + i * size);
                    if (info.State == ConnectedState && Query(client, info) is { } connection)
                        connections.Add(connection);
                }

                return new(connections.Count == 0 ? WifiStatus.NotConnected : WifiStatus.Connected, connections);
            }
            finally
            {
                WlanFreeMemory(list);
            }
        }
        finally
        {
            WlanCloseHandle(client, IntPtr.Zero);
        }
    }

    public static WifiPasswordResult Password(WifiConnection connection)
    {
        uint code;
        IntPtr client;
        try
        {
            code = WlanOpenHandle(ClientVersion, IntPtr.Zero, out _, out client);
        }
        catch (DllNotFoundException ex)
        {
            return new(WifiPasswordStatus.Failed, Error: ex.Message);
        }

        if (code != 0)
            return new(WifiPasswordStatus.Failed, Error: Message(code));

        try
        {
            var interfaceId = connection.InterfaceId;
            var flags = GetPlaintextKey;
            code = WlanGetProfile(client, ref interfaceId, connection.Profile, IntPtr.Zero, out var xml, ref flags, out _);
            if (code != 0)
                return new(WifiPasswordStatus.Failed, Error: Message(code));

            try
            {
                return WifiProfileParser.Password(Marshal.PtrToStringUni(xml) ?? string.Empty);
            }
            finally
            {
                WlanFreeMemory(xml);
            }
        }
        finally
        {
            WlanCloseHandle(client, IntPtr.Zero);
        }
    }

    private static WifiConnection? Query(IntPtr client, WlanInterfaceInfo info)
    {
        var interfaceId = info.InterfaceGuid;
        if (WlanQueryInterface(client, ref interfaceId, CurrentConnectionOpcode, IntPtr.Zero, out _, out var data, IntPtr.Zero) != 0)
            return null;

        try
        {
            var attributes = Marshal.PtrToStructure<WlanConnectionAttributes>(data);
            var ssid = attributes.Association.Ssid;
            var length = (int)Math.Min(ssid.Length, (uint)ssid.Bytes.Length);

            return new(
                info.InterfaceGuid,
                AdapterName(info),
                Encoding.UTF8.GetString(ssid.Bytes, 0, length),
                attributes.ProfileName,
                (int)attributes.Association.SignalQuality,
                SecurityName(attributes.Security));
        }
        finally
        {
            WlanFreeMemory(data);
        }
    }

    private static string AdapterName(WlanInterfaceInfo info) =>
        NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(nic => Guid.TryParse(nic.Id, out var id) && id == info.InterfaceGuid)?.Name
        ?? info.Description;

    private static string SecurityName(WlanSecurityAttributes security) =>
        security.SecurityEnabled == 0
            ? "Open"
            : security.AuthAlgorithm switch
            {
                1 => "Open",
                2 => "WEP",
                3 => "WPA-Enterprise",
                4 => "WPA-Personal",
                6 => "WPA2-Enterprise",
                7 => "WPA2-Personal",
                8 => "WPA3-Enterprise 192-bit",
                9 => "WPA3-Personal",
                10 => "OWE",
                11 => "WPA3-Enterprise",
                _ => "Unknown"
            };

    private static string Message(uint code) => new Win32Exception((int)code).Message;
}
