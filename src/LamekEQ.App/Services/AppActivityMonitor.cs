using System.Diagnostics;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;

namespace LamekEQ.App.Services;

/// <summary>Which program is in front and which ones are playing audio right now.</summary>
public static class AppActivityMonitor
{
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    private static readonly int OwnPid = Environment.ProcessId;

    /// <summary>Executable name (without ".exe") of the foreground window's process, or null.</summary>
    public static string? ForegroundProcess()
    {
        try
        {
            var hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return null;
            GetWindowThreadProcessId(hwnd, out var pid);
            if (pid == 0 || pid == OwnPid) return null;
            using var p = Process.GetProcessById((int)pid);
            return p.ProcessName;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    /// <summary>Programs with an active (playing) audio session on the default output device.</summary>
    public static IReadOnlyList<string> PlayingProcesses() => SessionProcesses(activeOnly: true);

    /// <summary>Programs with a window or an audio session: candidates for a new rule.</summary>
    public static IReadOnlyList<string> CandidateApps()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in Process.GetProcesses())
        {
            using (p)
            {
                try
                {
                    if (p.Id != OwnPid && p.MainWindowHandle != IntPtr.Zero && !string.IsNullOrEmpty(p.MainWindowTitle))
                        names.Add(p.ProcessName);
                }
                catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { }
            }
        }
        foreach (var n in SessionProcesses(activeOnly: false)) names.Add(n);
        names.Remove("explorer");
        names.Remove("ApplicationFrameHost");
        return names.Order(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static IReadOnlyList<string> SessionProcesses(bool activeOnly)
    {
        var result = new List<string>();
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            if (!enumerator.HasDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)) return result;
            using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var sessions = device.AudioSessionManager.Sessions;
            for (int i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                if (s.IsSystemSoundsSession) continue;
                if (activeOnly && s.State != NAudio.CoreAudioApi.Interfaces.AudioSessionState.AudioSessionStateActive) continue;
                try
                {
                    using var p = Process.GetProcessById((int)s.GetProcessID);
                    if (p.Id != OwnPid) result.Add(p.ProcessName);
                }
                catch (ArgumentException) { } // process already gone
            }
        }
        catch (COMException) { }
        return result;
    }
}
