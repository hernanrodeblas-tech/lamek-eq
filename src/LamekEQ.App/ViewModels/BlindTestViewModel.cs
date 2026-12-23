using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Dsp;
using LamekEQ.Core.Lab;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>Something to compare: a profile, or no effects at all.</summary>
public sealed record BlindOption(string Name, Profile Profile, bool IsProfile);

public enum BlindStage { Choose, Running, Done }

/// <summary>
/// Blind comparison: with the listener's own music playing, two profiles hide behind "1" and "2" at the same loudness,
/// in a new random order every round. In the end it says which one was preferred, and whether chance could explain it.
/// </summary>
public sealed partial class BlindTestViewModel : ObservableObject, ILabViewModel
{
    private const int Rounds = 10;

    private readonly AudioDevice _device;
    private readonly Func<string?, Func<Profile, Profile>?, Task> _override;
    private readonly Action<string> _activate;
    private Profile _matchedA = new(), _matchedB = new();
    private BlindTest? _test;
    private bool _closed;

    public IReadOnlyList<BlindOption> Options { get; }
    [ObservableProperty] private BlindOption _optionA;
    [ObservableProperty] private BlindOption _optionB;
    [ObservableProperty] private BlindStage _stage = BlindStage.Choose;
    [ObservableProperty] private bool _preparing;
    [ObservableProperty] private string? _problem;
    [ObservableProperty] private string _roundText = "";
    /// <summary>1 or 2 while that one sounds; 0 = none chosen yet this round.</summary>
    [ObservableProperty] private int _listening;
    [ObservableProperty] private bool _canChoose;
    private bool _heardFirst, _heardSecond;

    [ObservableProperty] private string _resultTitle = "";
    [ObservableProperty] private string _resultText = "";
    [ObservableProperty] private string _matchText = "";
    [ObservableProperty] private double _shareA;
    [ObservableProperty] private double _shareB;
    [ObservableProperty] private string _countA = "";
    [ObservableProperty] private string _countB = "";
    private BlindOption? _winner;
    public bool CanUseWinner => _winner is { IsProfile: true };
    public string UseWinnerText => Loc.F("BlindUse", _winner?.Name ?? "");

    public BlindTestViewModel(AudioDevice device, IReadOnlyList<Profile> profiles, Profile current,
        Func<string?, Func<Profile, Profile>?, Task> setOverride, Action<string> activate)
    {
        _device = device;
        _override = setOverride;
        _activate = activate;
        var options = profiles.Select(p => new BlindOption(p.Name, p.Id == current.Id ? current : p, true)).ToList();
        if (options.Count == 0) options.Add(new(current.Name, current, true));
        options.Add(new(Loc.T("BlindNoEffects"), new Profile(), false));
        // The headphone correction alone: whether everything on top of it is an improvement is a good question too.
        if (current.CorrectionFilters(Ear.Left).Any())
            options.Add(new(Loc.T("BlindCorrectionOnly"), new Profile { AutoEq = current.AutoEq, HearingFit = current.HearingFit }, false));
        Options = options;
        _optionA = options.FirstOrDefault(o => o.Profile.Id == current.Id) ?? options[0];
        _optionB = options.First(o => o != _optionA);
    }

    public string DeviceText => _device.Name;
    public bool IsChoosing => Stage == BlindStage.Choose;
    public bool IsRunning => Stage == BlindStage.Running;
    public bool IsDone => Stage == BlindStage.Done;
    public bool IsFirst => Listening == 1;
    public bool IsSecond => Listening == 2;
    public bool CanStart => !Preparing && OptionA != OptionB;

    partial void OnStageChanged(BlindStage value)
    {
        OnPropertyChanged(nameof(IsChoosing));
        OnPropertyChanged(nameof(IsRunning));
        OnPropertyChanged(nameof(IsDone));
    }
    partial void OnListeningChanged(int value) { OnPropertyChanged(nameof(IsFirst)); OnPropertyChanged(nameof(IsSecond)); }
    partial void OnOptionAChanged(BlindOption value) => OnPropertyChanged(nameof(CanStart));
    partial void OnOptionBChanged(BlindOption value) => OnPropertyChanged(nameof(CanStart));
    partial void OnPreparingChanged(bool value) => OnPropertyChanged(nameof(CanStart));

    [RelayCommand]
    private async Task StartAsync()
    {
        if (!CanStart) return;
        Problem = null;
        Preparing = true;
        try
        {
            var (a, b) = (OptionA.Profile with { Enabled = true }, OptionB.Profile with { Enabled = true });
            var match = await Task.Run(() =>
            {
                static SpatialIrSet? Spatial(Profile p) => p.Surround.Enabled ? SpatialIrGenerator.Generate(p.Surround, 48000) : null;
                return LoudnessMatch.Match(a, Spatial(a), b, Spatial(b));
            });
            (_matchedA, _matchedB) = (match.A, match.B);
            MatchText = Math.Abs(match.DifferenceDb) < 0.3 ? Loc.T("BlindMatchedEven")
                : Loc.F("BlindMatched", match.DifferenceDb > 0 ? OptionA.Name : OptionB.Name, Math.Abs(match.DifferenceDb));
            if (a.Night is { Enabled: true } || b.Night is { Enabled: true }) MatchText += " " + Loc.T("BlindNight");
            // Both once: their 3D is rendered now, so switching takes the same short time for either and gives nothing away.
            await Write(_matchedB);
            await Write(_matchedA);
            if (_closed) return;
            _test = new BlindTest(Rounds);
            Stage = BlindStage.Running;
            await NewRound();
        }
        finally { Preparing = false; }
    }

    private Task Write(Profile p) => _closed ? Task.CompletedTask : _override(_device.EndpointGuid, _ => p);

    private async Task NewRound()
    {
        _heardFirst = _heardSecond = CanChoose = false;
        RoundText = Loc.F("BlindRound", _test!.Round + 1, Rounds);
        await Listen("1");
    }

    /// <summary>Switches to "1" or "2" (buttons and keys).</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task Listen(string which)
    {
        if (!IsRunning || _test is not { Finished: false } test) return;
        bool first = which == "1";
        Listening = first ? 1 : 2;
        if (first) _heardFirst = true; else _heardSecond = true;
        CanChoose = _heardFirst && _heardSecond; // no opinion before hearing both
        await Write(test.IsA(first) ? _matchedA : _matchedB);
    }

    [RelayCommand]
    private async Task Choose(string which)
    {
        if (!IsRunning || !CanChoose || _test is not { } test) return;
        test.Choose(which switch { "1" => BlindChoice.First, "2" => BlindChoice.Second, _ => BlindChoice.NoDifference });
        if (test.Finished) Finish(); else await NewRound();
    }

    private void Finish()
    {
        _ = _override(null, null);
        Listening = 0;
        var t = _test!;
        bool a = t.PreferredA >= t.PreferredB;
        _winner = t.IsClear ? (a ? OptionA : OptionB) : null;
        int most = Math.Max(t.PreferredA, t.PreferredB), voted = t.PreferredA + t.PreferredB;
        ResultTitle = _winner is { } w ? Loc.F("BlindWinner", w.Name) : Loc.T("BlindNoWinner");
        ResultText = t.IsClear ? Loc.F("BlindClear", most, voted, t.ChanceProbability * 100)
            : t.NoDifference >= Rounds / 2 ? Loc.F("BlindSame", t.NoDifference, Rounds)
            : Loc.F("BlindChance", most, voted, t.ChanceProbability * 100);
        ShareA = (double)t.PreferredA / Rounds;
        ShareB = (double)t.PreferredB / Rounds;
        CountA = $"{t.PreferredA} / {Rounds}";
        CountB = $"{t.PreferredB} / {Rounds}";
        OnPropertyChanged(nameof(CanUseWinner));
        OnPropertyChanged(nameof(UseWinnerText));
        Stage = BlindStage.Done;
    }

    /// <summary>Makes the preferred profile the active one. True: the window can close.</summary>
    public bool UseWinner()
    {
        if (_winner is not { IsProfile: true } w) return false;
        _activate(w.Profile.Id);
        return true;
    }

    [RelayCommand]
    private void Again() => Stage = BlindStage.Choose;

    /// <summary>A finished or running test without any sound, for documentation and checks.</summary>
    internal void SimulateForDemo(BlindStage stage, int prefersA = 9)
    {
        _test = new BlindTest(Rounds, 1);
        MatchText = Loc.F("BlindMatched", OptionA.Name, 2.4);
        if (stage == BlindStage.Running)
        {
            for (int i = 0; i < 3; i++) _test.Choose(BlindChoice.First);
            RoundText = Loc.F("BlindRound", 4, Rounds);
            Listening = 2;
            CanChoose = true;
            Stage = stage;
            return;
        }
        for (int i = 0; i < Rounds; i++) _test.Choose(_test.IsA(true) == i < prefersA ? BlindChoice.First : BlindChoice.Second);
        Finish();
    }

    public void Dispose()
    {
        _closed = true;
        _ = _override(null, null);
    }
}
