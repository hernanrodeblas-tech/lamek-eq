using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Lab;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

public enum EarFitStage { Intro, Running, Done }

/// <summary>
/// "Fit to your ears": plays the hearing test's tones one ear at a time, takes the answers (a button or the space bar)
/// and turns the thresholds into a gentle EQ for each ear. Only the headphone correction stays on meanwhile: the result
/// is then about the listener, not about the bass boost.
/// </summary>
public sealed partial class EarFitViewModel : ObservableObject, ILabViewModel
{
    /// <summary>How long an answer counts after a tone starts, and the soonest a real one can come.</summary>
    private const int AnswerMs = 1900, SoonestMs = 130;
    private const double SampleDb = -45;

    private readonly AudioDevice _device;
    private readonly ProfileEditorViewModel _editor;
    private readonly Func<string?, Func<Profile, Profile>?, Task> _override;
    private readonly Func<int?> _volume;
    private readonly PulsePlayer _player = new();
    private readonly Random _random = new();
    private CancellationTokenSource? _run;
    private HearingTest? _test;
    private HearingFit? _result;
    private TaskCompletionSource? _pressed;
    private long _lastPress;

    [ObservableProperty] private EarFitStage _stage = EarFitStage.Intro;
    [ObservableProperty] private double _progress;
    [ObservableProperty] private string _progressText = "";
    [ObservableProperty] private bool _samplePlaying;
    [ObservableProperty] private string? _problem;
    /// <summary>Lights the button for a moment after every press.</summary>
    [ObservableProperty] private bool _pressFlash;

    [ObservableProperty] private IReadOnlyList<Point> _leftCurve = [];
    [ObservableProperty] private IReadOnlyList<Point> _rightCurve = [];
    [ObservableProperty] private string _resultText = "";
    [ObservableProperty] private string? _resultWarning;
    [ObservableProperty] private double _strength = HearingFit.DefaultStrength;

    public EarFitViewModel(AudioDevice device, ProfileEditorViewModel editor, Func<string?, Func<Profile, Profile>?, Task> setOverride, Func<int?> volume)
    {
        _device = device;
        _editor = editor;
        _override = setOverride;
        _volume = volume;
        if (editor.CorrectionName is null) Problem = Loc.T("EarFitNoCorrection");
    }

    public string DeviceText => _device.Name;
    public bool IsIntro => Stage == EarFitStage.Intro;
    public bool IsRunning => Stage == EarFitStage.Running;
    public bool IsDone => Stage == EarFitStage.Done;
    public bool HasGains => _result is { } r && (r.FiltersLeft.Count > 0 || r.FiltersRight.Count > 0);

    partial void OnStageChanged(EarFitStage value)
    {
        OnPropertyChanged(nameof(IsIntro));
        OnPropertyChanged(nameof(IsRunning));
        OnPropertyChanged(nameof(IsDone));
    }

    /// <summary>A quiet reference tone in both ears, to set a comfortable Windows volume before starting.</summary>
    [RelayCommand]
    private void ToggleSample()
    {
        if (SamplePlaying) { _player.Silence(); SamplePlaying = false; return; }
        if (!Open()) return;
        _player.Play(null, 1000, SampleDb, loop: true);
        SamplePlaying = true;
    }

    private bool Open()
    {
        try { _player.Start(_device.Id); return true; }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException or ArgumentException)
        {
            Problem = ex.Message == "mono" ? Loc.T("LabMono") : Loc.F("HapticTestDeviceError", _device.Name, ex.Message);
            return false;
        }
    }

    [RelayCommand]
    private async Task StartAsync()
    {
        if (IsRunning || !Open()) return;
        _player.Silence();
        SamplePlaying = false;
        Problem = null;
        _run = new CancellationTokenSource();
        var ct = _run.Token;
        _test = new HearingTest();
        UpdateProgress();
        Stage = EarFitStage.Running;
        try
        {
            await _override(_device.EndpointGuid, p => new Profile { AutoEq = p.AutoEq });
            await Task.Delay(900, ct);
            await RunAsync(_test, ct);
            Finish(_test);
        }
        catch (OperationCanceledException) { }
        finally
        {
            _player.Silence();
            _ = _override(null, null);
        }
    }

    private async Task RunAsync(HearingTest test, CancellationToken ct)
    {
        int? volume = _volume();
        while (test.Current is { } trial)
        {
            // An uneven pause before every tone. A press during it (a late answer, or a guess) makes it start over.
            int gap = _random.Next(550, 1500);
            long from = Environment.TickCount64;
            while (Environment.TickCount64 - Math.Max(from, _lastPress) < gap)
            {
                await Task.Delay(40, ct);
                // The levels only mean something at one volume.
                if (volume is { } v && _volume() is { } now && Math.Abs(now - v) > 1)
                {
                    Problem = Loc.T("EarFitVolumeMoved");
                    from = Environment.TickCount64;
                }
                else if (Problem is not null) Problem = null;
            }

            _pressed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            long start = Environment.TickCount64;
            if (!trial.IsCatch) _player.Play(trial.RightEar, trial.Hz, trial.LevelDb);
            var first = await Task.WhenAny(_pressed.Task, Task.Delay(AnswerMs, ct));
            ct.ThrowIfCancellationRequested();
            bool heard = first == _pressed.Task;
            _pressed = null;
            _player.Silence();
            if (heard && Environment.TickCount64 - start < SoonestMs) continue; // too soon to be an answer: ask again
            test.Answer(heard);
            UpdateProgress();
        }
    }

    /// <summary>"I hear it".</summary>
    [RelayCommand]
    private async Task HeardAsync()
    {
        if (!IsRunning) return;
        _lastPress = Environment.TickCount64;
        _pressed?.TrySetResult();
        PressFlash = true;
        await Task.Delay(140);
        PressFlash = false;
    }

    private void UpdateProgress()
    {
        if (_test is not { } t) return;
        Progress = t.Progress;
        // Which ear, never which tone or level: knowing what to expect changes the answers.
        ProgressText = Loc.T(t.Current is { RightEar: true } ? "EarFitRight" : "EarFitLeft");
    }

    private void Finish(HearingTest t)
    {
        _result = HearingFit.From(t.Left, t.Right, DateTime.Now, Strength) with { Correction = _editor.Live.CorrectionName };
        var (l, r) = HearingFit.Excess(t.Left, t.Right);
        ResultWarning = t.Unreliable ? Loc.F("EarFitUnreliable", t.SilentHeard, t.SilentAsked)
            : t.HitFloor ? Loc.T("EarFitTooLoud") : t.HitCeiling ? Loc.T("EarFitTooQuiet")
            : l.Concat(r).Max() >= 35 ? Loc.T("EarFitSeeSomeone") : null;
        ResultText = Describe(t, l, r);
        ShowResult();
        Stage = EarFitStage.Done;
    }

    private static string Describe(HearingTest t, double[] l, double[] r)
    {
        int at = Enumerable.Range(0, l.Length).MaxBy(i => Math.Abs(l[i] - r[i]));
        double difference = l[at] - r[at];
        string ears = Math.Abs(difference) < 10 ? Loc.T("EarFitEven")
            : Loc.F(difference > 0 ? "EarFitLeftLess" : "EarFitRightLess", Math.Abs(difference), t.Left[at].Hz / 1000);
        double high = Enumerable.Range(0, l.Length).Where(i => t.Left[i].Hz >= 6000).Average(i => (l[i] + r[i]) / 2);
        return high >= 12 ? ears + " " + Loc.F("EarFitTreble", high) : ears;
    }

    partial void OnStrengthChanged(double value)
    {
        if (_result is null) return;
        _result = _result.WithStrength(Math.Round(value, 2));
        ShowResult();
    }

    private void ShowResult()
    {
        if (_result is not { } fit) return;
        var freqs = Core.Dsp.ResponseCalculator.LogFrequencies(12);
        IReadOnlyList<Point> Curve(IReadOnlyList<Core.Dsp.EqFilter> filters) => freqs.Select(f => new Point(f, filters.Sum(x => x.MagnitudeDb(f)))).ToList();
        LeftCurve = Curve(fit.FiltersLeft);
        RightCurve = Curve(fit.FiltersRight);
        OnPropertyChanged(nameof(HasGains));
    }

    /// <summary>Takes the fit into the profile. True: the window can close.</summary>
    public bool Apply()
    {
        if (_result is null) return false;
        _editor.BringBack().UseFit(_result);
        return true;
    }

    [RelayCommand]
    private void Again()
    {
        _result = null;
        ResultWarning = null;
        Stage = EarFitStage.Intro;
    }

    /// <summary>Made-up answers of someone with slightly less treble on the right, for documentation and checks.</summary>
    internal void SimulateForDemo(EarFitStage stage)
    {
        _test = new HearingTest(1);
        double Of(bool right, double hz) => -88 + HearingFit.ReferenceDb(hz) + (right && hz >= 4000 ? 20 : hz >= 6000 ? 11 : 0);
        for (int i = 0; _test.Current is { } t && (stage == EarFitStage.Done || i < 60); i++) _test.Answer(!t.IsCatch && t.LevelDb >= Of(t.RightEar, t.Hz));
        UpdateProgress();
        if (stage == EarFitStage.Done) Finish(_test); else Stage = stage;
    }

    public void Dispose()
    {
        _run?.Cancel();
        _player.Dispose();
        _ = _override(null, null);
    }
}
