using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using LamekEQ.App.Services;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>Microphone card: which input, and its low cut, voice EQ, noise gate and gain.</summary>
public sealed partial class MicrophoneViewModel : ObservableObject
{
    private readonly DeviceService _devices;
    private readonly Func<bool> _apoInstalled;
    private readonly Action<MicrophoneSettings> _changed;
    private bool _loading = true;

    public ObservableCollection<AudioDevice> Inputs { get; } = [];
    public ICommand OpenDeviceSelector { get; }

    [ObservableProperty] private AudioDevice? _selectedInput;
    [ObservableProperty] private bool _enabled;
    [ObservableProperty] private bool _lowCut;
    [ObservableProperty] private double _voice;
    [ObservableProperty] private double _gate;
    [ObservableProperty] private double _gainDb;
    /// <summary>Equalizer APO is installed but not enabled on the chosen microphone.</summary>
    [ObservableProperty] private bool _apoMissing;
    [ObservableProperty] private bool _pluginMissing;

    public MicrophoneViewModel(MicrophoneSettings s, DeviceService devices, Func<bool> apoInstalled, ICommand openDeviceSelector,
        Action<MicrophoneSettings> changed)
    {
        _devices = devices;
        _apoInstalled = apoInstalled;
        _changed = changed;
        OpenDeviceSelector = openDeviceSelector;
        _enabled = s.Enabled;
        _lowCut = s.LowCut;
        _voice = s.Voice;
        _gate = s.Gate;
        _gainDb = s.GainDb;
        _savedGuid = s.EndpointGuid;
        Refresh(s.EndpointGuid);
        _loading = false;
    }

    /// <summary>Re-reads the list of inputs (devices plugged or unplugged), keeping the chosen one if still there.</summary>
    public void Refresh() => Refresh(_savedGuid);

    private void Refresh(string? keepGuid)
    {
        bool was = _loading;
        _loading = true;
        Inputs.Clear();
        foreach (var d in _devices.GetInputs()) Inputs.Add(d);
        SelectedInput = Inputs.FirstOrDefault(d => d.EndpointGuid.Equals(keepGuid ?? "", StringComparison.OrdinalIgnoreCase))
                        ?? Inputs.FirstOrDefault(d => d.IsDefault) ?? Inputs.FirstOrDefault();
        _loading = was;
        UpdateApoMissing();
    }

    private string? _savedGuid;

    public MicrophoneSettings ToSettings() => new()
    {
        Enabled = Enabled,
        EndpointGuid = SelectedInput?.EndpointGuid ?? _savedGuid,
        DisplayName = SelectedInput?.Name ?? "",
        LowCut = LowCut,
        Voice = Math.Round(Voice, 2),
        Gate = Math.Round(Gate, 2),
        GainDb = Math.Round(GainDb, 1),
    };

    private void UpdateApoMissing() =>
        ApoMissing = Enabled && _apoInstalled() && SelectedInput is { } d && !DeviceService.Demo
                     && ApoLocator.IsAttachedTo(d.EndpointGuid, capture: true) == false;

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName is nameof(ApoMissing) or nameof(PluginMissing)) return;
        if (e.PropertyName is nameof(SelectedInput) or nameof(Enabled)) UpdateApoMissing();
        if (e.PropertyName == nameof(SelectedInput) && SelectedInput is { } d) _savedGuid = d.EndpointGuid;
        if (!_loading) _changed(ToSettings());
    }
}
