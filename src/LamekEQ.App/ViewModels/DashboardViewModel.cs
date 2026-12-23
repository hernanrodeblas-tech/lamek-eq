using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>Whose data a card shows: the profile being edited, or app-wide settings.</summary>
public enum CardScope { Profile, App }

/// <summary>One card of the main panel.</summary>
public sealed partial class CardViewModel : ObservableObject
{
    public CardViewModel(string id, string titleKey, CardScope scope)
    {
        Id = id;
        TitleKey = titleKey;
        Scope = scope;
        Loc.Instance.LanguageChanged += () => OnPropertyChanged(nameof(Title));
    }

    public string Id { get; }
    public string TitleKey { get; }
    public CardScope Scope { get; }
    public string Title => Loc.T(TitleKey);

    /// <summary>Data the card's template binds to (the profile editor or the main view model).</summary>
    [ObservableProperty] private object? _content;
    [ObservableProperty] private bool _visible = true;
    [ObservableProperty] private bool _wide;
    /// <summary>The card has something to show (e.g. the measurement card needs a measurement).</summary>
    [ObservableProperty] private bool _available = true;
    [ObservableProperty] private bool _contentEnabled = true;
    [ObservableProperty] private bool _customizing;
    /// <summary>Drawn at the foot of the card, in the layout by zones.</summary>
    [ObservableProperty] private TileGraphic? _graphic;
    /// <summary>Alone in its zone: it takes the whole width.</summary>
    [ObservableProperty] private bool _wideInZone;
    /// <summary>Its width in the chain layout, which arranges the cards itself.</summary>
    public bool WideInChain { get; internal set; }

    /// <summary>Shown at all: while customizing every card is listed (hidden ones dimmed), otherwise visible and available ones.</summary>
    public bool IsShown => Customizing || (Visible && Available);
    public bool ShowsContent => Visible && Available;
    public double ChromeOpacity => Visible ? 1 : 0.5;

    partial void OnVisibleChanged(bool value) { OnPropertyChanged(nameof(IsShown)); OnPropertyChanged(nameof(ShowsContent)); OnPropertyChanged(nameof(ChromeOpacity)); }
    partial void OnAvailableChanged(bool value) { OnPropertyChanged(nameof(IsShown)); OnPropertyChanged(nameof(ShowsContent)); }
    partial void OnCustomizingChanged(bool value) => OnPropertyChanged(nameof(IsShown));

    public override string ToString() => Title;
}

/// <summary>The ordered, customizable set of cards on the main panel.</summary>
public sealed partial class DashboardViewModel : ObservableObject
{
    /// <summary>Every card the app knows, in the default order, with whether it spans both columns by default.</summary>
    private static readonly (string Id, string TitleKey, CardScope Scope, bool Wide)[] Known =
    [
        ("Mode", "ModeTitle", CardScope.Profile, true),
        ("EqGraph", "GraphTitle", CardScope.Profile, true),
        ("Measurement", "MeasurementTitle", CardScope.Profile, true),
        ("Headphones", "AutoEqTitle", CardScope.Profile, false),
        ("Lab", "LabTitle", CardScope.Profile, false),
        ("Bass", "BassTitle", CardScope.Profile, false), // boost and psychoacoustic bass together ("VirtualBass" was its own card)
        ("Exciter", "ExciterTitle", CardScope.Profile, false),
        ("Haptic", "HapticTitle", CardScope.Profile, false),
        ("ParametricEq", "EqTitle", CardScope.Profile, false),
        ("Surround", "SpaceTitle", CardScope.Profile, false), // 3D and crossfeed together ("Crossfeed" was its own card)
        ("Loudness", "LoudnessTitle", CardScope.Profile, false),
        ("Level", "LevelTitle", CardScope.Profile, false), // Volume+ and night mode together (each was its own card)
        ("Dialogue", "DialogueTitle", CardScope.Profile, false),
        ("Balance", "BalanceTitle", CardScope.Profile, false),
        ("Analyzer", "AnalyzerTitle", CardScope.App, true),
        ("Microphone", "MicTitle", CardScope.App, false),
        ("Hearing", "HearingTitle", CardScope.App, false),
        ("Mixer", "MixerTitle", CardScope.App, false),
        ("AutoSwitch", "AutoSwitchTitle", CardScope.App, false),
        ("Hotkeys", "HotkeysTitle", CardScope.App, false),
    ];

    public ObservableCollection<CardViewModel> Cards { get; } = [];

    [ObservableProperty] private bool _isCustomizing;

    /// <summary>Raised when order, width or visibility changes, so the layout can be saved.</summary>
    public event Action? LayoutChanged;

    /// <summary>The list layout's groups, in this order; a card not named here goes to Extras.</summary>
    private static readonly (string Id, string TitleKey, string Icon, string[] Cards)[] KnownGroups =
    [
        ("Tuning", "GroupTuning", "\uE790", ["Mode", "EqGraph", "ParametricEq", "Bass", "Exciter", "Loudness", "Level", "Dialogue", "Balance"]),
        ("Extras", "GroupExtras", "\uE712", ["Analyzer", "Hearing", "Microphone", "Mixer", "AutoSwitch", "Hotkeys"]),
        ("Fidelity", "GroupFidelity", "\uE7F6", ["Measurement", "Headphones", "Lab"]),
        ("Effects", "GroupEffects", "\uE945", ["Haptic", "Surround"]),
    ];

    /// <summary>List layout: the cards in groups; a group is opened to show its cards (full width, in the user's order).</summary>
    public IReadOnlyList<CardGroupViewModel> Groups { get; }

    /// <summary>The path of the sound, step by step.</summary>
    public ChainViewModel Chain { get; } = new();
    /// <summary>Everything by name, beside the open card.</summary>
    public IndexViewModel Index { get; }
    /// <summary>The cockpit and the cards by zone.</summary>
    public PanelViewModel Panel { get; } = new();

    // ───────────── Views: which are offered, and the one the app opens with ─────────────

    private static readonly (DashboardLayout Layout, string Glyph)[] KnownViews =
    [
        (DashboardLayout.Cockpit, "\uE9D2"), (DashboardLayout.Cards, "\uE8A9"), (DashboardLayout.Zones, "\uECA5"),
        (DashboardLayout.Groups, "\uE8FD"), (DashboardLayout.Chain, "\uE71B"), (DashboardLayout.Index, "\uE90D"),
    ];

    public IReadOnlyList<ViewOption> Views { get; }
    public IReadOnlyList<ViewOption> ShownViews => Views.Where(v => v.IsShown).ToList();
    public bool HasSeveralViews => Views.Count(v => v.IsShown) > 1;
    public List<string> HiddenViews => Views.Where(v => !v.IsShown).Select(v => v.Layout.ToString()).ToList();
    public ViewOption? CurrentView { get => Views.First(v => v.Layout == Layout); set { if (value is not null) Layout = value.Layout; } }

    /// <summary>The view the app opens with. Choosing it also goes to it; the selector above the panel changes only what is on screen.</summary>
    [ObservableProperty] private DashboardLayout _defaultLayout;
    partial void OnDefaultLayoutChanged(DashboardLayout value)
    {
        Views.First(v => v.Layout == value).IsShown = true;
        foreach (var v in Views) v.OnDefault();
        Layout = value;
        LayoutChanged?.Invoke();
    }

    internal void OnViewsChanged()
    {
        if (!CurrentView!.IsShown) Layout = DefaultLayout;
        foreach (var name in new[] { nameof(ShownViews), nameof(HasSeveralViews), nameof(CurrentView) }) OnPropertyChanged(name);
        LayoutChanged?.Invoke();
    }

    [ObservableProperty] private DashboardLayout _layout;
    // One of them; only ever switched on, so that a radio button being unchecked chooses nothing.
    public bool IsCards { get => Layout == DashboardLayout.Cards; set { if (value) Layout = DashboardLayout.Cards; } }
    public bool IsGrouped { get => Layout == DashboardLayout.Groups; set { if (value) Layout = DashboardLayout.Groups; } }
    public bool IsChain { get => Layout == DashboardLayout.Chain; set { if (value) Layout = DashboardLayout.Chain; } }
    public bool IsIndex { get => Layout == DashboardLayout.Index; set { if (value) Layout = DashboardLayout.Index; } }
    public bool IsCockpit { get => Layout == DashboardLayout.Cockpit; set { if (value) Layout = DashboardLayout.Cockpit; } }
    public bool IsZones { get => Layout == DashboardLayout.Zones; set { if (value) Layout = DashboardLayout.Zones; } }
    /// <summary>What plays now, with the total response over it, stays above these two.</summary>
    public bool HasLive => IsCockpit || IsZones;
    /// <summary>What each host shows: only one of them builds the cards (each card exists once on screen).</summary>
    public IEnumerable<CardViewModel>? CardsShown => IsCards ? Cards : null;
    /// <summary>The list of groups (none open), or the cards of the open group.</summary>
    public IEnumerable<CardGroupViewModel>? GroupsShown => IsGrouped && OpenGroup is null ? Groups : null;
    public IEnumerable<CardViewModel>? OpenGroupCards => IsGrouped ? OpenGroup?.Cards : null;
    public bool IsInGroup => IsGrouped && OpenGroup is not null;
    /// <summary>The cards of the chain's current step, and its less used ones when unfolded (all while customizing).</summary>
    public IEnumerable<CardViewModel>? ChainCards => IsChain ? Chain.Current.Main : null;
    public IEnumerable<CardViewModel>? ChainMoreCards => IsChain && (Chain.MoreOpen || IsCustomizing) ? Chain.Current.More : null;
    /// <summary>The card chosen in the index, with its graph.</summary>
    public IEnumerable<CardViewModel>? IndexCards => IsIndex ? Index.Shown : null;
    // The cards that the graphic layouts show in a place of their own.
    public CardViewModel? GraphCard => Cards.FirstOrDefault(c => c.Id == "EqGraph");
    public CardViewModel? AnalyzerCard => Cards.FirstOrDefault(c => c.Id == "Analyzer");
    public CardViewModel? ModeCard => Cards.FirstOrDefault(c => c.Id == "Mode");
    public IEnumerable<ZoneViewModel>? CockpitZones => IsCockpit ? Panel.SoundZones : null;
    public IEnumerable<CardViewModel>? CockpitCards => IsCockpit ? Panel.OpenCards : null;
    public IEnumerable<ZoneViewModel>? ZonesShown => IsZones ? Panel.Zones : null;
    /// <summary>The sound mode, over the zones.</summary>
    public IEnumerable<CardViewModel>? ZonesTop => IsZones ? Cards.Where(c => c.Id == "Mode") : null;
    /// <summary>The cards can be put in another order (the other layouts have their own).</summary>
    public bool CanReorder => IsCards || IsGrouped;
    public string CustomizeHint => Loc.T(!CanReorder ? "ChainCustomizeHint" : "CustomizeHint");

    /// <summary>The group being looked at in the list layout; null shows every group, folded. Never remembered.</summary>
    [ObservableProperty] private CardGroupViewModel? _openGroup;
    partial void OnOpenGroupChanged(CardGroupViewModel? value) => NotifyHosts();

    partial void OnLayoutChanged(DashboardLayout value)
    {
        OpenGroup = null; // entering the list starts with every group folded
        foreach (var name in new[] { nameof(IsCards), nameof(IsGrouped), nameof(IsChain), nameof(IsIndex), nameof(IsCockpit), nameof(IsZones), nameof(HasLive), nameof(CanReorder), nameof(CustomizeHint), nameof(CurrentView) }) OnPropertyChanged(name);
        Panel.DrawInCards = value == DashboardLayout.Zones;
        NotifyHosts();
        LayoutChanged?.Invoke();
    }

    private void NotifyHosts()
    {
        OnPropertyChanged(nameof(CardsShown));
        OnPropertyChanged(nameof(GroupsShown));
        OnPropertyChanged(nameof(OpenGroupCards));
        OnPropertyChanged(nameof(IsInGroup));
        OnPropertyChanged(nameof(ChainCards));
        OnPropertyChanged(nameof(ChainMoreCards));
        OnPropertyChanged(nameof(IndexCards));
        foreach (var name in new[] { nameof(CockpitZones), nameof(ZonesShown), nameof(ZonesTop), nameof(CockpitCards) }) OnPropertyChanged(name);
    }

    [RelayCommand]
    private void ShowGroup(CardGroupViewModel? group) => OpenGroup = group;

    [RelayCommand]
    private void BackToGroups() => OpenGroup = null;

    public DashboardViewModel(IReadOnlyList<CardLayout> saved, DashboardLayout layout = DashboardLayout.Cards, IEnumerable<string>? hidden = null)
    {
        _defaultLayout = layout;
        Views = KnownViews.Select(v => new ViewOption(this, v.Layout, v.Glyph, v.Layout == layout || hidden?.Contains(v.Layout.ToString()) != true)).ToList();
        Groups = KnownGroups.Select(g => new CardGroupViewModel(g.Id, g.TitleKey, g.Icon)).ToList();
        _layout = layout;
        Chain.Changed += NotifyHosts;
        Index = new IndexViewModel(Chain);
        Index.Changed += NotifyHosts;
        Panel.DrawInCards = layout == DashboardLayout.Zones;
        Loc.Instance.LanguageChanged += () => OnPropertyChanged(nameof(CustomizeHint));
        Load(saved);
    }

    /// <summary>Groups are no longer folded one by one (a group is opened instead): nothing to remember.</summary>
    public List<string> CollapsedGroups => [];

    private CardGroupViewModel GroupOf(string cardId) =>
        Array.FindIndex(KnownGroups, g => g.Cards.Contains(cardId)) is var i and >= 0 ? Groups[i] : Groups[1];

    /// <summary>Puts every card in its group, in the current order.</summary>
    private void RebuildGroups()
    {
        foreach (var g in Groups) g.Cards.Clear();
        foreach (var c in Cards) GroupOf(c.Id).Cards.Add(c);
        foreach (var g in Groups) g.Update();
        Chain.Fill(Cards);
        Index.Fill(Cards);
        Panel.Fill(Cards, Index.Groups);
        foreach (var name in new[] { nameof(GraphCard), nameof(AnalyzerCard), nameof(ModeCard) }) OnPropertyChanged(name);
    }

    /// <summary>Cards that became part of another: the joint one shows where the first of them was, if any was shown.</summary>
    internal static IReadOnlyList<CardLayout> Joined(IReadOnlyList<CardLayout> saved)
    {
        foreach (var (into, was) in new (string, string[])[] { ("Bass", ["Bass", "VirtualBass"]), ("Level", ["Boost", "Night"]) })
        {
            var old = saved.Where(c => was.Contains(c.Id)).ToList();
            if (old.Count == 0 || (old.Count == 1 && old[0].Id == into)) continue;
            var joint = new CardLayout(into, old.Any(c => c.Visible), old.Any(c => c.Wide));
            saved = saved.Where(c => c == old[0] || !was.Contains(c.Id)).Select(c => c == old[0] ? joint : c).ToList();
        }
        return saved;
    }

    private void Load(IReadOnlyList<CardLayout> saved)
    {
        saved = Joined(saved);
        Cards.Clear();
        // Saved order first (cards that no longer exist are skipped), then cards added in newer versions.
        var order = saved.Where(s => Known.Any(k => k.Id == s.Id)).Select(s => (s.Id, (CardLayout?)s))
            .Concat(Known.Where(k => saved.All(s => s.Id != k.Id)).Select(k => (k.Id, (CardLayout?)null)));
        foreach (var (id, layout) in order)
        {
            var k = Known.First(x => x.Id == id);
            Cards.Add(new CardViewModel(k.Id, k.TitleKey, k.Scope)
            {
                Visible = layout?.Visible ?? true,
                Wide = layout?.Wide ?? k.Wide,
                Customizing = IsCustomizing,
            });
        }
        foreach (var c in Cards)
            c.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(CardViewModel.IsShown)) { GroupOf(c.Id).Update(); Chain.Update(); Index.Filter(); Panel.Refresh(); } };
        RebuildGroups();
    }

    public List<CardLayout> ToLayout() => Cards.Select(c => new CardLayout(c.Id, c.Visible, c.Wide)).ToList();

    public CardViewModel Card(string id) => Cards.First(c => c.Id == id);

    partial void OnIsCustomizingChanged(bool value)
    {
        foreach (var c in Cards) c.Customizing = value;
        OnPropertyChanged(nameof(ChainMoreCards));
    }

    [RelayCommand]
    private void ToggleCustomizing() => IsCustomizing = !IsCustomizing;

    [RelayCommand]
    private void MoveUp(CardViewModel card) => Move(card, -1);

    [RelayCommand]
    private void MoveDown(CardViewModel card) => Move(card, +1);

    private void Move(CardViewModel card, int delta)
    {
        int i = Cards.IndexOf(card), j = i + delta;
        if (i < 0 || j < 0 || j >= Cards.Count) return;
        Cards.Move(i, j);
        RebuildGroups();
        LayoutChanged?.Invoke();
    }

    /// <summary>Shows exactly these cards (the start assistant's choice); the others stay available in Customize.</summary>
    public void ShowOnly(ISet<string> ids)
    {
        foreach (var c in Cards) c.Visible = ids.Contains(c.Id);
        LayoutChanged?.Invoke();
    }

    [RelayCommand]
    private void ToggleWide(CardViewModel card)
    {
        card.Wide = !card.Wide;
        LayoutChanged?.Invoke();
    }

    [RelayCommand]
    private void ToggleVisible(CardViewModel card)
    {
        card.Visible = !card.Visible;
        LayoutChanged?.Invoke();
    }

    /// <summary>Back to the default order, widths and visibility (card contents are kept).</summary>
    [RelayCommand]
    private void ResetLayout()
    {
        var contents = Cards.ToDictionary(c => c.Id, c => (c.Content, c.Available, c.ContentEnabled));
        Load([]);
        foreach (var c in Cards)
            (c.Content, c.Available, c.ContentEnabled) = contents[c.Id];
        LayoutChanged?.Invoke();
    }
}

/// <summary>A group of cards in the list layout (a row in the list of groups; opened, its cards).</summary>
public sealed partial class CardGroupViewModel : ObservableObject
{
    public CardGroupViewModel(string id, string titleKey, string icon)
    {
        Id = id;
        TitleKey = titleKey;
        Icon = icon;
        Loc.Instance.LanguageChanged += () => { OnPropertyChanged(nameof(Title)); Update(); };
    }

    public string Id { get; }
    public string TitleKey { get; }
    public string Icon { get; }
    public string Title => Loc.T(TitleKey);
    public ObservableCollection<CardViewModel> Cards { get; } = [];

    /// <summary>Some card of the group is shown (a group whose cards are all hidden is left out).</summary>
    [ObservableProperty] private bool _hasShown;
    /// <summary>What it holds, under the title: the names of its shown cards.</summary>
    [ObservableProperty] private string _summary = "";

    public void Update()
    {
        var shown = Cards.Where(c => c.IsShown).ToList();
        HasShown = shown.Count > 0;
        Summary = string.Join(" · ", shown.Select(c => c.Title));
    }
}
