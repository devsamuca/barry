using System.Runtime.InteropServices;

namespace Barry.Cli.Services;

[StructLayout(LayoutKind.Sequential)]
internal struct WlanSecurityAttributes
{
    public int SecurityEnabled;
    public int OneXEnabled;
    public int AuthAlgorithm;
    public int CipherAlgorithm;
}
