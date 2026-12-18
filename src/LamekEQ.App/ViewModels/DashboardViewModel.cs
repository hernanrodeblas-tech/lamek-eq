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
        ("Bass", "BassTitle", CardScope.Profile, false),
        ("VirtualBass", "VirtualBassTitle", CardScope.Profile, false),
        ("Exciter", "ExciterTitle", CardScope.Profile, false),
        ("Haptic", "HapticTitle", CardScope.Profile, false),
        ("ParametricEq", "EqTitle", CardScope.Profile, false),
        ("Surround", "SpaceTitle", CardScope.Profile, false), // 3D and crossfeed together ("Crossfeed" was its own card)
        ("Loudness", "LoudnessTitle", CardScope.Profile, false),
        ("Boost", "BoostTitle", CardScope.Profile, false),
        ("Night", "NightTitle", CardScope.Profile, false),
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
        ("Tuning", "GroupTuning", "\uE790", ["Mode", "EqGraph", "ParametricEq", "Bass", "VirtualBass", "Exciter", "Loudness", "Boost", "Night", "Dialogue", "Balance"]),
        ("Extras", "GroupExtras", "\uE712", ["Analyzer", "Hearing", "Microphone", "Mixer", "AutoSwitch", "Hotkeys"]),
        ("Fidelity", "GroupFidelity", "\uE7F6", ["Measurement", "Headphones"]),
        ("Effects", "GroupEffects", "\uE945", ["Haptic", "Surround"]),
    ];

    /// <summary>List layout: the cards in groups; a group is opened to show its cards (full width, in the user's order).</summary>
    public IReadOnlyList<CardGroupViewModel> Groups { get; }

    /// <summary>List layout instead of free cards.</summary>
    [ObservableProperty] private bool _isGrouped;
    public bool IsCards { get => !IsGrouped; set => IsGrouped = !value; }
    /// <summary>What each host shows: only one of the two builds the cards (each card exists once on screen).</summary>
    public IEnumerable<CardViewModel>? CardsShown => IsGrouped ? null : Cards;
    /// <summary>The list of groups (none open), or the cards of the open group.</summary>
    public IEnumerable<CardGroupViewModel>? GroupsShown => IsGrouped && OpenGroup is null ? Groups : null;
    public IEnumerable<CardViewModel>? OpenGroupCards => IsGrouped ? OpenGroup?.Cards : null;
    public bool IsInGroup => IsGrouped && OpenGroup is not null;

    /// <summary>The group being looked at in the list layout; null shows every group, folded. Never remembered.</summary>
    [ObservableProperty] private CardGroupViewModel? _openGroup;
    partial void OnOpenGroupChanged(CardGroupViewModel? value) => NotifyHosts();

    partial void OnIsGroupedChanged(bool value)
    {
        OpenGroup = null; // entering the list starts with every group folded
        OnPropertyChanged(nameof(IsCards));
        NotifyHosts();
        LayoutChanged?.Invoke();
    }

    private void NotifyHosts()
    {
        OnPropertyChanged(nameof(CardsShown));
        OnPropertyChanged(nameof(GroupsShown));
        OnPropertyChanged(nameof(OpenGroupCards));
        OnPropertyChanged(nameof(IsInGroup));
    }

    [RelayCommand]
    private void ShowGroup(CardGroupViewModel? group) => OpenGroup = group;

    [RelayCommand]
    private void BackToGroups() => OpenGroup = null;

    public DashboardViewModel(IReadOnlyList<CardLayout> saved, DashboardLayout layout = DashboardLayout.Cards, IEnumerable<string>? collapsed = null)
    {
        Groups = KnownGroups.Select(g => new CardGroupViewModel(g.Id, g.TitleKey, g.Icon)).ToList();
        _isGrouped = layout == DashboardLayout.Groups;
        Load(saved);
    }

    public DashboardLayout Layout => IsGrouped ? DashboardLayout.Groups : DashboardLayout.Cards;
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
    }

    private void Load(IReadOnlyList<CardLayout> saved)
    {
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
            c.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(CardViewModel.IsShown)) GroupOf(c.Id).Update(); };
        RebuildGroups();
    }

    public List<CardLayout> ToLayout() => Cards.Select(c => new CardLayout(c.Id, c.Visible, c.Wide)).ToList();

    public CardViewModel Card(string id) => Cards.First(c => c.Id == id);

    partial void OnIsCustomizingChanged(bool value)
    {
        foreach (var c in Cards) c.Customizing = value;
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
