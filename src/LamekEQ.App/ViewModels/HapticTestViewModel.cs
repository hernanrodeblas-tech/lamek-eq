using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>
/// Vibration test: a deep tone (15..150 Hz) played on the headphones, by hand or as a slow sweep, while the listener
/// marks where they shake most; the result becomes the vibration band's centre. While the tone plays, Lamek EQ's
/// processing of that device is paused (the EQ and the vibration band would shape the tone).
/// </summary>
public sealed partial class HapticTestViewModel : ObservableObject, IDisposable
{
    private const double SweepSeconds = 30;

    private readonly AudioDevice _device;
    private readonly ProfileEditorViewModel _editor;
    private readonly Action<string?> _bypass;
    private readonly TestSignalPlayer _player = new();
    private readonly DispatcherTimer _sweep = new() { Interval = TimeSpan.FromMilliseconds(40) };

    [ObservableProperty] private double _frequencyHz = 50;
    [ObservableProperty] private double _levelDb = -20;
    [ObservableProperty] private bool _isTonePlaying;
    [ObservableProperty] private bool _isSweeping;
    [ObservableProperty] private string _status = "";
    [ObservableProperty] private bool _isError;

    public ObservableCollection<double> Marks { get; } = [];

    public HapticTestViewModel(AudioDevice device, ProfileEditorViewModel editor, Action<string?> bypass)
    {
        _device = device;
        _editor = editor;
        _bypass = bypass;
        _frequencyHz = editor.HapticFrequencyHz;
        _sweep.Tick += (_, _) => SweepStep();
        Marks.CollectionChanged += (_, _) => OnMarksChanged();
    }

    public string DeviceText => Loc.F("HapticTestDevice", _device.Name);

    public double MinHz => HapticSettings.MinHz;
    public double MaxHz => HapticSettings.MaxHz;

    /// <summary>Frequency as a 0..1 slider position on a log scale (every octave equally wide).</summary>
    public double FrequencyPosition
    {
        get => Math.Log(FrequencyHz / MinHz) / Math.Log(MaxHz / MinHz);
        set => FrequencyHz = Math.Round(MinHz * Math.Pow(MaxHz / MinHz, Math.Clamp(value, 0, 1)), 1);
    }

    public string FrequencyText => $"{FrequencyHz:0} Hz";
    public string LevelText => $"{LevelDb:0} dB";

    /// <summary>Median of the marks: where the headphones shook most (the peak).</summary>
    public double? SuggestedHz => Marks.Count == 0 ? null : Math.Round(Median(Marks));

    /// <summary>
    /// The range: from the lowest to the highest mark, at least a little either side of the peak (a third of an
    /// octave: one mark, or marks all at the same place, still give a usable band).
    /// </summary>
    public (double Low, double Peak, double High)? SuggestedRange => SuggestedHz is not { } peak ? null
        : (Math.Round(Math.Clamp(Math.Min(Marks.Min(), peak / 1.26), MinHz, MaxHz)), peak,
           Math.Round(Math.Clamp(Math.Max(Marks.Max(), peak * 1.26), MinHz, MaxHz)));

    public bool HasMarks => Marks.Count > 0;
    public string ResultText => SuggestedRange is { } r ? Loc.F("HapticTestResult", r.Low, r.High, r.Peak) : Loc.T("HapticTestNoMarks");
    public string UseText => SuggestedRange is { } r ? Loc.F("HapticTestUse", r.Low, r.High) : "";

    partial void OnFrequencyHzChanged(double value)
    {
        OnPropertyChanged(nameof(FrequencyPosition));
        OnPropertyChanged(nameof(FrequencyText));
        if (IsTonePlaying) _player.SetTone(value, LevelDb);
    }

    partial void OnLevelDbChanged(double value)
    {
        OnPropertyChanged(nameof(LevelText));
        if (IsTonePlaying) _player.SetTone(FrequencyHz, value);
    }

    private void OnMarksChanged()
    {
        OnPropertyChanged(nameof(SuggestedHz));
        OnPropertyChanged(nameof(SuggestedRange));
        OnPropertyChanged(nameof(HasMarks));
        OnPropertyChanged(nameof(ResultText));
        OnPropertyChanged(nameof(UseText));
    }

    [RelayCommand]
    private void ToggleTone()
    {
        if (IsTonePlaying) StopTone();
        else StartTone();
    }

    private bool StartTone()
    {
        try
        {
            _bypass(_device.EndpointGuid);
            _player.PlayTone(_device.Id, FrequencyHz, LevelDb);
            IsTonePlaying = true;
            SetStatus("", false);
            return true;
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException or ArgumentException)
        {
            _bypass(null);
            SetStatus(Loc.F("HapticTestDeviceError", _device.Name, ex.Message), true);
            return false;
        }
    }

    private void StopTone()
    {
        _sweep.Stop();
        IsSweeping = false;
        if (!IsTonePlaying) return;
        _player.Stop();
        IsTonePlaying = false;
        _bypass(null);
    }

    /// <summary>Slow sweep from 15 to 150 Hz (30 s, each octave as long); press Mark whenever it shakes most.</summary>
    [RelayCommand]
    private void ToggleSweep()
    {
        if (IsSweeping) { _sweep.Stop(); IsSweeping = false; return; }
        if (!IsTonePlaying && !StartTone()) return;
        if (FrequencyPosition >= 0.999) FrequencyPosition = 0;
        IsSweeping = true;
        _sweep.Start();
    }

    private void SweepStep()
    {
        double next = FrequencyPosition + _sweep.Interval.TotalSeconds / SweepSeconds;
        if (next >= 1) { FrequencyPosition = 1; _sweep.Stop(); IsSweeping = false; return; }
        FrequencyPosition = next;
    }

    [RelayCommand]
    private void Mark()
    {
        if (!IsTonePlaying) return;
        Marks.Add(Math.Round(FrequencyHz));
    }

    [RelayCommand]
    private void ClearMarks() => Marks.Clear();

    /// <summary>Puts the result into the vibration card (and switches it on).</summary>
    [RelayCommand]
    private void UseSuggested()
    {
        if (SuggestedRange is not { } r) return;
        // Peak first, then the edges (the card keeps low ≤ peak ≤ high).
        var editor = _editor.BringBack();
        editor.HapticFrequencyHz = r.Peak;
        editor.HapticLowHz = r.Low;
        editor.HapticHighHz = r.High;
        editor.HapticEnabled = true;
        SetStatus(Loc.F("HapticTestUsed", r.Low, r.High, r.Peak), false);
    }

    private void SetStatus(string text, bool error)
    {
        Status = text;
        IsError = error;
    }

    private static double Median(IEnumerable<double> values)
    {
        var v = values.Order().ToArray();
        return v.Length % 2 == 1 ? v[v.Length / 2] : (v[v.Length / 2 - 1] + v[v.Length / 2]) / 2;
    }

    public void Dispose()
    {
        StopTone();
        _player.Dispose();
    }
}
