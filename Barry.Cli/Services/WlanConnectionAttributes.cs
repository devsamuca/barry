using System.Runtime.InteropServices;

namespace Barry.Cli.Services;

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct WlanConnectionAttributes
{
    public int State;
    public int ConnectionMode;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
    public string ProfileName;
    public WlanAssociationAttributes Association;
    public WlanSecurityAttributes Security;
}
