using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>
/// The "index" layout: everything there is, named in one column in the order of the chain, each with how it stands and
/// a search; the chosen card opens beside it, with the graph it changes under it.
/// </summary>
public sealed partial class IndexViewModel : ObservableObject
{
    /// <summary>Other names a card is found by, besides its title: what is inside it.</summary>
    private static readonly Dictionary<string, string[]> Inside = new()
    {
        ["Headphones"] = ["AimTitle", "AimLike", "PerEar", "EarFitTitle", "SourceSquig"],
        ["Mode"] = ["ModeFidelity", "ModeMusic", "ModeMovie", "ModeGame", "ModeVoice", "ModeTaste", "TasteBass", "TasteVoice", "TasteTreble"],
        ["Bass"] = ["BassBoostLabel", "VirtualBassTitle", "BassDynamic"],
        ["Haptic"] = ["HapticTestTitle", "HapticSynth", "HapticPunch"],
        ["Surround"] = ["CrossfeedTitle", "SurroundTitle", "SpaceHeadSection", "Width", "RoomTypeLabel", "ChainReal71", "SpaceSpeakersSection"],
        ["Level"] = ["BoostTitle", "NightTitle"],
        ["Lab"] = ["EarFitTitle", "TasteTitle", "BlindTitle", "StageTitle"],
        ["Microphone"] = ["MicGain", "MicVoice"],
    };

    /// <summary>Cards that change the response: its graph shows under them. The headphones have their own, the measurement.</summary>
    private static readonly HashSet<string> OnGraph = ["Mode", "Bass", "ParametricEq", "Dialogue"];

    private readonly ChainViewModel _chain;
    private IReadOnlyList<CardViewModel> _cards = [];
    private string _currentId = "Mode";

    public IndexViewModel(ChainViewModel chain)
    {
        _chain = chain;
        Loc.Instance.LanguageChanged += Filter;
    }

    public ObservableCollection<IndexGroupViewModel> Groups { get; } = [];
    private IEnumerable<IndexItemViewModel> Items => Groups.SelectMany(g => g.Items);
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private bool _nothingFound;

    /// <summary>Raised when other cards have to be shown.</summary>
    public event Action? Changed;

    partial void OnSearchTextChanged(string value) => Filter();

    public IndexItemViewModel? Current => Items.FirstOrDefault(i => i.Card.Id == _currentId);

    /// <summary>The chosen card, and the graph that shows what it does.</summary>
    public IEnumerable<CardViewModel> Shown
    {
        get
        {
            var ids = new List<string> { _currentId };
            if (OnGraph.Contains(_currentId)) ids.Add("EqGraph");
            if (_currentId == "Headphones") ids.Add("Measurement");
            return ids.Select(id => _cards.FirstOrDefault(c => c.Id == id)).OfType<CardViewModel>().ToList();
        }
    }

    internal void Choose(IndexItemViewModel item)
    {
        if (item.Card.Id == _currentId) return;
        _currentId = item.Card.Id;
        foreach (var i in Items) i.OnSelection();
        OnPropertyChanged(nameof(Current));
        Changed?.Invoke();
    }

    /// <summary>The first match opens with Enter.</summary>
    [RelayCommand]
    private void ChooseFirst() { if (Items.FirstOrDefault(i => i.IsListed) is { } first) Choose(first); }

    [RelayCommand]
    private void ClearSearch() => SearchText = "";

    internal bool IsCurrent(IndexItemViewModel item) => item.Card.Id == _currentId;

    internal void Fill(IReadOnlyList<CardViewModel> cards)
    {
        var was = Items.ToDictionary(i => i.Card.Id, i => (i.State, i.IsActive, i.Notice));
        _cards = cards;
        Groups.Clear();
        foreach (var step in _chain.Steps.Concat(_chain.Tools))
        {
            // The tools go together: most have a single card.
            var group = step.Number == 0 && Groups[^1].Number == 0 ? Groups[^1] : null;
            if (group is null) Groups.Add(group = new IndexGroupViewModel(step.Number, step.Number == 0 ? null : step));
            foreach (var card in step.Main.Concat(step.More))
            {
                var item = new IndexItemViewModel(this, card);
                if (was.TryGetValue(card.Id, out var s)) (item.State, item.IsActive, item.Notice) = s;
                group.Items.Add(item);
            }
        }
        Filter();
    }

    /// <summary>A card was shown or hidden, or the search changed.</summary>
    internal void Filter()
    {
        var text = SearchText.Trim();
        foreach (var g in Groups)
        {
            foreach (var i in g.Items)
            {
                i.Match = null;
                bool found = text.Length == 0 || Has(i.Card.Title, text);
                if (!found && Inside.TryGetValue(i.Card.Id, out var keys))
                {
                    i.Match = keys.Select(k => Loc.T(k)).FirstOrDefault(n => Has(n, text));
                    found = i.Match is not null;
                }
                i.IsListed = found && i.Card.IsShown;
            }
            g.Update();
        }
        NothingFound = text.Length > 0 && Items.All(i => !i.IsListed);
        // The open card was hidden: the first one left takes its place.
        if (text.Length == 0 && Current is null or { Card.IsShown: false }) ChooseFirst();
    }

    /// <summary>Without minding capitals or accents.</summary>
    private static bool Has(string name, string text) =>
        CultureInfo.CurrentCulture.CompareInfo.IndexOf(name, text, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    /// <summary>How each card stands: its state in a word or two when it is doing something, and what to look at in it.</summary>
    internal void Describe(Profile? p, bool bridge, Func<string, string?> notice, Func<string, bool?> appCard)
    {
        foreach (var i in Items)
        {
            (string? state, bool? on) = i.Card.Scope == CardScope.App ? (null, appCard(i.Card.Id)) : p is null ? (null, false) : StateOf(i.Card.Id, p, bridge);
            i.IsActive = on is null ? null : on.Value && (i.Card.Scope == CardScope.App || p is { Enabled: true } || (bridge && i.Card.Id == "Surround"));
            i.State = on == true ? state ?? "" : "";
            i.Notice = notice(i.Card.Id);
        }
    }

    /// <summary>A null "on" means the card has nothing to switch on (a graph, a tool).</summary>
    private static (string? State, bool? On) StateOf(string id, Profile p, bool bridge) => id switch
    {
        "Headphones" => (p.AutoEq?.Like is { } like ? Loc.F("SummaryLike", like.Name) : p.AutoEq?.Name, p.AutoEq is { Enabled: true } || p.HearingFit is { Enabled: true }),
        "Mode" => (Loc.T("Mode" + p.Mode), p.Mode != SoundMode.Custom),
        "Bass" => (p.Bass.Enabled ? $"+{p.Bass.GainDb:0.#} dB" : Loc.T("BassHarmonicsLabel"), p.Bass.Enabled || p.VirtualBassActive),
        "ParametricEq" => (p.CustomFilters.Count.ToString(CultureInfo.CurrentCulture), p.CustomFilters.Count > 0),
        "Exciter" => (Percent(p.Exciter.Amount), p.Exciter is { Enabled: true, Amount: > 0 }),
        "Dialogue" => (Percent(p.Dialogue.Amount), p.DialogueActive),
        "Haptic" => ($"{p.Haptic.FrequencyHz:0} Hz", p.HapticActive),
        "Surround" => (ChainViewModel.SpaceText(p, bridge), bridge || p.Surround.Enabled || p.Crossfeed.Enabled),
        "Level" => (Loc.T(p.Boost is { Enabled: true, GainDb: > 0 } ? "BoostTitle" : "NightTitle"), p.Boost is { Enabled: true, GainDb: > 0 } || p.Night is { Enabled: true, Amount: > 0 }),
        "Loudness" => (Percent(p.Loudness.Amount), p.Loudness.Enabled),
        "Balance" => ($"{p.BalanceDb:+0.#;−0.#} dB", p.BalanceDb != 0),
        _ => (null, null),
    };

    private static string Percent(double amount) => $"{amount * 100:0} %";
}

/// <summary>A step of the chain, or the tools, with the names of its cards.</summary>
public sealed partial class IndexGroupViewModel : ObservableObject
{
    private readonly ChainStepViewModel? _step;

    public IndexGroupViewModel(int number, ChainStepViewModel? step) => (Number, _step) = (number, step);

    public int Number { get; }
    /// <summary>Without its number.</summary>
    public string PlainTitle => _step?.Title ?? Loc.T("ChainTools");
    public string Title => _step is null ? Loc.T("ChainTools") : $"{Number} · {_step.Title}";
    public ObservableCollection<IndexItemViewModel> Items { get; } = [];
    [ObservableProperty] private bool _hasShown = true;

    internal void Update()
    {
        HasShown = Items.Any(i => i.IsListed);
        OnPropertyChanged(nameof(Title));
    }
}

/// <summary>A card's name in the index.</summary>
public sealed partial class IndexItemViewModel(IndexViewModel index, CardViewModel card) : ObservableObject
{
    public CardViewModel Card => card;
    [ObservableProperty] private string _state = "";
    /// <summary>It is doing something now; null: it is not that kind of card.</summary>
    [ObservableProperty] private bool? _isActive;
    [ObservableProperty] private string? _notice;
    [ObservableProperty] private bool _isListed = true;
    /// <summary>What the search found inside the card, when it is not its name.</summary>
    [ObservableProperty] private string? _match;

    // Only ever switched on: a radio button being unchecked must not choose anything.
    public bool IsSelected { get => index.IsCurrent(this); set { if (value) index.Choose(this); } }
    internal void OnSelection() => OnPropertyChanged(nameof(IsSelected));

    public string Spoken => string.Join(". ", new[] { card.Title, State, Notice }.Where(s => !string.IsNullOrEmpty(s)));
    partial void OnStateChanged(string value) => OnPropertyChanged(nameof(Spoken));
    partial void OnNoticeChanged(string? value) => OnPropertyChanged(nameof(Spoken));
}
