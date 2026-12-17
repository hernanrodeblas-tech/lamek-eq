using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;

namespace LamekEQ.App.ViewModels;

/// <summary>One frame of the analyser: smoothed level and peak hold per band, in dBFS.</summary>
public sealed record SpectrumFrame(IReadOnlyList<(double Lo, double Hi)> Bands, double[] Levels, double[] Peaks);

/// <summary>Live spectrum of what the default output plays (card "Analyzer").</summary>
public sealed partial class AnalyzerViewModel : ObservableObject
{
    public const double FloorDb = -84, TopDb = -6;

    private readonly AudioMonitor _monitor;
    private readonly Action _save;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly double[] _levels, _peaks;
    private readonly int[] _peakAge;
    private bool _running;
    private double _demoTime;

    /// <summary>1/6-octave bands from 20 Hz to 20 kHz.</summary>
    public static IReadOnlyList<(double Lo, double Hi)> Bands { get; } = MakeBands();

    [ObservableProperty] private bool _enabled;
    /// <summary>The main window is on screen (no capture while it is hidden or minimised).</summary>
    [ObservableProperty] private bool _active;
    [ObservableProperty] private SpectrumFrame? _frame;
    [ObservableProperty] private string _status = "";

    public AnalyzerViewModel(AudioMonitor monitor, bool enabled, Action save)
    {
        _monitor = monitor;
        _save = save;
        _enabled = enabled;
        _levels = Enumerable.Repeat(FloorDb, Bands.Count).ToArray();
        _peaks = Enumerable.Repeat(FloorDb, Bands.Count).ToArray();
        _peakAge = new int[Bands.Count];
        _timer.Tick += (_, _) => Tick();
        Loc.Instance.LanguageChanged += UpdateStatus;
        UpdateStatus();
    }

    private static IReadOnlyList<(double, double)> MakeBands()
    {
        var list = new List<(double, double)>();
        double step = Math.Pow(2, 1.0 / 6), half = Math.Pow(2, 1.0 / 12);
        for (double f = 20; f <= 20000 * 1.001; f *= step) list.Add((f / half, f * half));
        return list;
    }

    partial void OnEnabledChanged(bool value) { Update(); _save(); }
    partial void OnActiveChanged(bool value) => Update();

    private void Update()
    {
        bool run = Enabled && Active;
        if (run == _running) return;
        _running = run;
        if (run)
        {
            if (!DeviceService.Demo) _monitor.Acquire();
            _timer.Start();
        }
        else
        {
            _timer.Stop();
            if (!DeviceService.Demo) _monitor.Release();
            Array.Fill(_levels, FloorDb);
            Array.Fill(_peaks, FloorDb);
            Frame = null;
        }
        UpdateStatus();
    }

    private void Tick()
    {
        var now = DeviceService.Demo ? DemoSpectrum() : _monitor.Spectrum(Bands);
        for (int b = 0; b < _levels.Length; b++)
        {
            double target = Math.Clamp(now?[b] ?? FloorDb, FloorDb, TopDb);
            // Fast rise, steady fall (about 36 dB/s), like a hardware analyser.
            _levels[b] = target > _levels[b] ? _levels[b] + (target - _levels[b]) * 0.6 : Math.Max(target, _levels[b] - 1.2);
            if (_levels[b] >= _peaks[b]) { _peaks[b] = _levels[b]; _peakAge[b] = 0; }
            else if (++_peakAge[b] > 30) _peaks[b] = Math.Max(_levels[b], _peaks[b] - 0.6);
        }
        Frame = new SpectrumFrame(Bands, (double[])_levels.Clone(), (double[])_peaks.Clone());
        UpdateStatus(now is null); // the setter only notifies when the text changes
    }

    private void UpdateStatus() => UpdateStatus(Frame is null || !(DeviceService.Demo || _monitor.IsPlaying));

    private void UpdateStatus(bool silent) =>
        Status = !Enabled ? Loc.T("AnalyzerOff") : !Active ? "" : silent ? Loc.T("AnalyzerSilent") : Loc.T("AnalyzerListening");

    /// <summary>Demo mode (screenshots): a plausible, moving music spectrum.</summary>
    private double[] DemoSpectrum()
    {
        _demoTime += 0.033;
        var r = new double[Bands.Count];
        for (int b = 0; b < r.Length; b++)
        {
            double f = Math.Sqrt(Bands[b].Lo * Bands[b].Hi), oct = Math.Log2(f / 1000);
            double tilt = -32 - 3.2 * oct - (f < 40 ? (40 - f) * 0.4 : 0) - (f > 12000 ? (f - 12000) / 600 : 0);
            double kick = 9 * Math.Exp(-Math.Pow(Math.Log2(f / 60), 2) * 3) * Math.Pow(0.5 + 0.5 * Math.Sin(_demoTime * 7.5), 6);
            double voice = 6 * Math.Exp(-Math.Pow(Math.Log2(f / 900), 2) * 2) * (0.6 + 0.4 * Math.Sin(_demoTime * 2.1 + 1));
            double wobble = 3 * Math.Sin(_demoTime * 3.3 + b * 0.9) * Math.Sin(_demoTime * 1.7 + b * 0.37);
            r[b] = tilt + kick + voice + wobble;
        }
        return r;
    }
}
