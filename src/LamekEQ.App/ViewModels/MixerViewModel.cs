using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;

namespace LamekEQ.App.ViewModels;

/// <summary>One program in the mixer: volume 0..100 and mute, written straight to Windows.</summary>
public sealed partial class AppVolumeViewModel : ObservableObject
{
    private AppAudio _app;
    private bool _updating;

    [ObservableProperty] private double _volume;
    [ObservableProperty] private bool _muted;

    public AppVolumeViewModel(AppAudio app)
    {
        _app = app;
        Update(app);
    }

    public int ProcessId => _app.ProcessId;
    public string Name => _app.Name;
    public ImageSource? Icon => _app.Icon;
    public bool HasIcon => _app.Icon is not null;

    /// <summary>Fresh sessions and values from Windows (another mixer may have changed them).</summary>
    public void Update(AppAudio app)
    {
        _app = app;
        _updating = true;
        double v = Math.Round(app.Volume * 100);
        if (Math.Abs(v - Volume) >= 1) Volume = v;
        Muted = app.Muted;
        _updating = false;
    }

    partial void OnVolumeChanged(double value) { if (!_updating) _app.SetVolume((float)(value / 100)); }
    partial void OnMutedChanged(bool value) { if (!_updating) _app.SetMuted(value); }

    [RelayCommand]
    private void ToggleMute() => Muted = !Muted;
}

/// <summary>
/// Per-app volume (card "Mixer" and the tray menu): the programs playing on the default output, refreshed every
/// 1.5 s while the window is on screen.
/// </summary>
public sealed partial class MixerViewModel : ObservableObject
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1.5) };

    public ObservableCollection<AppVolumeViewModel> Apps { get; } = [];

    /// <summary>The main window is on screen.</summary>
    [ObservableProperty] private bool _active;
    [ObservableProperty] private bool _isEmpty = true;

    public MixerViewModel()
    {
        _timer.Tick += (_, _) => Refresh();
    }

    partial void OnActiveChanged(bool value)
    {
        if (value) { Refresh(); _timer.Start(); }
        else _timer.Stop();
    }

    public void Refresh()
    {
        var now = AppAudioSessions.List(Loc.T("MixerSystemSounds"));
        for (int i = Apps.Count - 1; i >= 0; i--)
            if (now.All(a => a.ProcessId != Apps[i].ProcessId)) Apps.RemoveAt(i);
        for (int i = 0; i < now.Count; i++)
        {
            var existing = Apps.FirstOrDefault(a => a.ProcessId == now[i].ProcessId);
            if (existing is null) Apps.Insert(Math.Min(i, Apps.Count), new AppVolumeViewModel(now[i]));
            else existing.Update(now[i]);
        }
        IsEmpty = Apps.Count == 0;
    }
}
