using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Dsp;
using LamekEQ.Core.Lab;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>A head to try on the stage, with the score of the last challenge played with it.</summary>
public sealed partial class StageHead(string name, string? file, string? fileName) : ObservableObject
{
    public string Name { get; } = name;
    public string? File { get; } = file;
    public string? FileName { get; } = fileName;
    [ObservableProperty] private bool _isSelected;
    [ObservableProperty] private bool _isBest;
    [ObservableProperty] private string? _scoreText;
    public LocalizationScore? Score { get; set; }
}

/// <summary>
/// The 3D stage: a sound that can be dragged around the listener's head, through the same head and room as the 3D, and
/// a challenge ("where does it come from?") that finds out which head suits the listener. The output's own 3D is off
/// meanwhile (it would be applied twice); the headphone correction and the rest of the profile stay.
/// </summary>
public sealed partial class StageViewModel : ObservableObject, ILabViewModel
{
    private readonly AudioDevice _device;
    private readonly ProfileEditorViewModel _editor;
    private readonly Func<string?, Func<Profile, Profile>?, Task> _override;
    private readonly OrbitPlayer _player = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly Dictionary<(string? Head, OrbitSound Sound, bool Room), OrbitScene> _scenes = [];
    private readonly SurroundSettings _settings;
    private LocalizationGame? _game;
    private int _rate, _loadTurn;
    private bool _closed;

    public ObservableCollection<StageHead> Heads { get; } = [];

    [ObservableProperty] private double _azimuth = 30;
    [ObservableProperty] private bool _isPlaying;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _circling;
    [ObservableProperty] private bool _plain;
    [ObservableProperty] private bool _withRoom = true;
    [ObservableProperty] private OrbitSound _sound = OrbitSound.Rhythm;
    [ObservableProperty] private string? _problem;

    // The challenge
    [ObservableProperty] private bool _isGame;
    /// <summary>The listener has pointed; the true direction shows until "Next".</summary>
    [ObservableProperty] private bool _isRevealed;
    [ObservableProperty] private double? _guess;
    [ObservableProperty] private double? _truth;
    [ObservableProperty] private string _gameText = "";

    public StageViewModel(AudioDevice device, ProfileEditorViewModel editor, Func<string?, Func<Profile, Profile>?, Task> setOverride)
    {
        _device = device;
        _editor = editor;
        _override = setOverride;
        _settings = editor.ToProfile().Surround;
        Heads.Add(new StageHead(Loc.T("HrtfModelShort"), null, null));
        Heads.Add(new StageHead("KU 100", SofaHrtf.BuiltInKu100, "KU 100 (SADIE II D1)"));
        if (_settings.HrtfFile is { } own && own != SofaHrtf.BuiltInKu100)
            Heads.Add(new StageHead(System.IO.Path.GetFileNameWithoutExtension(own), own, _settings.HrtfName));
        (Heads.FirstOrDefault(h => h.File == _settings.HrtfFile) ?? Heads[0]).IsSelected = true;
        _timer.Tick += (_, _) => { if (Circling) Azimuth = _player.Azimuth; };
    }

    public string DeviceText => _device.Name;
    public StageHead Head => Heads.First(h => h.IsSelected);
    public bool IsFree => !IsGame;
    public bool ShowSource => !IsGame;
    public bool SoundRhythm { get => Sound == OrbitSound.Rhythm; set { if (value) Sound = OrbitSound.Rhythm; } }
    public bool SoundMelody { get => Sound == OrbitSound.Melody; set { if (value) Sound = OrbitSound.Melody; } }
    public bool SoundSteps { get => Sound == OrbitSound.Steps; set { if (value) Sound = OrbitSound.Steps; } }
    public bool HasOwnRoom => HesuviHrir.IsHesuviPath(Head.File);
    /// <summary>The chosen head is not the profile's yet.</summary>
    public bool CanUseHead => Head.File != _editor.Live.HrtfFile || !_editor.Live.SurroundEnabled;
    public string UseHeadText => Loc.F("StageUseHead", Head.Name);
    public string DirectionText => Direction(Azimuth);

    private static string Direction(double azimuth)
    {
        double a = LocalizationGame.Normalize(azimuth), abs = Math.Abs(a);
        string key = abs <= 15 ? "StageFront" : abs >= 165 ? "StageBack"
            : (abs < 75 ? "StageFront" : abs <= 105 ? "Stage" : "StageBack") + (a > 0 ? "Right" : "Left");
        return Loc.T(key);
    }

    partial void OnAzimuthChanged(double value)
    {
        if (!Circling && !IsGame) _player.MoveTo(value);
        OnPropertyChanged(nameof(DirectionText));
    }

    partial void OnCirclingChanged(bool value)
    {
        if (!value) _player.MoveTo(Azimuth);
        _player.Speed = value ? 40 : 0;
    }

    partial void OnPlainChanged(bool value) => _player.Plain = value;
    partial void OnWithRoomChanged(bool value) => _ = LoadAsync();
    partial void OnSoundChanged(OrbitSound value)
    {
        OnPropertyChanged(nameof(SoundRhythm));
        OnPropertyChanged(nameof(SoundMelody));
        OnPropertyChanged(nameof(SoundSteps));
        _ = LoadAsync();
    }
    partial void OnIsGameChanged(bool value) { OnPropertyChanged(nameof(IsFree)); OnPropertyChanged(nameof(ShowSource)); }

    [RelayCommand]
    private void ChooseHead(StageHead? head)
    {
        if (head is null || IsGame) return;
        foreach (var h in Heads) h.IsSelected = h == head;
        OnPropertyChanged(nameof(HasOwnRoom));
        OnPropertyChanged(nameof(CanUseHead));
        OnPropertyChanged(nameof(UseHeadText));
        _ = LoadAsync();
    }

    [RelayCommand]
    private async Task TogglePlayAsync()
    {
        if (IsPlaying) { StopGame(); Stop(); return; }
        await PlayAsync();
    }

    private async Task<bool> PlayAsync()
    {
        if (IsPlaying) return true;
        Problem = null;
        try
        {
            _rate = LabPlayer.RateOf(_device.Id);
            await _override(_device.EndpointGuid, p => p with
            {
                Surround = p.Surround with { Enabled = false }, Crossfeed = p.Crossfeed with { Enabled = false },
            });
            await LoadAsync();
            if (_closed) return false;
            _player.Muted = false;
            _player.MoveTo(Azimuth, jump: true);
            _player.Start(_device.Id);
            _timer.Start();
            return IsPlaying = true;
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException or ArgumentException)
        {
            Problem = ex.Message == "mono" ? Loc.T("LabMono") : Loc.F("HapticTestDeviceError", _device.Name, ex.Message);
            Stop();
            return false;
        }
    }

    private void Stop()
    {
        Circling = false;
        _timer.Stop();
        _player.Dispose();
        IsPlaying = false;
        _ = _override(null, null);
    }

    /// <summary>Renders the chosen sound with the chosen head (once each) and hands it to the player.</summary>
    private async Task LoadAsync()
    {
        if (_rate == 0) return; // nothing has played yet: rendered when it does
        int turn = ++_loadTurn;
        var key = (Head.File, Sound, WithRoom);
        if (!_scenes.TryGetValue(key, out var scene))
        {
            IsLoading = true;
            var settings = _settings with { HrtfFile = key.File, Room = key.WithRoom ? Math.Max(0.25, _settings.Room) : 0 };
            int rate = _rate;
            scene = await Task.Run(() => OrbitScene.Render(settings, key.Sound, rate));
            _scenes[key] = scene;
            if (_scenes.Count > 6) _scenes.Remove(_scenes.Keys.First(k => k != key)); // about 40 MB each
        }
        if (turn != _loadTurn) return;
        IsLoading = false;
        _player.Use(scene);
    }

    // ───────────── The challenge ─────────────

    [RelayCommand]
    private async Task StartGameAsync()
    {
        if (IsGame) { StopGame(); return; }
        Circling = false;
        Plain = false;
        if (!await PlayAsync()) return;
        _game = new LocalizationGame();
        IsGame = true;
        NextRound();
    }

    private void NextRound()
    {
        Guess = Truth = null;
        IsRevealed = false;
        _player.MoveTo(_game!.CurrentDirection, jump: true);
        _player.Muted = false;
        GameText = Loc.F("StageRound", _game.Round + 1, _game.Rounds);
    }

    /// <summary>The listener pointed somewhere on the circle: a guess in the challenge, a new place otherwise.</summary>
    public void PointAt(double azimuth)
    {
        if (!IsGame) { Circling = false; Azimuth = azimuth; return; }
        if (IsRevealed || _game is not { Finished: false } game) return;
        double truth = game.CurrentDirection, error = game.Guess(azimuth);
        Guess = azimuth;
        Truth = truth;
        IsRevealed = true;
        GameText = LocalizationGame.IsSwap(truth, azimuth) ? Loc.T("StageSwap") : Loc.F(error <= 15 ? "StageGood" : "StageError", error);
    }

    [RelayCommand]
    private void NextInGame()
    {
        if (_game is not { } game || !IsRevealed) return;
        if (!game.Finished) { NextRound(); return; }
        SetScore(Head, game.Score);
        StopGame();
    }

    private void SetScore(StageHead head, LocalizationScore s)
    {
        head.Score = s;
        head.ScoreText = Loc.F("StageScore", s.MeanErrorDeg, s.FrontBackSwaps);
        var played = Heads.Where(h => h.Score is not null).ToList();
        var best = played.Count > 1 ? played.MinBy(h => LocalizationGame.Penalty(h.Score!)) : null;
        foreach (var h in Heads) h.IsBest = h == best;
        GameText = best is not null ? Loc.F("StageBest", best.Name) : Loc.T("StageTryAnother");
    }

    private void StopGame()
    {
        if (!IsGame) return;
        _game = null;
        Guess = Truth = null;
        IsRevealed = false;
        IsGame = false;
        _player.MoveTo(Azimuth);
    }

    /// <summary>The chosen head for the profile's 3D (switching it on).</summary>
    [RelayCommand]
    private void UseHead()
    {
        _editor.BringBack().UseHead(Head.File, Head.FileName);
        OnPropertyChanged(nameof(CanUseHead));
    }

    internal void SimulateForDemo(bool game)
    {
        if (!game) { Azimuth = 62; IsPlaying = true; return; }
        SetScore(Heads[0], new LocalizationScore(31, 3, 8));
        SetScore(Heads[1], new LocalizationScore(17, 1, 8));
        _game = new LocalizationGame(8, 3);
        IsGame = IsPlaying = true;
        double truth = _game.CurrentDirection;
        PointAt(truth + 24);
    }

    public void Dispose()
    {
        _closed = true;
        StopGame();
        Stop();
        _scenes.Clear();
    }
}
