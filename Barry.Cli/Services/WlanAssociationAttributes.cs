using System.Runtime.InteropServices;

namespace Barry.Cli.Services;

[StructLayout(LayoutKind.Sequential)]
internal struct WlanAssociationAttributes
{
    public Dot11Ssid Ssid;
    public int BssType;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
    public byte[] Bssid;
    public int PhyType;
    public uint PhyIndex;
    public uint SignalQuality;
    public uint RxRate;
    public uint TxRate;
}
