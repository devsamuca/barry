using System.Runtime.InteropServices;

namespace Barry.Cli.Services;

[StructLayout(LayoutKind.Sequential)]
internal struct Dot11Ssid
{
    public uint Length;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
    public byte[] Bytes;
}
