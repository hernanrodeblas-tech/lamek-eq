using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace LamekEQ.App.Services;

public sealed record AudioDevice(string Id, string EndpointGuid, string Name, bool IsDefault);

/// <summary>Lists active output devices and reports changes (plugged, unplugged, default changed).</summary>
public sealed class DeviceService : IMMNotificationClient, IDisposable
{
    private MMDeviceEnumerator _enumerator = new();
    private readonly object _enumLock = new();

    public event Action? Changed;

    public DeviceService() => _enumerator.RegisterEndpointNotificationCallback(this);

    /// <summary>True when the last <see cref="GetOutputs"/> could not ask Windows (the list may be incomplete).</summary>
    public bool LastListFailed { get; private set; }

    /// <summary>
    /// A new connection to Windows' device list. Equalizer APO's Device Selector restarts the audio service when it
    /// installs on an output: the old connection then fails on every call and its change notifications never come
    /// again, so the list stayed empty until Lamek EQ was restarted.
    /// </summary>
    public void Reconnect()
    {
        if (Demo) return;
        lock (_enumLock)
        {
            var old = _enumerator;
            try { old.UnregisterEndpointNotificationCallback(this); } catch (Exception) { }
            try { old.Dispose(); } catch (Exception) { }
            _enumerator = new MMDeviceEnumerator();
            try { _enumerator.RegisterEndpointNotificationCallback(this); } catch (Exception ex) when (IsTransient(ex)) { }
        }
    }

    /// <summary>"{0.0.0.00000000}.{guid}" → "{guid}" (what Equalizer APO's Device: command matches).</summary>
    public static string GuidFromId(string id) => id[(id.LastIndexOf('.') + 1)..].ToLowerInvariant();

    /// <summary>
    /// LAMEKEQ_DEMO=1: a fixed, made-up list of outputs (all with Equalizer APO) instead of this PC's, for clean
    /// screenshots and videos. The real devices and the Windows default are never touched in this mode.
    /// </summary>
    public static bool Demo { get; } = Environment.GetEnvironmentVariable("LAMEKEQ_DEMO") == "1";

    /// <summary>Demo device names follow the demo language: Spanish Windows names for "es", English ones otherwise.</summary>
    private static readonly bool DemoInEnglish = Environment.GetEnvironmentVariable("LAMEKEQ_CAPTURE_LANG") is { Length: > 0 } l && l != "es";

    private static readonly (string Guid, string Name)[] DemoOutputs =
    [
        ("{4f1c2a9e-0d3b-4c51-9a7e-2b6d8e1f0a01}", DemoInEnglish ? "Headphones (USB Audio DAC)" : "Auriculares (USB Audio DAC)"),
        ("{4f1c2a9e-0d3b-4c51-9a7e-2b6d8e1f0a02}", DemoInEnglish ? "Speakers (Realtek(R) Audio)" : "Altavoces (Realtek(R) Audio)"),
        ("{4f1c2a9e-0d3b-4c51-9a7e-2b6d8e1f0a03}", DemoInEnglish ? "Headphones (WH-1000XM4 Stereo)" : "Auriculares (WH-1000XM4 Stereo)"),
        ("{4f1c2a9e-0d3b-4c51-9a7e-2b6d8e1f0a04}", "Monitor (NVIDIA High Definition Audio)"),
    ];
    private string _demoDefault = "{0.0.0.00000000}." + DemoOutputs[0].Guid;

    /// <summary>Demo mode: makes a made-up output the default.</summary>
    public bool SetDemoDefault(string id)
    {
        _demoDefault = id;
        Changed?.Invoke();
        return true;
    }

    public IReadOnlyList<AudioDevice> GetOutputs()
    {
        if (Demo)
            return DemoOutputs.Select(d => "{0.0.0.00000000}." + d.Guid)
                .Select((id, i) => new AudioDevice(id, GuidFromId(id), DemoOutputs[i].Name, id == _demoDefault))
                .OrderByDescending(d => d.IsDefault).ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

        var list = TryListOutputs(out bool failed);
        if (failed || list.Count == 0) { Reconnect(); list = TryListOutputs(out failed); }
        LastListFailed = failed;
        return list;
    }

    private List<AudioDevice> TryListOutputs(out bool failed)
    {
        failed = false;
        string? defaultId = null;
        try
        {
            if (_enumerator.HasDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia))
                defaultId = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia).ID;
        }
        catch (Exception ex) when (IsTransient(ex)) { failed = true; }

        var list = new List<AudioDevice>();
        try
        {
            foreach (var d in _enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            {
                using (d)
                    try { list.Add(new AudioDevice(d.ID, GuidFromId(d.ID), d.FriendlyName, d.ID == defaultId)); }
                    catch (Exception ex) when (IsTransient(ex)) { /* went away while listing */ }
            }
        }
        catch (Exception ex) when (IsTransient(ex)) { failed = true; }
        return list.OrderByDescending(d => d.IsDefault).ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <summary>
    /// Id of the default output, or null. Cheap (about 2 ms): unlike <see cref="GetOutputs"/>, which reads every
    /// endpoint's name (about 250 ms on a PC with many outputs), so it is fit for periodic calls on the UI thread.
    /// </summary>
    public string? DefaultOutputId()
    {
        if (Demo) return _demoDefault;
        try
        {
            return _enumerator.HasDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)
                ? _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia).ID
                : null;
        }
        catch (Exception ex) when (IsTransient(ex)) { return null; }
    }

    /// <summary>
    /// Errors Windows gives while an output is changing (format change, unplugging): NAudio even throws a
    /// NullReferenceException from HasDefaultAudioEndpoint when the default vanishes for an instant (seen when
    /// VB-CABLE was switched to 7.1). The next device notification lists them again.
    /// </summary>
    private static bool IsTransient(Exception ex) => ex is System.Runtime.InteropServices.COMException or NullReferenceException or ArgumentException or InvalidCastException;

    /// <summary>Active microphones and other recording devices, the Windows default (communications) first.</summary>
    public IReadOnlyList<AudioDevice> GetInputs()
    {
        if (Demo)
        {
            const string id = "{0.0.1.00000000}.{8a2e6c1d-5b7f-4e39-a0c4-1d2e3f4a5b01}";
            return [new AudioDevice(id, GuidFromId(id), DemoInEnglish ? "Microphone (USB Audio)" : "Micrófono (USB Audio)", true)];
        }
        string? defaultId = null;
        try
        {
            if (_enumerator.HasDefaultAudioEndpoint(DataFlow.Capture, Role.Communications))
                defaultId = _enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications).ID;
        }
        catch (Exception ex) when (IsTransient(ex)) { }

        var list = new List<AudioDevice>();
        try
        {
            foreach (var d in _enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
            {
                using (d)
                    try { list.Add(new AudioDevice(d.ID, GuidFromId(d.ID), d.FriendlyName, d.ID == defaultId)); }
                    catch (Exception ex) when (IsTransient(ex)) { /* went away while listing */ }
            }
        }
        catch (Exception ex) when (IsTransient(ex)) { }
        return list.OrderByDescending(d => d.IsDefault).ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <summary>Current Windows volume of an output in dB (what Equalizer APO's loudness correction follows), or null.</summary>
    public int? VolumeDb(string id)
    {
        if (Demo) return -14;
        return RealVolumeDb(id);
    }

    /// <summary>
    /// Channels and sample rate Windows mixes an output at ("Format" in the sound settings), or null. Equalizer APO gets
    /// exactly this, and Space (crossfeed, 3D) only acts on 2 channels. Demo: stereo at 48 kHz.
    /// </summary>
    public (int Channels, int SampleRate)? MixFormat(string id)
    {
        if (Demo) return (2, 48000);
        try
        {
            using var d = _enumerator.GetDevice(id);
            var f = d.AudioClient.MixFormat;
            return (f.Channels, f.SampleRate);
        }
        catch (Exception ex) when (IsTransient(ex) || ex is InvalidOperationException) { return null; }
    }

    /// <summary>Whether an output is muted in Windows (demo: never).</summary>
    public bool IsMuted(string id)
    {
        if (Demo) return false;
        try
        {
            using var d = _enumerator.GetDevice(id);
            return d.AudioEndpointVolume.Mute;
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or ArgumentException) { return false; }
    }

    private int? RealVolumeDb(string id)
    {
        try
        {
            using var d = _enumerator.GetDevice(id);
            return (int)Math.Round(d.AudioEndpointVolume.MasterVolumeLevel);
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or ArgumentException) { return null; }
    }

    void IMMNotificationClient.OnDeviceStateChanged(string deviceId, DeviceState newState) => Changed?.Invoke();
    void IMMNotificationClient.OnDeviceAdded(string pwstrDeviceId) => Changed?.Invoke();
    void IMMNotificationClient.OnDeviceRemoved(string deviceId) => Changed?.Invoke();
    void IMMNotificationClient.OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId)
    {
        if (flow == DataFlow.Render && role == Role.Multimedia) Changed?.Invoke();
    }
    void IMMNotificationClient.OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) { }

    public void Dispose()
    {
        try { _enumerator.UnregisterEndpointNotificationCallback(this); } catch (Exception) { }
        _enumerator.Dispose();
    }
}
