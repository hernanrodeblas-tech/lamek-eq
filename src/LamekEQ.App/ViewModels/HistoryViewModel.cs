using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>One earlier version of a profile in the list.</summary>
public sealed partial class VersionItem(ProfileVersion version, string title, string summary, string change) : ObservableObject
{
    public ProfileVersion Version { get; } = version;
    public string Title { get; } = title;
    public string Summary { get; } = summary;
    /// <summary>What would change by going back to it.</summary>
    public string Change { get; } = change;
    [ObservableProperty] private bool _isListening;
}

/// <summary>Earlier versions of the profile on screen, and the profiles deleted from this output: listen to them, or bring one back.</summary>
public sealed partial class HistoryViewModel : ObservableObject, ILabViewModel
{
    private readonly AudioDevice _device;
    private readonly Func<IReadOnlyList<ProfileVersion>> _versions;
    private readonly Func<DeviceProfile> _now;
    private readonly Func<Profile, string> _summary;
    private readonly Func<string?, Func<Profile, Profile>?, Task>? _override;
    private readonly Action<Profile> _restore;
    private readonly Action _clear;

    public ObservableCollection<VersionItem> Items { get; } = [];
    public bool IsEmpty => Items.Count == 0;
    public bool HasItems => Items.Count > 0;
    /// <summary>With real 7.1 on, the sound goes another way and a version cannot be tried.</summary>
    public bool CanListen => _override is not null;
    public string DeviceText => _device.Name;

    public HistoryViewModel(AudioDevice device, Func<IReadOnlyList<ProfileVersion>> versions, Func<DeviceProfile> now, Func<Profile, string> summary,
        Func<string?, Func<Profile, Profile>?, Task>? setOverride, Action<Profile> restore, Action clear)
    {
        (_device, _versions, _now, _summary, _override, _restore, _clear) = (device, versions, now, summary, setOverride, restore, clear);
        Fill();
    }

    private void Fill()
    {
        Items.Clear();
        var now = _now();
        var active = now.ActiveProfile;
        foreach (var stored in _versions())
        {
            var current = now.Profiles.FirstOrDefault(p => p.Id == stored.Profile.Id);
            // Versions do not hold the hearing fit: going back keeps the one there is now.
            var v = stored with { Profile = stored.Profile with { HearingFit = current?.HearingFit } };
            if (current is not null && current.Id != active?.Id) continue; // another profile's: seen when that one is chosen
            var change = current is null ? ProfileArea.None : ProfileDiff.Between(current, v.Profile);
            if (current is not null && change == ProfileArea.None) continue; // the same as now
            var when = When(v.Taken);
            Items.Add(new VersionItem(v, current is null ? Loc.F("HistoryDeleted", v.Profile.Name, when) : when, _summary(v.Profile),
                current is null ? Loc.T("HistoryDeletedDesc") : Loc.F("HistoryChange", MainViewModel.AreaNames(change))));
        }
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasItems));
    }

    private static string When(DateTime t)
    {
        var time = t.ToString("t", CultureInfo.CurrentCulture);
        return t.Date == DateTime.Today ? Loc.F("HistoryToday", time) : t.Date == DateTime.Today.AddDays(-1) ? Loc.F("HistoryYesterday", time)
            : $"{t.ToString("d", CultureInfo.CurrentCulture)}, {time}";
    }

    /// <summary>Plays with a version until pressed again, another is chosen or the window closes. Nothing is saved.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ListenAsync(VersionItem? item)
    {
        if (item is null || _override is null) return;
        bool on = !item.IsListening;
        foreach (var i in Items) i.IsListening = on && i == item;
        if (on) await _override(_device.EndpointGuid, _ => item.Version.Profile);
        else await _override(null, null);
    }

    /// <summary>Brings a version back; the window closes after it.</summary>
    public void Restore(VersionItem item)
    {
        _ = _override?.Invoke(null, null);
        _restore(item.Version.Profile);
    }

    public void Clear()
    {
        _ = _override?.Invoke(null, null);
        _clear();
        Fill();
    }

    public void Dispose() => _ = _override?.Invoke(null, null);
}
