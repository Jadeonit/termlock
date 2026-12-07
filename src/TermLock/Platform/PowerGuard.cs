using System.Runtime.InteropServices;
using TermLock.Core;

namespace TermLock.Platform;

/// <summary>
/// Scoped sleep guard. Instead of disabling sleep for the whole machine (the
/// old PlatformAoAcOverride registry hack), TermLock asks Windows to stay awake
/// only while the curtain is actually visible, and only when the user enabled
/// "keep awake while locked". Releasing the request restores normal sleep.
///
/// The execution state is per-thread, so every call must happen on the UI
/// thread. Lock/unlock/exit all run there.
/// </summary>
public static class PowerGuard
{
    private const uint EsContinuous = 0x80000000;
    private const uint EsSystemRequired = 0x00000001;
    private const uint EsDisplayRequired = 0x00000002;

    private static bool _active;

    public static bool IsActive => _active;

    /// <summary>Keep the machine and the display awake until <see cref="AllowSleep"/>.</summary>
    public static void KeepAwake()
    {
        if (_active)
        {
            return;
        }

        try
        {
            var previous = SetThreadExecutionState(
                EsContinuous | EsSystemRequired | EsDisplayRequired);

            if (previous == 0)
            {
                Log.Write("power guard failed: " + Marshal.GetLastWin32Error());
                return;
            }

            _active = true;
            Log.Write("power guard on");
        }
        catch (Exception ex)
        {
            Log.Write("power guard failed: " + ex.Message);
        }
    }

    /// <summary>Drop the request so the normal power plan (including sleep) applies.</summary>
    public static void AllowSleep()
    {
        if (!_active)
        {
            return;
        }

        try
        {
            SetThreadExecutionState(EsContinuous);
            _active = false;
            Log.Write("power guard off");
        }
        catch (Exception ex)
        {
            Log.Write("power guard release failed: " + ex.Message);
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint SetThreadExecutionState(uint esFlags);
}
