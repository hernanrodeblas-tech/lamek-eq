using System.Collections.ObjectModel;
using System.Globalization;
using System.Net.Http;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.Core.Dsp;
using LamekEQ.Core.Profiles;
using LamekEQ.Core.Squig;

namespace LamekEQ.App.ViewModels;

/// <summary>A model that could be imitated, with how far its measurement can be trusted for that.</summary>
/// <param name="Closeness">0: measured by the same person; 1: same kind of headphones or rig; 2: another kind.</param>
public sealed record LikeResult(SquigEntry Entry, int Closeness)
{
    public string Name => Entry.Name;
    public string Description => $"{Entry.Database.SiteName} · {Loc.T("LikeClose" + Closeness)}";
}

/// <summary>
/// What keeps the profile in order: the features that do the same job are one choice (bass, level, what the correction
/// aims at, the tone mode), and the ones that add up say so. Rules in <see cref="Overlaps"/>.
/// </summary>
public sealed partial class ProfileEditorViewModel
{
    /// <summary>Properties worked out from others: they tell the window, but are not a change of the profile.</summary>
    private static readonly HashSet<string> Derived =
    [
        nameof(BassOff), nameof(BassBoost), nameof(BassHarmonics), nameof(LevelNormal), nameof(LevelBoost), nameof(LevelNight),
        nameof(BassNotice), nameof(BassTwice), nameof(LevelNotice), nameof(HapticNotice), nameof(LikeNotice), nameof(DialogueNotice), nameof(DialogueAllowed),
        nameof(FidelityNotice), nameof(IsTaste), nameof(TasteText), nameof(UseLike), nameof(UseCurve), nameof(UseModel), nameof(CanImitate), nameof(HasLike), nameof(LikeText),
        nameof(LikeSearchText), nameof(LikeStatus), nameof(IsSearchingLike),
    ];

    public string Id => _id;

    // ───────────── A window opened from this editor (lab, vibration test) may outlive it ─────────────

    /// <summary>Set by the main window: the editor now showing this profile, optionally bringing the profile back into view.</summary>
    internal Func<ProfileEditorViewModel, bool, ProfileEditorViewModel>? Find { get; set; }
    /// <summary>The editor that shows this profile now (this one, if none does).</summary>
    public ProfileEditorViewModel Live => Find?.Invoke(this, false) ?? this;
    /// <summary>The same, selecting the profile again if another is on screen: to apply a result to it.</summary>
    public ProfileEditorViewModel BringBack() => Find?.Invoke(this, true) ?? this;

    // ───────────── Bass: off, boost or psychoacoustic ─────────────

    public bool BassOff { get => !BassEnabled && !VirtualBassEnabled; set { if (value) PickBass(false, false); } }
    public bool BassBoost { get => BassEnabled; set { if (value) PickBass(true, false); } }
    public bool BassHarmonics { get => VirtualBassEnabled && !BassEnabled; set { if (value) PickBass(false, true); } }

    private void PickBass(bool boost, bool harmonics)
    {
        if (BassEnabled == boost && VirtualBassEnabled == harmonics) return;
        AsOneChange(() => { BassEnabled = boost; VirtualBassEnabled = harmonics; });
    }

    // ───────────── Level: as it is, louder or evened out ─────────────

    public bool LevelNormal { get => !BoostEnabled && !NightEnabled; set { if (value) PickLevel(false, false); } }
    public bool LevelBoost { get => BoostEnabled; set { if (value) PickLevel(true, false); } }
    public bool LevelNight { get => NightEnabled && !BoostEnabled; set { if (value) PickLevel(false, true); } }

    private void PickLevel(bool boost, bool night)
    {
        if (BoostEnabled == boost && NightEnabled == night) return;
        AsOneChange(() => { BoostEnabled = boost; NightEnabled = night; });
    }

    /// <summary>Several values at once: one change, one write, one undo step.</summary>
    internal void AsOneChange(Action change)
    {
        bool was = _loading;
        _loading = true;
        try { change(); } finally { _loading = was; }
        NotifyChanged();
    }

    /// <summary>Profiles from before the two were one choice may have both on: they keep sounding the same until told otherwise.</summary>
    [RelayCommand]
    private void KeepOneBass() => PickBass(true, false);
    [RelayCommand]
    private void KeepOneLevel() => PickLevel(true, false);

    // ───────────── What adds up, said where it happens ─────────────

    private IReadOnlySet<Overlap> _overlaps = new HashSet<Overlap>();

    public bool BassTwice => _overlaps.Contains(Overlap.BassTwice);
    public string? BassNotice =>
        BassTwice ? Loc.T("OverlapBassTwice")
        : _overlaps.Contains(Overlap.BassOnTaste) ? Loc.F("OverlapBassTaste", TasteBassDb)
        : _overlaps.Contains(Overlap.BassAndVibration) ? Loc.T("OverlapBassHaptic") : null;
    public string? HapticNotice => _overlaps.Contains(Overlap.BassAndVibration) ? Loc.T("OverlapBassHaptic") : null;
    public string? LevelNotice => _overlaps.Contains(Overlap.LevelTwice) ? Loc.T("OverlapLevelTwice") : null;
    public string? LikeNotice => _overlaps.Contains(Overlap.ColouredImitation) ? Loc.F("OverlapLike", AutoEq?.Like?.Name ?? "") : null;
    /// <summary>Voice mode brings the voices forward itself: dialogue clarity rests meanwhile.</summary>
    public bool DialogueAllowed => Mode != SoundMode.Voice;
    public string? DialogueNotice => DialogueAllowed ? null : Loc.T("OverlapDialogueVoice");

    /// <summary>Fidelity promises the correction alone: what is on top of it, if anything.</summary>
    public string? FidelityNotice
    {
        get
        {
            if (Mode != SoundMode.Fidelity) return null;
            var on = new List<string>();
            if (BassEnabled || VirtualBassEnabled) on.Add(Loc.T("BassTitle"));
            if (ExciterEnabled) on.Add(Loc.T("ExciterTitle"));
            if (DialogueEnabled) on.Add(Loc.T("DialogueTitle"));
            if (SurroundEnabled || CrossfeedEnabled) on.Add(Loc.T("SpaceTitle"));
            return on.Count == 0 ? null : Loc.F("OverlapFidelity", string.Join(", ", on));
        }
    }

    /// <summary>Leaves the correction alone: Fidelity mode and nothing colouring it.</summary>
    [RelayCommand]
    private void OnlyCorrection() => Take(ToProfile().OnlyCorrection());

    private void UpdateOverlaps(Profile p)
    {
        _overlaps = Overlaps.In(p);
        NotifyOrder();
    }

    private void NotifyOrder()
    {
        foreach (var name in new[] { nameof(BassTwice), nameof(BassNotice), nameof(HapticNotice), nameof(LevelNotice), nameof(LikeNotice), nameof(DialogueAllowed), nameof(DialogueNotice), nameof(FidelityNotice) })
            OnPropertyChanged(name);
    }

    private void NotifyBass() { OnPropertyChanged(nameof(BassOff)); OnPropertyChanged(nameof(BassBoost)); OnPropertyChanged(nameof(BassHarmonics)); }
    private void NotifyLevel() { OnPropertyChanged(nameof(LevelNormal)); OnPropertyChanged(nameof(LevelBoost)); OnPropertyChanged(nameof(LevelNight)); }

    // ───────────── The listener's own tone (mode "Taste") ─────────────

    [ObservableProperty] private double _tasteBassDb;
    [ObservableProperty] private double _tasteVoiceDb;
    [ObservableProperty] private double _tasteTrebleDb;
    [ObservableProperty] private DateTime? _tasteTuned;

    public bool IsTaste => Mode == SoundMode.Taste;
    public string TasteText => TasteTuned is { } t ? Loc.F("TasteTuned", t.ToString("d", CultureInfo.CurrentCulture)) : Loc.T("TasteByHand");

    private void LoadTaste(TasteSettings t)
    {
        TasteBassDb = t.BassDb;
        TasteVoiceDb = t.VoiceDb;
        TasteTrebleDb = t.TrebleDb;
        TasteTuned = t.Tuned;
    }

    private TasteSettings ToTaste() => new()
    {
        BassDb = Math.Round(TasteBassDb * 2) / 2, VoiceDb = Math.Round(TasteVoiceDb * 2) / 2, TrebleDb = Math.Round(TasteTrebleDb * 2) / 2, Tuned = TasteTuned,
    };

    /// <summary>The profile as the tuner compares it: this tone and no other bass, the rest as it is.</summary>
    public static Profile WithTaste(Profile p, TasteSettings taste) => (p with { Taste = taste }).WithMode(SoundMode.Taste) with
    {
        VirtualBass = p.VirtualBass with { Enabled = false },
    };

    /// <summary>Takes the tuner's result into this profile.</summary>
    public void UseTaste(TasteSettings taste) => Take(WithTaste(ToProfile(), taste));

    [RelayCommand]
    private void ResetTaste() => AsOneChange(() => LoadTaste(new TasteSettings()));

    /// <summary>Takes a profile's tone and space (mode, its bass and 3D, the effects a mode may switch) as one change.</summary>
    private void Take(Profile p) => AsOneChange(() =>
    {
        LoadTaste(p.Taste);
        BassEnabled = p.Bass.Enabled;
        BassGainDb = p.Bass.GainDb;
        BassFrequencyHz = p.Bass.FrequencyHz;
        VirtualBassEnabled = p.VirtualBass.Enabled;
        ExciterEnabled = p.Exciter.Enabled;
        DialogueEnabled = p.Dialogue.Enabled;
        SurroundEnabled = p.Surround.Enabled;
        Upmix51 = p.Surround.Upmix51;
        Upmix71 = p.Surround.Upmix71;
        RoomType = p.Surround.RoomType;
        Width = p.Surround.Width;
        Room = p.Surround.Room;
        CenterLevel = p.Surround.CenterLevel;
        SurroundLevel = p.Surround.SurroundLevel;
        CrossfeedEnabled = p.Crossfeed.Enabled;
        Mode = p.Mode;
    });

    // ───────────── What the correction aims at: a target curve or another model ─────────────

    /// <summary>"Another model" is chosen (its search shows, even before picking one).</summary>
    [ObservableProperty] private bool _useLike;
    [ObservableProperty] private string _likeSearchText = "";
    [ObservableProperty] private string? _likeStatus;
    [ObservableProperty] private bool _isSearchingLike;
    public ObservableCollection<LikeResult> LikeResults { get; } = [];
    private CancellationTokenSource? _likeCts;

    // Only ever switched on from the buttons: a radio button being unchecked must not undo an imitation.
    public bool UseCurve { get => !UseLike; set { if (value) UseLike = false; } }
    public bool UseModel { get => UseLike; set { if (value) UseLike = true; } }
    /// <summary>Imitating takes one's own measurement, so it needs headphones from squig.link.</summary>
    public bool CanImitate => AutoEq is { IsSquig: true };
    public bool HasLike => AutoEq?.Like is not null;
    public string LikeText => AutoEq?.Like is { } like ? Loc.F("LikeNow", like.Name, like.Measurement.SiteName) : "";

    partial void OnUseLikeChanged(bool value)
    {
        OnPropertyChanged(nameof(UseCurve));
        OnPropertyChanged(nameof(UseModel));
        LikeResults.Clear();
        LikeSearchText = "";
        LikeStatus = null;
        // Back to the curve: the imitation goes, they are one choice.
        if (!_loading && !value && AutoEq is { IsSquig: true, Like: not null } current)
            _ = FitSquigAsync(CurrentEntries(current), SelectedTarget, current.IsPerEar);
    }

    partial void OnLikeSearchTextChanged(string value) => _ = SearchLikeAsync(value);

    private async Task SearchLikeAsync(string text)
    {
        _likeCts?.Cancel();
        var cts = _likeCts = new CancellationTokenSource();
        try
        {
            await Task.Delay(250, cts.Token);
            if (string.IsNullOrWhiteSpace(text) || AutoEq is not { IsSquig: true } mine) { LikeResults.Clear(); LikeStatus = null; return; }
            IsSearchingLike = true;
            LikeStatus = Loc.T("Searching");
            var index = await _squig.GetIndexAsync(ct: cts.Token);
            var found = await Task.Run(() => RankLike(SquigClient.Search(index, text, 60), mine), cts.Token);
            cts.Token.ThrowIfCancellationRequested();
            LikeResults.Clear();
            foreach (var r in found) LikeResults.Add(r);
            LikeStatus = found.Count == 0 ? Loc.T("NoResults") : null;
        }
        catch (OperationCanceledException) { }
        catch (HttpRequestException ex) { LikeStatus = Loc.F("Offline", ex.Message); }
        finally { if (_likeCts == cts) IsSearchingLike = false; }
    }

    /// <summary>
    /// The most comparable measurements first: two people's rigs differ by as much as two headphones do, and the same
    /// person's do not. One's own model is left out.
    /// </summary>
    internal static IReadOnlyList<LikeResult> RankLike(IEnumerable<SquigEntry> found, AutoEqSelection mine) =>
        found.Where(e => !(e.Database.Url == mine.DatabaseUrl && e.File == mine.Path))
            .Select(e => new LikeResult(e, e.Database.Url == mine.DatabaseUrl ? 0 : e.Database.Type == mine.DatabaseType ? 1 : 2))
            .OrderBy(r => r.Closeness).Take(40).ToList(); // the search's own order within each

    [RelayCommand]
    private async Task ChooseLikeAsync(LikeResult? result)
    {
        if (result is null || AutoEq is not { IsSquig: true } current) return;
        await FitSquigAsync(CurrentEntries(current), SelectedTarget, current.IsPerEar, new SoundsLike(result.Name, SquigClient.ToRef(result.Entry)));
        if (ReferenceEquals(AutoEq, current)) { LikeStatus = SearchStatus; return; } // could not be downloaded
        LikeSearchText = "";
        LikeResults.Clear();
    }

    /// <summary>The curve a correction is fitted to: the imitated model's measurement or the target.</summary>
    private Task<FrequencyResponse> AimAsync(SquigTarget target, SoundsLike? like, CancellationToken ct = default) =>
        like is null ? _squig.GetTargetAsync(target, ct) : _squig.GetMeasurementAsync(SquigClient.FromRef(like.Measurement), ct);

    /// <summary>How the correction's aim reads in its subtitle.</summary>
    private static string AimText(AutoEqSelection a) => a.Like is { } like ? Loc.F("LikeAim", like.Name) : a.Target ?? "";
}
