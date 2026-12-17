using CommunityToolkit.Mvvm.ComponentModel;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>Settings window: which sections the notification-area menu shows (it is rebuilt each time it opens).</summary>
public sealed partial class TrayMenuViewModel(TrayMenuSettings s, Action<TrayMenuSettings> save) : ObservableObject
{
    [ObservableProperty] private bool _outputs = s.Outputs;
    [ObservableProperty] private bool _profiles = s.Profiles;
    [ObservableProperty] private bool _modes = s.Modes;
    [ObservableProperty] private bool _effectsToggle = s.EffectsToggle;
    [ObservableProperty] private bool _muteApps = s.MuteApps;
    [ObservableProperty] private bool _compact = s.Compact;

    public TrayMenuSettings ToSettings() => new()
    {
        Outputs = Outputs, Profiles = Profiles, Modes = Modes, EffectsToggle = EffectsToggle, MuteApps = MuteApps, Compact = Compact,
    };

    protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        save(ToSettings());
    }
}
