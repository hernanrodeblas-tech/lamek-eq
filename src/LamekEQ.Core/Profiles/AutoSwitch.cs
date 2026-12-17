namespace LamekEQ.Core.Profiles;

/// <summary>Decides which app rule applies right now.</summary>
public static class AutoSwitchResolver
{
    /// <summary>
    /// The app in front wins (a game you are playing); otherwise the first rule whose app is playing audio
    /// (music in the background). Process names are compared without ".exe", case-insensitively.
    /// </summary>
    public static AppRule? Resolve(AutoSwitchSettings settings, string? foregroundProcess, IEnumerable<string> playingProcesses)
    {
        if (!settings.Enabled || settings.Rules.Count == 0) return null;
        var fg = Clean(foregroundProcess);
        if (fg.Length > 0 && settings.Rules.FirstOrDefault(r => Clean(r.Process) == fg) is { } front) return front;
        var playing = playingProcesses.Select(Clean).Where(p => p.Length > 0).ToHashSet();
        return settings.Rules.FirstOrDefault(r => playing.Contains(Clean(r.Process)));
    }

    public static string Clean(string? process)
    {
        var p = (process ?? "").Trim().ToLowerInvariant();
        return p.EndsWith(".exe") ? p[..^4] : p;
    }
}

/// <summary>A keyboard shortcut such as "Ctrl+Alt+E", normalised to a canonical order.</summary>
public sealed record HotkeyGesture(bool Ctrl, bool Alt, bool Shift, bool Win, string Key)
{
    public static bool TryParse(string? text, out HotkeyGesture? gesture)
    {
        gesture = null;
        if (string.IsNullOrWhiteSpace(text)) return false;
        bool ctrl = false, alt = false, shift = false, win = false;
        string? key = null;
        foreach (var raw in text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (raw.ToLowerInvariant())
            {
                case "ctrl" or "control": ctrl = true; break;
                case "alt": alt = true; break;
                case "shift": shift = true; break;
                case "win" or "windows": win = true; break;
                default:
                    if (key is not null) return false; // two non-modifier keys
                    key = raw.Length == 1 ? raw.ToUpperInvariant() : char.ToUpperInvariant(raw[0]) + raw[1..];
                    break;
            }
        }
        // A global shortcut needs at least one modifier, or it would steal a normal key from every app.
        if (key is null || !(ctrl || alt || shift || win)) return false;
        gesture = new HotkeyGesture(ctrl, alt, shift, win, key);
        return true;
    }

    public override string ToString() =>
        string.Join('+', new[] { Ctrl ? "Ctrl" : null, Alt ? "Alt" : null, Shift ? "Shift" : null, Win ? "Win" : null, Key }.Where(s => s is not null));
}
