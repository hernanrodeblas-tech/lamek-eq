using System.Diagnostics;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace LamekEQ.App.Services;

/// <summary>
/// One program playing (or ready to play) on the default output: Windows' own per-app volume and mute, the same
/// ones as the system volume mixer. A program can own several sessions (a browser does): they move together.
/// </summary>
public sealed class AppAudio
{
    internal AppAudio(int processId, string name, ImageSource? icon, bool isSystem, List<AudioSessionControl> sessions)
    {
        ProcessId = processId;
        Name = name;
        Icon = icon;
        IsSystem = isSystem;
        Sessions = sessions;
    }

    /// <summary>Stable key while the program runs (system sounds: 0).</summary>
    public int ProcessId { get; }
    public string Name { get; }
    public ImageSource? Icon { get; }
    public bool IsSystem { get; }
    internal List<AudioSessionControl> Sessions { get; }

    /// <summary>Demo mode (screenshots): made-up programs keep their values here, no session is touched.</summary>
    private float _demoVolume = 1;
    private bool _demoMuted;

    internal static AppAudio Demo(int pid, string name, float volume, bool muted = false) =>
        new(pid, name, null, false, []) { _demoVolume = volume, _demoMuted = muted };

    /// <summary>0..1, of the first session.</summary>
    public float Volume => Sessions.Count == 0 ? _demoVolume : Try(() => Sessions[0].SimpleAudioVolume.Volume, 1f);
    public bool Muted => Sessions.Count == 0 ? _demoMuted : Try(() => Sessions.All(s => s.SimpleAudioVolume.Mute), false);

    public void SetVolume(float value)
    {
        _demoVolume = Math.Clamp(value, 0, 1);
        foreach (var s in Sessions) Try(() => { s.SimpleAudioVolume.Volume = Math.Clamp(value, 0, 1); return 0; }, 0);
    }

    public void SetMuted(bool muted)
    {
        _demoMuted = muted;
        foreach (var s in Sessions) Try(() => { s.SimpleAudioVolume.Mute = muted; return 0; }, 0);
    }

    /// <summary>A session can vanish at any moment (the program closed): treat that as "nothing to do".</summary>
    private static T Try<T>(Func<T> f, T fallback)
    {
        try { return f(); }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidCastException or ArgumentException) { return fallback; }
    }
}

/// <summary>Lists the programs on the default output (Windows audio sessions), with names and icons cached per process.</summary>
public static class AppAudioSessions
{
    private static readonly Dictionary<int, (string Name, ImageSource? Icon)> Known = [];
    private static IReadOnlyList<AppAudio>? DemoApps;

    /// <summary>Programs with a live session on the default output, system sounds last.</summary>
    public static IReadOnlyList<AppAudio> List(string? systemSoundsName)
    {
        if (DeviceService.Demo) return DemoApps ??= [AppAudio.Demo(101, "Discord", 0.55f), AppAudio.Demo(102, "Spotify", 0.8f),
                                                     AppAudio.Demo(103, "Steam", 1f), AppAudio.Demo(0, systemSoundsName ?? "", 0.4f, muted: true)];
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            if (!enumerator.HasDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)) return [];
            var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var manager = device.AudioSessionManager;
            manager.RefreshSessions();
            var sessions = manager.Sessions;
            var byProcess = new Dictionary<int, List<AudioSessionControl>>();
            var system = new List<AudioSessionControl>();
            for (int i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                if (s.State == AudioSessionState.AudioSessionStateExpired) continue;
                if (s.IsSystemSoundsSession) { system.Add(s); continue; }
                int pid = (int)s.GetProcessID;
                if (pid == 0) continue;
                if (!byProcess.TryGetValue(pid, out var list)) byProcess[pid] = list = [];
                list.Add(s);
            }
            var result = new List<AppAudio>();
            foreach (var (pid, list) in byProcess)
            {
                var (name, icon) = Describe(pid, list[0].DisplayName);
                if (name is null) continue; // the process is gone
                result.Add(new AppAudio(pid, name, icon, false, list));
            }
            result.Sort((a, b) => StringComparer.CurrentCultureIgnoreCase.Compare(a.Name, b.Name));
            if (system.Count > 0 && systemSoundsName is not null) result.Add(new AppAudio(0, systemSoundsName, null, true, system));
            return result;
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidCastException)
        {
            return [];
        }
    }

    /// <summary>
    /// Names of the programs sounding right now (an active session) on one output: what the Space card shows as "with
    /// effect". Demo: two made-up ones.
    /// </summary>
    public static IReadOnlyList<string> PlayingOn(string deviceId)
    {
        if (DeviceService.Demo) return ["Brave", "Spotify"];
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var device = enumerator.GetDevice(deviceId);
            var manager = device.AudioSessionManager;
            manager.RefreshSessions();
            var sessions = manager.Sessions;
            var names = new List<string>();
            for (int i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                if (s.State != AudioSessionState.AudioSessionStateActive || s.IsSystemSoundsSession) continue;
                int pid = (int)s.GetProcessID;
                if (pid == 0) continue;
                if (Describe(pid, s.DisplayName).Name is { } name && !names.Contains(name)) names.Add(name);
            }
            return names;
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidCastException or ArgumentException) { return []; }
    }

    /// <summary>The program's own description ("Google Chrome", "Spotify"…) and icon; its file name when those are not readable.</summary>
    private static (string? Name, ImageSource? Icon) Describe(int pid, string? sessionName)
    {
        if (Known.TryGetValue(pid, out var known)) return known;
        string? name = null, path = null;
        try
        {
            using var p = Process.GetProcessById(pid);
            name = p.ProcessName;
            try
            {
                path = p.MainModule?.FileName;
                if (path is not null && FileVersionInfo.GetVersionInfo(path).FileDescription is { Length: > 0 } d) name = d;
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { } // elevated or protected
        }
        catch (ArgumentException) { return (null, null); }
        catch (InvalidOperationException) { return (null, null); }
        if (sessionName is { Length: > 0 } sn && !sn.StartsWith('@')) name = sn; // "@%SystemRoot%\..." are resource ids
        var entry = (name, IconOf(path));
        Known[pid] = entry;
        return entry;
    }

    private static ImageSource? IconOf(string? path)
    {
        if (path is null) return null;
        try
        {
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            if (icon is null) return null;
            var source = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, System.Windows.Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or System.Runtime.InteropServices.COMException) { return null; }
    }
}
