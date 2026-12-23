using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

public enum WelcomePage { Hello, Check, Persona, Setup, Use, Views, Summary, Ready }

/// <summary>A choice shown as a tile (what the app is for, what is plugged in).</summary>
public sealed partial class WelcomeChoice(string key, string icon) : ObservableObject
{
    public string Key { get; } = key;
    public string Icon { get; } = icon;
    public string Title => Loc.T("Welcome" + key);
    public string Text => Loc.T("Welcome" + key + "Desc");
    [ObservableProperty] private bool _isSelected;
}

/// <summary>
/// The first-start assistant: Lamek introduces itself, checks the set-up, then asks one question — "I know what I'm
/// doing" (pick equipment and interests → which cards show, then a summary of what is where) or "Guide me" (what it is
/// for and what is plugged in → a mode on the playing output, a reduced panel, then the tour over the real window). Both also choose how the panel is seen.
/// It only sets starting values: every card stays available in Customize, and it can be run again from Settings.
/// </summary>
public sealed partial class WelcomeViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private bool _guided;

    /// <summary>Close the assistant (finished or skipped); true = start the tour afterwards.</summary>
    public event Action<bool>? Closing;

    [ObservableProperty] private WelcomePage _page = WelcomePage.Hello;
    public ObservableCollection<SetupCheck> Checks { get; } = [];
    [ObservableProperty] private bool _checksOk;
    [ObservableProperty] private bool _checksBlocking;

    // Advanced path: what is plugged in and what interests (several each).
    [ObservableProperty] private bool _hasHeadphones = true;
    [ObservableProperty] private bool _hasIems;
    [ObservableProperty] private bool _hasHaptic;
    [ObservableProperty] private bool _hasSpeakers;
    [ObservableProperty] private bool _wantCorrection = true;
    [ObservableProperty] private bool _wantTone = true;
    [ObservableProperty] private bool _wantSpace = true;
    [ObservableProperty] private bool _wantMic;
    [ObservableProperty] private bool _wantHearing;
    [ObservableProperty] private bool _wantTools;
    /// <summary>The views of the panel are chosen here too, straight on it.</summary>
    public DashboardViewModel Dashboard => _main.Dashboard;
    /// <summary>The summary: the groups and cards that will show.</summary>
    public ObservableCollection<string> SummaryLines { get; } = [];

    // Guided path: one use and one kind of equipment.
    public IReadOnlyList<WelcomeChoice> Uses { get; } =
    [
        new("UseMusic", "\uE8D6"), new("UseGames", "\uE7FC"), new("UseFilms", "\uE8B2"), new("UseVoice", "\uE720"), new("UseAll", "\uE80F"),
    ];
    public IReadOnlyList<WelcomeChoice> Gear { get; } =
    [
        new("GearHeadphones", "\uE7F6"), new("GearIems", "\uE7F6"), new("GearHaptic", "\uE945"), new("GearSpeakers", "\uE7F5"),
    ];
    [ObservableProperty] private string _headphonesModel = "";

    public WelcomeViewModel(MainViewModel main)
    {
        _main = main;
        Uses[0].IsSelected = true;
        Gear[0].IsSelected = true;
        Loc.Instance.LanguageChanged += () => { foreach (var c in Uses.Concat(Gear)) { c.OnLanguage(); } };
    }

    public bool IsHello => Page == WelcomePage.Hello;
    public bool IsCheck => Page == WelcomePage.Check;
    public bool IsPersona => Page == WelcomePage.Persona;
    public bool IsSetup => Page == WelcomePage.Setup;
    public bool IsViews => Page == WelcomePage.Views;
    public bool IsSummary => Page == WelcomePage.Summary;
    public bool IsUse => Page == WelcomePage.Use;
    public bool IsReady => Page == WelcomePage.Ready;
    /// <summary>Back is offered on every page after the check.</summary>
    public bool CanGoBack => Page is not (WelcomePage.Hello or WelcomePage.Check);

    partial void OnPageChanged(WelcomePage value)
    {
        foreach (var name in new[] { nameof(IsHello), nameof(IsCheck), nameof(IsPersona), nameof(IsSetup), nameof(IsViews), nameof(IsSummary), nameof(IsUse), nameof(IsReady), nameof(CanGoBack) })
            OnPropertyChanged(name);
    }

    [RelayCommand]
    private void Start()
    {
        RunChecks();
        Page = WelcomePage.Check;
    }

    [RelayCommand]
    private void RunChecks()
    {
        Checks.Clear();
        foreach (var c in _main.SetupChecks()) Checks.Add(c);
        ChecksOk = Checks.All(c => c.Ok || c.Optional);
        ChecksBlocking = Checks.Any(c => !c.Ok && c.Blocking);
    }

    [RelayCommand]
    private void Continue() => Page = WelcomePage.Persona;

    [RelayCommand]
    private void ChooseAdvanced() { _guided = false; Page = WelcomePage.Setup; }

    [RelayCommand]
    private void ChooseGuided() { _guided = true; Page = WelcomePage.Use; }

    [RelayCommand]
    private void Back() => Page = Page switch
    {
        WelcomePage.Persona => WelcomePage.Check,
        WelcomePage.Setup or WelcomePage.Use => WelcomePage.Persona,
        WelcomePage.Views => _guided ? WelcomePage.Use : WelcomePage.Setup,
        WelcomePage.Summary or WelcomePage.Ready => WelcomePage.Views,
        _ => Page,
    };

    [RelayCommand]
    private void Pick(WelcomeChoice? choice)
    {
        if (choice is null) return;
        var group = Uses.Contains(choice) ? Uses : Gear;
        foreach (var c in group) c.IsSelected = ReferenceEquals(c, choice);
    }

    /// <summary>Advanced path: the cards that follow from the answers (the mode and its graph always).</summary>
    public ISet<string> AdvancedCards()
    {
        var ids = new HashSet<string> { "Mode", "EqGraph" };
        if (WantCorrection && (HasHeadphones || HasIems)) ids.UnionWith(["Headphones", "Measurement", "Lab"]);
        if (WantTone) ids.UnionWith(["ParametricEq", "Bass", "Exciter", "Loudness", "Level", "Dialogue", "Balance"]);
        if (WantSpace && (HasHeadphones || HasIems || HasHaptic)) ids.Add("Surround");
        if (HasHaptic) ids.Add("Haptic");
        if (WantMic) ids.Add("Microphone");
        if (WantHearing) ids.Add("Hearing");
        if (WantTools) ids.UnionWith(["Analyzer", "Mixer", "AutoSwitch", "Hotkeys"]);
        return ids;
    }

    [RelayCommand]
    private void ApplyAdvanced()
    {
        var ids = AdvancedCards();
        _main.ApplyWelcomeCards(ids);
        SummaryLines.Clear();
        foreach (var g in _main.Dashboard.Groups)
        {
            var shown = g.Cards.Where(c => ids.Contains(c.Id)).Select(c => c.Title).ToList();
            if (shown.Count > 0) SummaryLines.Add($"{g.Title}: {string.Join(" · ", shown)}");
        }
        Page = WelcomePage.Views;
    }

    [RelayCommand]
    private void ApplyGuided()
    {
        var use = Uses.First(u => u.IsSelected).Key;
        var gear = Gear.First(g => g.IsSelected).Key;
        var mode = use switch
        {
            "UseMusic" => SoundMode.Music,
            "UseGames" => SoundMode.Game,
            "UseFilms" => SoundMode.Movie,
            "UseVoice" => SoundMode.Voice,
            _ => SoundMode.Fidelity,
        };
        // A short panel to start with: the mode, the headphones' correction, bass, the space and safe listening.
        var ids = new HashSet<string> { "Mode", "Bass", "Loudness", "Hearing" };
        if (gear != "GearSpeakers") ids.UnionWith(["Headphones", "Surround", "Lab"]);
        if (gear == "GearHaptic") ids.Add("Haptic");
        if (use == "UseVoice") ids.UnionWith(["Dialogue", "Microphone"]);
        if (use == "UseFilms") ids.Add("Dialogue");
        _main.ApplyWelcomeCards(ids);
        _main.ApplyWelcomeGuided(mode, gear == "GearSpeakers" ? null : HeadphonesModel);
        Page = WelcomePage.Views;
    }

    [RelayCommand]
    private void ViewsChosen()
    {
        // The guided panel is short, but in these views the graph over the music is a strip above it, not two more cards.
        if (_guided && _main.Dashboard.DefaultLayout is (DashboardLayout.Cockpit or DashboardLayout.Zones)) _main.ShowWelcomeGraph();
        Page = _guided ? WelcomePage.Ready : WelcomePage.Summary;
    }

    [RelayCommand]
    private void Finish() => Close(tour: false);

    [RelayCommand]
    private void StartTour() => Close(tour: true);

    [RelayCommand]
    private void Skip() => Close(tour: false);

    private void Close(bool tour)
    {
        _main.MarkWelcomeDone();
        Closing?.Invoke(tour);
    }
}

public sealed partial class WelcomeChoice
{
    internal void OnLanguage()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Text));
    }
}
