using System.ComponentModel;
using System.Runtime.InteropServices;
using Barry.Cli.Models;

namespace Barry.Cli.Services;

internal static class PowrProf
{
    [DllImport("powrprof.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool SetSuspendState(
        [MarshalAs(UnmanagedType.U1)] bool hibernate,
        [MarshalAs(UnmanagedType.U1)] bool forceCritical,
        [MarshalAs(UnmanagedType.U1)] bool disableWakeEvent);

    public static SuspendResult Sleep()
    {
        if (SetSuspendState(hibernate: false, forceCritical: false, disableWakeEvent: false))
            return new(true);

        return new(false, new Win32Exception(Marshal.GetLastPInvokeError()).Message);
    }
}
