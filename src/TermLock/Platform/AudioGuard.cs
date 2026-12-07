using System.Runtime.InteropServices;
using TermLock.Core;

namespace TermLock.Platform;

/// <summary>
/// Mutes every active playback and recording endpoint while the curtain is up.
///
/// It talks to Core Audio directly (IAudioEndpointVolume), so it works without
/// extra tools and covers speakers, headphones and microphones. The previous
/// mute state of each endpoint is remembered and restored on unlock or exit.
///
/// Endpoints that are plugged in *while* locked are not muted: Core Audio has
/// no single "mute everything" switch, and polling for device changes is out of
/// scope for v1.
/// </summary>
public static class AudioGuard
{
    private const int DeviceStateActive = 0x1;
    private const int ClsCtxAll = 23;

    private static readonly List<MutedEndpoint> Muted = new();
    private static bool _active;

    public static bool IsActive => _active;

    /// <summary>Mute the requested endpoint groups. Safe to call repeatedly.</summary>
    public static void Mute(bool render, bool capture)
    {
        if (_active || (!render && !capture))
        {
            return;
        }

        _active = true;

        if (render)
        {
            MuteFlow(EDataFlow.Render);
        }

        if (capture)
        {
            MuteFlow(EDataFlow.Capture);
        }

        Log.Write($"audio guard on (render={render}, capture={capture}, endpoints={Muted.Count})");
    }

    /// <summary>Put every touched endpoint back to the mute state it had before.</summary>
    public static void Restore()
    {
        if (!_active && Muted.Count == 0)
        {
            return;
        }

        foreach (var endpoint in Muted)
        {
            try
            {
                var context = Guid.Empty;
                endpoint.Volume.SetMute(endpoint.WasMuted, ref context);
            }
            catch (Exception ex)
            {
                Log.Write($"audio restore failed ({endpoint.Flow}): {ex.GetType().Name}");
            }
            finally
            {
                try
                {
                    Marshal.FinalReleaseComObject(endpoint.Volume);
                }
                catch
                {
                    // already gone with the device
                }
            }
        }

        var count = Muted.Count;
        Muted.Clear();
        _active = false;
        Log.Write($"audio guard off (restored={count})");
    }

    private static void MuteFlow(EDataFlow flow)
    {
        IMMDeviceEnumerator? enumerator = null;
        IMMDeviceCollection? collection = null;

        try
        {
            var type = Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"));
            enumerator = (IMMDeviceEnumerator)Activator.CreateInstance(type!)!;

            if (enumerator.EnumAudioEndpoints(flow, DeviceStateActive, out collection) != 0 ||
                collection is null)
            {
                Log.Write($"audio guard: cannot enumerate {flow}");
                return;
            }

            if (collection.GetCount(out var count) != 0)
            {
                return;
            }

            for (var index = 0; index < count; index++)
            {
                IMMDevice? device = null;

                try
                {
                    if (collection.Item(index, out device) != 0 || device is null)
                    {
                        continue;
                    }

                    var iid = typeof(IAudioEndpointVolume).GUID;
                    if (device.Activate(ref iid, ClsCtxAll, IntPtr.Zero, out var activated) != 0 ||
                        activated is not IAudioEndpointVolume volume)
                    {
                        continue;
                    }

                    if (volume.GetMute(out var wasMuted) != 0)
                    {
                        continue;
                    }

                    var context = Guid.Empty;
                    if (volume.SetMute(true, ref context) != 0)
                    {
                        continue;
                    }

                    Muted.Add(new MutedEndpoint(volume, wasMuted, flow == EDataFlow.Render ? "render" : "capture"));
                }
                catch (Exception ex)
                {
                    Log.Write($"audio mute failed ({flow}): {ex.GetType().Name}");
                }
                finally
                {
                    Release(device);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Write($"audio guard failed ({flow}): {ex.GetType().Name}");
        }
        finally
        {
            Release(collection);
            Release(enumerator);
        }
    }

    private static void Release(object? comObject)
    {
        if (comObject is null)
        {
            return;
        }

        try
        {
            Marshal.ReleaseComObject(comObject);
        }
        catch
        {
            // nothing to release
        }
    }

    private sealed record MutedEndpoint(
        IAudioEndpointVolume Volume,
        bool WasMuted,
        string Flow);

    private enum EDataFlow
    {
        Render = 0,
        Capture = 1,
        All = 2
    }

    [ComImport]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(EDataFlow dataFlow, int stateMask, out IMMDeviceCollection? devices);
        int GetDefaultAudioEndpoint(EDataFlow dataFlow, int role, out IMMDevice? device);
        int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice? device);
        int RegisterEndpointNotificationCallback(IntPtr client);
        int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport]
    [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceCollection
    {
        int GetCount(out int count);
        int Item(int index, out IMMDevice? device);
    }

    [ComImport]
    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        int Activate(ref Guid iid, int clsCtx, IntPtr activationParams,
            [MarshalAs(UnmanagedType.IUnknown)] out object? instance);
        int OpenPropertyStore(int access, out IntPtr properties);
        int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        int GetState(out int state);
    }

    [ComImport]
    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        int RegisterControlChangeNotify(IntPtr notify);
        int UnregisterControlChangeNotify(IntPtr notify);
        int GetChannelCount(out int channelCount);
        int SetMasterVolumeLevel(float levelDb, ref Guid eventContext);
        int SetMasterVolumeLevelScalar(float level, ref Guid eventContext);
        int GetMasterVolumeLevel(out float levelDb);
        int GetMasterVolumeLevelScalar(out float level);
        int SetChannelVolumeLevel(uint channel, float levelDb, ref Guid eventContext);
        int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid eventContext);
        int GetChannelVolumeLevel(uint channel, out float levelDb);
        int GetChannelVolumeLevelScalar(uint channel, out float level);
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid eventContext);
        int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        int GetVolumeStepInfo(out uint step, out uint stepCount);
        int VolumeStepUp(ref Guid eventContext);
        int VolumeStepDown(ref Guid eventContext);
        int QueryHardwareSupport(out int hardwareSupportMask);
        int GetVolumeRange(out float minDb, out float maxDb, out float incrementDb);
    }
}
