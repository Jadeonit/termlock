using System.Runtime.InteropServices;
using TermLock.Core;

namespace TermLock.Platform;

/// <summary>
/// Power transitions used by the fail action.
///
/// <c>rundll32 powrprof.dll,SetSuspendState</c> looks harmless but silently
/// does nothing: <see cref="SetSuspendState"/> requires the caller's
/// <c>SeShutdownPrivilege</c> to be enabled, and rundll32 does not enable it.
/// This helper enables the privilege in the current process and calls the API
/// directly, so a fail action can actually put the machine to sleep.
/// </summary>
public static class PowerActions
{
    private const uint TokenAdjustPrivileges = 0x0020;
    private const uint TokenQuery = 0x0008;
    private const uint SePrivilegeEnabled = 0x00000002;
    private const string SeShutdownName = "SeShutdownPrivilege";

    /// <summary>
    /// Suspend the machine (S3 or Modern Standby, whichever the platform
    /// supports). Returns false and logs the reason when Windows refuses.
    /// </summary>
    public static bool Sleep()
    {
        try
        {
            if (!EnablePrivilege(SeShutdownName, out var error))
            {
                Log.Write($"sleep failed: cannot enable {SeShutdownName} ({error})");
                return false;
            }

            // bHibernate=false -> suspend, bForce has no effect,
            // bWakeupEventsDisabled=false -> keep wake events.
            if (!SetSuspendState(false, false, false))
            {
                error = Marshal.GetLastWin32Error();
                Log.Write($"sleep failed: SetSuspendState error {error}");
                return false;
            }

            Log.Write("sleep requested");
            return true;
        }
        catch (Exception ex)
        {
            Log.Write("sleep failed: " + ex.Message);
            return false;
        }
    }

    /// <summary>
    /// Enable a privilege in the current process token. Interactive users have
    /// SeShutdownPrivilege, but it starts disabled.
    /// </summary>
    private static bool EnablePrivilege(string name, out int error)
    {
        error = 0;

        if (!OpenProcessToken(
                GetCurrentProcess(),
                TokenAdjustPrivileges | TokenQuery,
                out var token))
        {
            error = Marshal.GetLastWin32Error();
            return false;
        }

        try
        {
            if (!LookupPrivilegeValue(null, name, out var luid))
            {
                error = Marshal.GetLastWin32Error();
                return false;
            }

            var state = new TokenPrivileges
            {
                PrivilegeCount = 1,
                Luid = luid,
                Attributes = SePrivilegeEnabled
            };

            // AdjustTokenPrivileges returns TRUE even when it could not assign
            // every privilege; the real answer is in GetLastError.
            Marshal.SetLastPInvokeError(0);

            if (!AdjustTokenPrivileges(
                    token,
                    false,
                    ref state,
                    0,
                    IntPtr.Zero,
                    IntPtr.Zero))
            {
                error = Marshal.GetLastWin32Error();
                return false;
            }

            error = Marshal.GetLastWin32Error();
            return error == 0;
        }
        finally
        {
            CloseHandle(token);
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct Luid
    {
        public uint LowPart;
        public int HighPart;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct TokenPrivileges
    {
        public uint PrivilegeCount;
        public Luid Luid;
        public uint Attributes;
    }

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool OpenProcessToken(
        IntPtr processHandle,
        uint desiredAccess,
        out IntPtr tokenHandle);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool LookupPrivilegeValue(
        string? systemName,
        string name,
        out Luid luid);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool AdjustTokenPrivileges(
        IntPtr tokenHandle,
        bool disableAllPrivileges,
        ref TokenPrivileges newState,
        uint bufferLength,
        IntPtr previousState,
        IntPtr returnLength);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);

    [DllImport("powrprof.dll", SetLastError = true)]
    private static extern bool SetSuspendState(
        bool hibernate,
        bool forceCritical,
        bool disableWakeEvent);
}
