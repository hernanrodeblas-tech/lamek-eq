using System.IO;
using System.Text.Json;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Dsp;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>
/// Hearing protection (card "Hearing"): estimates the level at the ear from what plays, the Windows volume and the
/// headphones' sensitivity, adds it up as a weekly dose (WHO safe-listening guidance) and warns at 100 %.
/// Runs in the background while enabled, even with the window closed. Only levels are kept, never audio.
/// </summary>
public sealed partial class HearingViewModel : ObservableObject, IDisposable
{
    private const double TickSeconds = 0.25;

    private readonly AudioMonitor _monitor;
    private readonly Func<(int? VolumeDb, bool Muted)> _volume;
    private readonly Action<string> _notice;
    private readonly Action _save;
    private readonly string _historyPath = Path.Combine(SettingsStore.DefaultDirectory, "hearing.json");
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(TickSeconds) };
    private HearingHistory _history;
    private bool _acquired;
    private int _ticks;
    private (int? VolumeDb, bool Muted) _lastVolume;
    private readonly Queue<double> _recent = new();

    [ObservableProperty] private bool _enabled;
    /// <summary>dB SPL the headphones produce for a full-scale sine at 100 % Windows volume.</summary>
    [ObservableProperty] private double _headphoneSpl;
    [ObservableProperty] private bool _notify;

    [ObservableProperty] private string _levelText = "";
    [ObservableProperty] private double _weekPercent;
    [ObservableProperty] private string _weekText = "";
    [ObservableProperty] private string _todayText = "";

    public HearingViewModel(HearingSettings s, AudioMonitor monitor, Func<(int? VolumeDb, bool Muted)> volume, Action<string> notice, Action save)
    {
        _monitor = monitor;
        _volume = volume;
        _notice = notice;
        _save = save;
        _enabled = s.Enabled;
        _headphoneSpl = s.HeadphoneSpl;
        _notify = s.Notify;
        _history = LoadHistory();
        _timer.Tick += (_, _) => Tick();
        Loc.Instance.LanguageChanged += UpdateTexts;
        Update();
    }

    public HearingSettings ToSettings() => new() { Enabled = Enabled, HeadphoneSpl = Math.Round(HeadphoneSpl), Notify = Notify };

    partial void OnEnabledChanged(bool value) { Update(); _save(); }
    partial void OnHeadphoneSplChanged(double value) => _save();
    partial void OnNotifyChanged(bool value) => _save();

    private void Update()
    {
        if (Enabled && !_acquired)
        {
            if (!DeviceService.Demo) _monitor.Acquire();
            _acquired = true;
            _timer.Start();
        }
        else if (!Enabled && _acquired)
        {
            _timer.Stop();
            if (!DeviceService.Demo) _monitor.Release();
            _acquired = false;
            _recent.Clear();
            SaveHistory();
        }
        UpdateTexts();
    }

    private void Tick()
    {
        if (DeviceService.Demo) { DemoTick(); return; }
        // Volume: every 2 s is plenty.
        if (_ticks++ % 8 == 0) _lastVolume = _volume();
        var levels = _monitor.Spectrum(AnalyzerViewModel.Bands);
        if (levels is null || _lastVolume.Muted || _lastVolume.VolumeDb is not { } vol)
        {
            _recent.Clear();
        }
        else
        {
            double spl = HearingDose.EstimateDbA(HearingDose.WeightedLevel(AnalyzerViewModel.Bands, levels), vol, HeadphoneSpl);
            Add(spl);
        }
        if (_ticks % 120 == 0) SaveHistory(); // every 30 s
        UpdateTexts();
    }

    private void Add(double spl)
    {
        _recent.Enqueue(spl);
        while (_recent.Count > 4) _recent.Dequeue();
        var key = DateOnly.FromDateTime(DateTime.Now).ToString("yyyy-MM-dd");
        var day = _history.Days.GetValueOrDefault(key) ?? new HearingDay(0, 0);
        _history.Days[key] = new HearingDay(day.Dose + HearingDose.Fraction(spl, TickSeconds), day.Seconds + TickSeconds);

        var today = DateOnly.FromDateTime(DateTime.Now);
        if (Notify && _history.WeekFraction(today) >= 1 && _history.WarnedOn != key)
        {
            _history = _history with { WarnedOn = key };
            _notice(Loc.T("HearingWarn"));
            SaveHistory();
        }
    }

    private void UpdateTexts()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var key = today.ToString("yyyy-MM-dd");
        double week = DeviceService.Demo ? 0.36 : _history.WeekFraction(today);
        WeekPercent = Math.Min(100, week * 100);
        WeekText = Loc.F("HearingWeek", week * 100);
        var seconds = DeviceService.Demo ? 2 * 3600 + 25 * 60 : _history.Days.GetValueOrDefault(key)?.Seconds ?? 0;
        var t = TimeSpan.FromSeconds(seconds);
        TodayText = Loc.F("HearingToday", (int)t.TotalHours, t.Minutes);
        if (!Enabled) LevelText = Loc.T("AnalyzerOff");
        else if (_recent.Count == 0 && !DeviceService.Demo) LevelText = Loc.T("AnalyzerSilent");
        else
        {
            double level = DeviceService.Demo ? 74 : 10 * Math.Log10(_recent.Average(v => Math.Pow(10, v / 10)));
            double hours = HearingDose.AllowedPerWeek(level).TotalHours;
            LevelText = !double.IsFinite(level) || level < 30 ? Loc.T("HearingLevelQuiet")
                : hours >= HearingDose.HoursInWeek ? Loc.F("HearingLevelUnlimited", level)
                : Loc.F("HearingLevel", level, hours);
        }
    }

    private void DemoTick() => UpdateTexts();

    [RelayCommand]
    private void ClearHistory()
    {
        _history = new HearingHistory();
        SaveHistory();
        UpdateTexts();
    }

    private HearingHistory LoadHistory()
    {
        try
        {
            if (File.Exists(_historyPath))
                return JsonSerializer.Deserialize<HearingHistory>(File.ReadAllText(_historyPath)) ?? new HearingHistory();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { }
        return new HearingHistory();
    }

    private void SaveHistory()
    {
        try
        {
            // Keep five weeks.
            var cutoff = DateOnly.FromDateTime(DateTime.Now).AddDays(-35).ToString("yyyy-MM-dd");
            foreach (var old in _history.Days.Keys.Where(k => string.CompareOrdinal(k, cutoff) < 0).ToList()) _history.Days.Remove(old);
            Directory.CreateDirectory(SettingsStore.DefaultDirectory);
            AtomicFile.WriteAllText(_historyPath, JsonSerializer.Serialize(_history));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    public void Dispose()
    {
        _timer.Stop();
        if (_acquired && !DeviceService.Demo) _monitor.Release();
        _acquired = false;
        SaveHistory();
    }
}
