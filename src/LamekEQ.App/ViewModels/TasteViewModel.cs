using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Dsp;
using LamekEQ.Core.Lab;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>
/// The tone tuner: with the listener's own music, twelve rounds of two versions at the same loudness that differ in bass,
/// voices or treble. The answers become the profile's own tone (mode "Taste").
/// </summary>
public sealed partial class TasteViewModel : ObservableObject, ILabViewModel
{
    private readonly AudioDevice _device;
    private readonly ProfileEditorViewModel _editor;
    private readonly Func<string?, Func<Profile, Profile>?, Task> _override;
    private readonly Profile _original;
    private SpatialIrSet? _spatial;
    private Profile _first = new(), _second = new();
    private TasteTest? _test;
    private TasteSettings _result = new();
    private bool _closed, _heardFirst, _heardSecond;

    [ObservableProperty] private BlindStage _stage = BlindStage.Choose;
    [ObservableProperty] private bool _preparing;
    [ObservableProperty] private string _roundText = "";
    [ObservableProperty] private double _progress;
    /// <summary>1 or 2 while that one sounds. In the end: 1 = the result, 2 = the profile as it was.</summary>
    [ObservableProperty] private int _listening;
    [ObservableProperty] private bool _canChoose;
    [ObservableProperty] private string _resultTitle = "";
    [ObservableProperty] private string _resultText = "";

    public TasteViewModel(AudioDevice device, ProfileEditorViewModel editor, Func<string?, Func<Profile, Profile>?, Task> setOverride)
    {
        _device = device;
        _editor = editor;
        _override = setOverride;
        _original = editor.ToProfile() with { Enabled = true };
    }

    public string DeviceText => _device.Name;
    public bool IsChoosing => Stage == BlindStage.Choose;
    public bool IsRunning => Stage == BlindStage.Running;
    public bool IsDone => Stage == BlindStage.Done;
    public bool IsFirst => Listening == 1;
    public bool IsSecond => Listening == 2;
    public string BassText => Db(_result.BassDb);
    public string VoiceText => Db(_result.VoiceDb);
    public string TrebleText => Db(_result.TrebleDb);
    private static string Db(double v) => v == 0 ? Loc.T("TasteSame") : $"{v:+0.0;−0.0} dB";

    partial void OnStageChanged(BlindStage value)
    {
        OnPropertyChanged(nameof(IsChoosing));
        OnPropertyChanged(nameof(IsRunning));
        OnPropertyChanged(nameof(IsDone));
    }
    partial void OnListeningChanged(int value) { OnPropertyChanged(nameof(IsFirst)); OnPropertyChanged(nameof(IsSecond)); }

    [RelayCommand]
    private async Task StartAsync()
    {
        if (Preparing) return;
        Preparing = true;
        try
        {
            _spatial ??= _original.Surround.Enabled ? await Task.Run(() => SpatialIrGenerator.Generate(_original.Surround, 48000)) : null;
            if (_closed) return;
            _test = new TasteTest();
            Stage = BlindStage.Running;
            await NewRound();
        }
        finally { Preparing = false; }
    }

    private Task Write(Profile p) => _closed ? Task.CompletedTask : _override(_device.EndpointGuid, _ => p);

    /// <summary>Two profiles at the same estimated loudness: the louder one would win every time.</summary>
    private void Match(Profile first, Profile second) => (_first, _second, _) = LoudnessMatch.Match(first, _spatial, second, _spatial);

    private async Task NewRound()
    {
        _heardFirst = _heardSecond = CanChoose = false;
        RoundText = Loc.F("BlindRound", _test!.Round + 1, _test.Rounds);
        Progress = (double)_test.Round / _test.Rounds;
        Match(ProfileEditorViewModel.WithTaste(_original, _test.Version(true)), ProfileEditorViewModel.WithTaste(_original, _test.Version(false)));
        await Listen("1");
    }

    /// <summary>Switches to "1" or "2" (buttons and keys).</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task Listen(string which)
    {
        if (IsChoosing) return;
        bool first = which == "1";
        Listening = first ? 1 : 2;
        if (first) _heardFirst = true; else _heardSecond = true;
        CanChoose = IsRunning && _heardFirst && _heardSecond;
        await Write(first ? _first : _second);
    }

    [RelayCommand]
    private async Task Choose(string which)
    {
        if (!IsRunning || !CanChoose || _test is not { } test) return;
        test.Choose(which switch { "1" => BlindChoice.First, "2" => BlindChoice.Second, _ => BlindChoice.NoDifference });
        if (test.Finished) await Finish(); else await NewRound();
    }

    private async Task Finish()
    {
        _result = _test!.Result(DateTime.Now);
        foreach (var name in new[] { nameof(BassText), nameof(VoiceText), nameof(TrebleText) }) OnPropertyChanged(name);
        ResultTitle = Loc.T(_result.IsFlat ? "TasteResultFlat" : "TasteResultTitle");
        ResultText = Loc.T(_result.IsFlat ? "TasteResultFlatDesc" : _test.MostlyNoDifference && Math.Max(Math.Abs(_result.BassDb), Math.Max(Math.Abs(_result.VoiceDb), Math.Abs(_result.TrebleDb))) <= 3 ? "TasteResultWeak" : "TasteResultDesc");
        Match(ProfileEditorViewModel.WithTaste(_original, _result), _original);
        Stage = BlindStage.Done;
        await Listen("1");
    }

    /// <summary>Takes the result into the profile. True: the window can close.</summary>
    public bool Apply()
    {
        if (!IsDone) return false;
        _editor.BringBack().UseTaste(_result);
        return true;
    }

    [RelayCommand]
    private void Again()
    {
        _ = _override(null, null);
        Listening = 0;
        Stage = BlindStage.Choose;
    }

    public void Dispose()
    {
        _closed = true;
        _ = _override(null, null);
    }
}
