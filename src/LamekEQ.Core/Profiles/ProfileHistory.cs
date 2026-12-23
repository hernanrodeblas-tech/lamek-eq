using LamekEQ.Core.Dsp;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LamekEQ.Core.Profiles;

/// <summary>Parts of a profile, to say what a change was about.</summary>
[Flags]
public enum ProfileArea
{
    None = 0, Name = 1, Switch = 2, Mode = 4, Correction = 8, Fit = 16, Bands = 32, Bass = 64, Space = 128, Loudness = 256,
    Level = 512, Dialogue = 1024, Exciter = 2048, Haptic = 4096, Balance = 8192, Created = 16384, Deleted = 32768,
}

public static class ProfileDiff
{
    private static readonly JsonSerializerOptions Compact = new(SettingsStore.JsonOptions) { WriteIndented = false };

    // Records holding lists compare those by reference: their JSON is what says whether they are the same.
    private static bool Same<T>(T a, T b) => ReferenceEquals(a, b) || JsonSerializer.Serialize(a, Compact) == JsonSerializer.Serialize(b, Compact);

    public static ProfileArea Between(Profile a, Profile b)
    {
        var d = ProfileArea.None;
        if (a.Name != b.Name) d |= ProfileArea.Name;
        if (a.Enabled != b.Enabled) d |= ProfileArea.Switch;
        if (a.Mode != b.Mode || a.Taste != b.Taste) d |= ProfileArea.Mode;
        if (!Same(a.AutoEq, b.AutoEq)) d |= ProfileArea.Correction;
        if (!Same(a.HearingFit, b.HearingFit)) d |= ProfileArea.Fit;
        if (!a.CustomFilters.SequenceEqual(b.CustomFilters)) d |= ProfileArea.Bands;
        if (a.Bass != b.Bass || a.VirtualBass != b.VirtualBass) d |= ProfileArea.Bass;
        if (a.Surround != b.Surround || a.Crossfeed != b.Crossfeed) d |= ProfileArea.Space;
        if (a.Loudness != b.Loudness) d |= ProfileArea.Loudness;
        if (a.Boost != b.Boost || a.Night != b.Night || a.ExtraPreampDb != b.ExtraPreampDb) d |= ProfileArea.Level;
        if (a.Dialogue != b.Dialogue) d |= ProfileArea.Dialogue;
        if (a.Exciter != b.Exciter) d |= ProfileArea.Exciter;
        if (a.Haptic != b.Haptic) d |= ProfileArea.Haptic;
        if (a.BalanceDb != b.BalanceDb) d |= ProfileArea.Balance;
        return d;
    }

    /// <summary>What changed between two states of an output, over all its profiles.</summary>
    public static ProfileArea Between(DeviceProfile a, DeviceProfile b)
    {
        var d = ProfileArea.None;
        foreach (var p in b.Profiles)
            d |= a.Profiles.FirstOrDefault(x => x.Id == p.Id) is { } old ? Between(old, p) : ProfileArea.Created;
        if (a.Profiles.Any(p => b.Profiles.All(x => x.Id != p.Id))) d |= ProfileArea.Deleted;
        return d;
    }
}

/// <summary>
/// Undo and redo for one output's profiles. Dragging a slider is one step, not a hundred. A step touches only the
/// profiles it changed, so what happened to others meanwhile stays.
/// </summary>
public sealed class UndoHistory
{
    private const int MaxSteps = 100;
    /// <summary>Changes to the same thing closer than this belong together.</summary>
    public static readonly TimeSpan Together = TimeSpan.FromSeconds(1.2);

    private sealed record Step(DeviceProfile Before, DeviceProfile After, ProfileArea Areas);

    private readonly List<Step> _undo = [], _redo = [];
    private DateTime _last;

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public ProfileArea NextUndo => CanUndo ? _undo[^1].Areas : ProfileArea.None;
    public ProfileArea NextRedo => CanRedo ? _redo[^1].Areas : ProfileArea.None;

    /// <summary>Notes a change made by the user. False when nothing actually changed.</summary>
    public bool Record(DeviceProfile before, DeviceProfile after, DateTime now)
    {
        var areas = ProfileDiff.Between(before, after);
        if (areas == ProfileArea.None) return false;
        const ProfileArea whole = ProfileArea.Created | ProfileArea.Deleted;
        if (CanUndo && !CanRedo && now - _last < Together && _undo[^1].Areas == areas && (areas & whole) == 0)
            _undo[^1] = _undo[^1] with { After = after };
        else
            _undo.Add(new Step(before, after, areas));
        if (_undo.Count > MaxSteps) _undo.RemoveAt(0);
        _redo.Clear();
        _last = now;
        return true;
    }

    public DeviceProfile? Undo(DeviceProfile current) => Move(_undo, _redo, current, s => (s.After, s.Before));
    public DeviceProfile? Redo(DeviceProfile current) => Move(_redo, _undo, current, s => (s.Before, s.After));

    private DeviceProfile? Move(List<Step> from, List<Step> to, DeviceProfile current, Func<Step, (DeviceProfile From, DeviceProfile To)> way)
    {
        if (from.Count == 0) return null;
        var step = from[^1];
        from.RemoveAt(from.Count - 1);
        to.Add(step);
        _last = default; // the next change starts a step of its own
        var (a, b) = way(step);
        var list = current.Profiles.ToList();
        string? touched = null;
        for (int i = 0; i < b.Profiles.Count; i++)
        {
            var p = b.Profiles[i];
            if (a.Profiles.FirstOrDefault(x => x.Id == p.Id) is { } other && ProfileDiff.Between(other, p) == ProfileArea.None) continue;
            touched = p.Id;
            int at = list.FindIndex(x => x.Id == p.Id);
            if (at >= 0) list[at] = p; else list.Insert(Math.Min(i, list.Count), p);
        }
        foreach (var gone in a.Profiles.Where(p => b.Profiles.All(x => x.Id != p.Id))) list.RemoveAll(p => p.Id == gone.Id);
        if (list.Count == 0) return null;
        var active = touched ?? b.ActiveProfileId;
        return current with { Profiles = list, ActiveProfileId = list.Any(p => p.Id == active) ? active : list[0].Id };
    }
}

/// <summary>How a profile was at some moment.</summary>
public sealed record ProfileVersion(string EndpointGuid, DateTime Taken, Profile Profile);

/// <summary>
/// Earlier versions of the profiles, kept on disk (history.json next to the settings, never shared): one before each
/// stretch of changes, and one of every deleted profile. Recent ones all; older than a day, the last of each day.
/// The hearing fit is left out: it says how someone hears, and removing it must really remove it.
/// </summary>
public sealed class ProfileVersions
{
    public const int MaxPerProfile = 30;
    private const int MaxTotal = 200;
    /// <summary>Changes closer than this are the same stretch: one version before the first of them.</summary>
    public static readonly TimeSpan Stretch = TimeSpan.FromMinutes(10);

    private static readonly JsonSerializerOptions Json = new(SettingsStore.JsonOptions) { WriteIndented = false, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    private readonly string _path;
    private readonly Dictionary<string, DateTime> _changed = [];
    private List<ProfileVersion> _items;

    public ProfileVersions(string path)
    {
        _path = path;
        try { _items = File.Exists(path) ? JsonSerializer.Deserialize<List<ProfileVersion>>(File.ReadAllText(path), Json) ?? [] : []; }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { _items = []; }
        _items.RemoveAll(v => v?.Profile is null || v.EndpointGuid is null);
    }

    /// <summary>Newest first: the versions of every profile this output has or had.</summary>
    public IReadOnlyList<ProfileVersion> Of(string endpointGuid) =>
        _items.Where(v => v.EndpointGuid.Equals(endpointGuid, StringComparison.OrdinalIgnoreCase)).OrderByDescending(v => v.Taken).ToList();

    /// <summary>Called on every change with the states before and after it (<paramref name="always"/>: keep one even in the middle of a stretch). Returns true when a version was kept.</summary>
    public bool Note(DeviceProfile before, DeviceProfile after, DateTime now, bool always = false)
    {
        bool kept = false;
        foreach (var full in before.Profiles)
        {
            var p = full with { HearingFit = null };
            var next = after.Profiles.FirstOrDefault(x => x.Id == p.Id);
            if (next is not null) next = next with { HearingFit = null };
            if (next is not null && ProfileDiff.Between(p, next) == ProfileArea.None) continue;
            bool newStretch = !_changed.TryGetValue(p.Id, out var last) || now - last >= Stretch;
            _changed[p.Id] = now;
            if (next is not null && !newStretch && !always) continue;
            var latest = _items.Where(v => v.Profile.Id == p.Id).MaxBy(v => v.Taken);
            if (latest is not null && ProfileDiff.Between(latest.Profile, p) == ProfileArea.None) continue;
            _items.Add(new ProfileVersion(before.EndpointGuid, now, p));
            kept = true;
        }
        if (kept) { Thin(now); Save(); }
        return kept;
    }

    private void Thin(DateTime now)
    {
        _items = _items.GroupBy(v => v.Profile.Id).SelectMany(g =>
        {
            var all = g.OrderByDescending(v => v.Taken).ToList();
            var recent = all.Where(v => now - v.Taken < TimeSpan.FromDays(1));
            var older = all.Where(v => now - v.Taken >= TimeSpan.FromDays(1)).GroupBy(v => v.Taken.Date).Select(d => d.First());
            return recent.Concat(older).Take(MaxPerProfile);
        }).OrderByDescending(v => v.Taken).Take(MaxTotal).ToList();
    }

    public void Clear(string endpointGuid)
    {
        _items.RemoveAll(v => v.EndpointGuid.Equals(endpointGuid, StringComparison.OrdinalIgnoreCase));
        _changed.Clear();
        Save();
    }

    private void Save()
    {
        try { AtomicFile.WriteAllText(_path, JsonSerializer.Serialize(_items, Json)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* the settings matter more than their history */ }
    }
}
