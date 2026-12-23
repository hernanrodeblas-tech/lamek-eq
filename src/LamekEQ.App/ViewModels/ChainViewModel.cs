using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using LamekEQ.App.Localization;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>
/// The "chain" layout: the path the sound follows, in order (headphones, tone, space, level), each step saying how it
/// stands and opening its cards below. The tools, which are not part of that path, go apart.
/// </summary>
public sealed partial class ChainViewModel : ObservableObject
{
    /// <summary>Steps and tools with their cards; "more" ones, set less often, start folded. A card not named here goes with the last tool.</summary>
    private static readonly (string Id, string TitleKey, bool IsTool, string[] Main, string[] More)[] Known =
    [
        ("Headphones", "ChainHeadphones", false, ["Headphones", "Measurement"], []),
        ("Tone", "ChainTone", false, ["Mode", "EqGraph", "Bass"], ["ParametricEq", "Exciter", "Dialogue", "Haptic"]),
        ("Space", "SpaceTitle", false, ["Surround"], []),
        ("Level", "LevelTitle", false, ["Level", "Loudness", "Balance"], []),
        ("Lab", "LabTitle", true, ["Lab"], []),
        ("Listen", "ChainListen", true, ["Analyzer", "Hearing"], []),
        ("Mixer", "MixerTitle", true, ["Mixer"], []),
        ("Mic", "MicTitle", true, ["Microphone"], []),
        ("Auto", "ChainAuto", true, ["AutoSwitch", "Hotkeys"], []),
    ];

    /// <summary>Cards that take half the width here; the others are alone in their place and take it all.</summary>
    private static readonly HashSet<string> Half = ["ParametricEq", "Exciter", "Dialogue", "Haptic", "Level", "Loudness", "Balance", "AutoSwitch", "Hotkeys"];

    public IReadOnlyList<ChainStepViewModel> Steps { get; }
    public IReadOnlyList<ChainStepViewModel> Tools { get; }
    private IEnumerable<ChainStepViewModel> All => Steps.Concat(Tools);

    /// <summary>The step or tool whose cards are shown. Not remembered: the app opens on the tone.</summary>
    [ObservableProperty] private ChainStepViewModel _current;
    /// <summary>The current step's less used cards are unfolded.</summary>
    [ObservableProperty] private bool _moreOpen;

    /// <summary>Raised when other cards have to be shown.</summary>
    public event Action? Changed;

    public ChainViewModel()
    {
        int n = 0;
        var all = Known.Select(k => new ChainStepViewModel(this, k.Id, k.TitleKey, k.IsTool ? 0 : ++n, k.Main, k.More)).ToList();
        Steps = all.Where(s => s.Number > 0).ToList();
        Tools = all.Where(s => s.Number == 0).ToList();
        _current = Steps[1];
    }

    partial void OnCurrentChanged(ChainStepViewModel value)
    {
        MoreOpen = false;
        foreach (var s in All) s.OnSelection();
        Changed?.Invoke();
    }

    partial void OnMoreOpenChanged(bool value) => Changed?.Invoke();

    /// <summary>Hands the cards out to their steps, in the chain's own order.</summary>
    internal void Fill(IReadOnlyCollection<CardViewModel> cards)
    {
        foreach (var c in cards) c.WideInChain = !Half.Contains(c.Id);
        foreach (var s in All) s.Fill(cards);
        foreach (var c in cards.Where(c => Known.All(k => !k.Main.Contains(c.Id) && !k.More.Contains(c.Id)))) Tools[^1].Main.Add(c);
        Update();
    }

    /// <summary>A card was shown or hidden.</summary>
    internal void Update()
    {
        foreach (var s in All) s.Update();
        if (!Current.HasShown && Current.Number == 0) Current = Steps[1]; // a tool with nothing left to show is gone
    }

    /// <summary>What each step does now, and what there is to look at in it.</summary>
    internal void Describe(Profile? p, bool bridge, string? headphones, string? tone, string? space, string? level)
    {
        Steps[0].Say(p is null ? "" : PhonesText(p), p is { Enabled: true } && (p.AutoEq is { Enabled: true } || p.HearingFit is { Enabled: true }), headphones);
        Steps[1].Say(p is null ? "" : ToneText(p) is { Length: > 0 } t ? t : Loc.T("SummaryFlat"), p is { Enabled: true } && ToneText(p).Length > 0, tone);
        Steps[2].Say(p is null ? "" : SpaceText(p, bridge), bridge || p is { Enabled: true } && (p.Surround.Enabled || p.Crossfeed.Enabled), space);
        Steps[3].Say(p is null ? "" : LevelText(p) is { Length: > 0 } l ? l : Loc.T("LevelNormal"), p is { Enabled: true } && LevelText(p).Length > 0, level);
    }

    private static string Join(IEnumerable<string> parts) => string.Join(" · ", parts);

    private static string PhonesText(Profile p)
    {
        var parts = new List<string>();
        if (p.AutoEq is { Enabled: true } a) parts.Add(a.Like is { } like ? Loc.F("SummaryLike", like.Name) : a.Name);
        if (p.HearingFit is { Enabled: true }) parts.Add(Loc.T("ChainFit"));
        return parts.Count == 0 ? Loc.T("ChainNoCorrection") : Join(parts);
    }

    private static string ToneText(Profile p)
    {
        var parts = new List<string>();
        if (p.Mode != SoundMode.Custom) parts.Add(Loc.T("Mode" + p.Mode));
        if (p.Bass.Enabled) parts.Add(Loc.F(p.Bass.Dynamic ? "SummaryBassDynamic" : "SummaryBass", p.Bass.GainDb));
        if (p.VirtualBassActive) parts.Add(Loc.T("SummaryVirtualBass"));
        if (p.CustomFilters.Count > 0) parts.Add(p.CustomFilters.Count == 1 ? Loc.T("SummaryBandOne") : Loc.F("SummaryBands", p.CustomFilters.Count));
        if (p.Exciter is { Enabled: true, Amount: > 0 }) parts.Add(Loc.T("ExciterTitle"));
        if (p.DialogueActive) parts.Add(Loc.T("SummaryDialogue"));
        if (p.HapticActive) parts.Add(Loc.F("SummaryHaptic", p.Haptic.FrequencyHz));
        return Join(parts);
    }

    internal static string SpaceText(Profile p, bool bridge) =>
        bridge ? Loc.T("ChainReal71")
        : p.Surround.Enabled ? Loc.T(!p.Surround.Upmix51 ? "Summary3D" : p.Surround.Upmix71 ? "Summary3D71" : "Summary3D51")
        : Loc.T(p.Crossfeed.Enabled ? "CrossfeedTitle" : "SpaceOffLabel");

    private static string LevelText(Profile p)
    {
        var parts = new List<string>();
        if (p.Boost is { Enabled: true, GainDb: > 0 }) parts.Add(Loc.T("BoostTitle"));
        if (p.Night is { Enabled: true, Amount: > 0 }) parts.Add(Loc.T("NightTitle"));
        if (p.Loudness.Enabled) parts.Add(Loc.T("LoudnessTitle"));
        if (p.BalanceDb != 0) parts.Add(Loc.T("BalanceTitle"));
        return Join(parts);
    }
}

/// <summary>A step of the chain (numbered) or a tool (number 0).</summary>
public sealed partial class ChainStepViewModel : ObservableObject
{
    private readonly ChainViewModel _chain;
    private readonly string _titleKey;
    private readonly string[] _main, _more;

    public ChainStepViewModel(ChainViewModel chain, string id, string titleKey, int number, string[] main, string[] more)
    {
        (_chain, Id, _titleKey, Number, _main, _more) = (chain, id, titleKey, number, main, more);
        Loc.Instance.LanguageChanged += () => { OnPropertyChanged(nameof(Title)); Update(); };
    }

    public string Id { get; }
    public int Number { get; }
    public string Title => Loc.T(_titleKey);
    public ObservableCollection<CardViewModel> Main { get; } = [];
    public ObservableCollection<CardViewModel> More { get; } = [];

    /// <summary>How it stands, in a few words ("Music · Bass +6 dB").</summary>
    [ObservableProperty] private string _state = "";
    /// <summary>It changes the sound now.</summary>
    [ObservableProperty] private bool _isActive;
    /// <summary>Something to look at in its cards (two settings adding up, an effect that is not reaching the output…).</summary>
    [ObservableProperty] private string? _notice;
    [ObservableProperty] private bool _hasShown;
    /// <summary>The names of the folded cards; empty when there are none.</summary>
    [ObservableProperty] private string _moreText = "";

    // Only ever switched on: a radio button being unchecked must not choose anything.
    public bool IsSelected { get => _chain.Current == this; set { if (value) _chain.Current = this; } }
    internal void OnSelection() => OnPropertyChanged(nameof(IsSelected));

    /// <summary>For a screen reader: everything the step shows.</summary>
    public string Spoken => string.Join(". ", new[] { Title, State, Notice }.Where(s => !string.IsNullOrEmpty(s)));

    internal void Say(string state, bool active, string? notice)
    {
        (State, IsActive, Notice) = (state, active, notice);
        OnPropertyChanged(nameof(Spoken));
    }

    internal void Fill(IEnumerable<CardViewModel> cards)
    {
        foreach (var (into, ids) in new[] { (Main, _main), (More, _more) })
        {
            into.Clear();
            foreach (var id in ids) if (cards.FirstOrDefault(c => c.Id == id) is { } card) into.Add(card);
        }
    }

    internal void Update()
    {
        var more = More.Where(c => c.IsShown).ToList();
        HasShown = more.Count > 0 || Main.Any(c => c.IsShown);
        MoreText = string.Join(" · ", more.Select(c => c.Title));
        OnPropertyChanged(nameof(Spoken));
    }
}
