using System.IO;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>
/// Undo, redo and earlier versions of the profiles. Everything the user changes goes through <see cref="Store"/>, which
/// notes it here; what the app changes on its own (automatic mode) does not count as a step.
/// </summary>
public sealed partial class MainViewModel
{
    private readonly Dictionary<string, UndoHistory> _undoByDevice = new(StringComparer.OrdinalIgnoreCase);
    private readonly ProfileVersions _versions = new(Path.Combine(SettingsStore.DefaultDirectory, "history.json"));
    /// <summary>The change being stored is not the user's (or is an undo itself).</summary>
    private bool _unnoted;

    private UndoHistory UndoOf(string guid) => _undoByDevice.TryGetValue(guid, out var h) ? h : _undoByDevice[guid] = new UndoHistory();
    private UndoHistory? CurrentUndo => SelectedDevice is { } d ? UndoOf(d.Device.EndpointGuid) : null;

    private void NoteChange(DeviceProfile? before, DeviceProfile after)
    {
        if (_unnoted || before is null) return;
        var now = DateTime.Now;
        if (!UndoOf(after.EndpointGuid).Record(before, after, now)) return;
        _versions.Note(before, after, now);
        NotifyUndo();
    }

    private void Unnoted(Action change)
    {
        bool was = _unnoted;
        _unnoted = true;
        try { change(); } finally { _unnoted = was; }
    }

    private void NotifyUndo()
    {
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(UndoTip));
        OnPropertyChanged(nameof(RedoTip));
    }

    public string UndoTip => Tip("Undo", CurrentUndo?.NextUndo ?? ProfileArea.None, "Ctrl+Z");
    public string RedoTip => Tip("Redo", CurrentUndo?.NextRedo ?? ProfileArea.None, "Ctrl+Y");
    private static string Tip(string key, ProfileArea areas, string shortcut) =>
        areas == ProfileArea.None ? $"{Loc.T(key)} ({shortcut})" : $"{Loc.T(key)}: {AreaNames(areas)} ({shortcut})";

    private bool CanUndo() => CurrentUndo?.CanUndo == true;
    private bool CanRedo() => CurrentUndo?.CanRedo == true;

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo() => Travel((h, d) => h.Undo(d));

    [RelayCommand(CanExecute = nameof(CanRedo))]
    private void Redo() => Travel((h, d) => h.Redo(d));

    private void Travel(Func<UndoHistory, DeviceProfile, DeviceProfile?> move)
    {
        if (SelectedDevice?.Device is not { } device || CurrentUndo is not { } history) return;
        if (move(history, DeviceOrNew(device)) is { } back)
        {
            Unnoted(() => Store(back with { DisplayName = device.Name }));
            LoadProfiles();
            _ = ApplyAsync();
        }
        NotifyUndo();
    }

    /// <summary>"Bass, Space": the parts of a profile that changed, by the names of their cards.</summary>
    public static string AreaNames(ProfileArea areas) => string.Join(", ", Enum.GetValues<ProfileArea>()
        .Where(a => a != ProfileArea.None && areas.HasFlag(a)).Select(a => Loc.T(a switch
        {
            ProfileArea.Name => "ProfileName",
            ProfileArea.Switch => "ProfileOn",
            ProfileArea.Mode => "ModeTitle",
            ProfileArea.Correction => "AutoEqTitle",
            ProfileArea.Fit => "EarFitTitle",
            ProfileArea.Bands => "EqTitle",
            ProfileArea.Space => "SpaceTitle",
            ProfileArea.Created => "AreaCreated",
            ProfileArea.Deleted => "AreaDeleted",
            _ => a + "Title", // Bass, Loudness, Level, Dialogue, Exciter, Haptic, Balance
        })));

    // ───────────── Earlier versions ─────────────

    [RelayCommand]
    private void OpenHistory()
    {
        if (SelectedDevice?.Device is not { } d || Editor is null) return;
        LabRequested?.Invoke(new HistoryViewModel(d, () => _versions.Of(d.EndpointGuid), () => DeviceOrNew(d), SummaryOf,
            BridgeOnHere ? null : SetTestOverride, v => RestoreVersion(d, v), () => _versions.Clear(d.EndpointGuid)));
    }

    private void RestoreVersion(AudioDevice d, Profile version)
    {
        var now = DeviceOrNew(d);
        var then = now.WithProfile(version) with { ActiveProfileId = version.Id, DisplayName = d.Name };
        _versions.Note(now, then, DateTime.Now, always: true); // what is there now can be brought back too
        Store(then);
        if (SelectedDevice?.Device.EndpointGuid == d.EndpointGuid) LoadProfiles();
        _ = ApplyAsync();
    }

    // ───────────── Windows opened from an editor that is no longer the one on screen ─────────────

    private ProfileEditorViewModel FindEditor(ProfileEditorViewModel old, string endpointGuid, bool bring)
    {
        bool Shown() => Editor?.Id == old.Id && string.Equals(SelectedDevice?.Device.EndpointGuid, endpointGuid, StringComparison.OrdinalIgnoreCase);
        if (Shown()) return Editor!;
        if (!bring || Devices.FirstOrDefault(d => string.Equals(d.Device.EndpointGuid, endpointGuid, StringComparison.OrdinalIgnoreCase)) is not { } item
            || DeviceOrNew(item.Device).Profiles.All(p => p.Id != old.Id)) return old; // unplugged, or the profile was deleted
        SelectedDevice = item;
        if (!Shown()) ActivateProfile(item.Device, old.Id);
        return Shown() ? Editor! : old;
    }

    // ───────────── Automatic mode ─────────────

    private (string Guid, Profile Profile)? _beforeRule;

    public void RememberBeforeRule() =>
        _beforeRule = DefaultOutput() is { } d ? (d.EndpointGuid, DeviceOrNew(d).ActiveProfile!) : null;

    public void SetModeByRule(SoundMode mode)
    {
        if (DefaultOutput() is { } d) Unnoted(() => SetMode(d, mode));
    }

    /// <summary>
    /// The mode from before the rule, with the bass and space it had: a mode sets those, so going back to "Custom" or
    /// "Taste" by name alone would leave the game's 3D on.
    /// </summary>
    public void RestoreAfterRule(SoundMode mode)
    {
        if (DefaultOutput() is not { } d) return;
        var device = DeviceOrNew(d);
        var active = device.ActiveProfile!;
        var before = _beforeRule;
        _beforeRule = null;
        Unnoted(() =>
        {
            if (before is not { } b || b.Profile.Id != active.Id || !b.Guid.Equals(d.EndpointGuid, StringComparison.OrdinalIgnoreCase)) { SetMode(d, mode); return; }
            Store(device.WithProfile(active with { Mode = b.Profile.Mode, Bass = b.Profile.Bass, Surround = b.Profile.Surround, Crossfeed = b.Profile.Crossfeed }));
            if (SelectedDevice?.Device.EndpointGuid == d.EndpointGuid) LoadProfiles();
            _ = ApplyAsync();
        });
    }
}
