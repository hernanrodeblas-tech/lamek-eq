using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>What a function's small drawing shows: which one, and the profile it is drawn from.</summary>
public sealed record TileGraphic(string Id, Profile Profile, bool On, bool Bridge);

/// <summary>
/// The two graphic layouts, over the same four zones (headphones, tone, space, level) and the tools:
/// the "cockpit", where every function is a tile with its own drawing and the chosen one is set below, and "cards by
/// zone", the full cards with the functions that are off folded to one line. What plays now stays above both.
/// </summary>
public sealed partial class PanelViewModel : ObservableObject
{
    /// <summary>Cards that have a place of their own in these layouts: above the zones, or with the headphones.</summary>
    private static readonly HashSet<string> Apart = ["Mode", "EqGraph", "Measurement", "Analyzer"];

    /// <summary>The main setting of a function, for the slider of the cockpit.</summary>
    private sealed record Quick(string LabelKey, double Min, double Max, double Step, Func<double> Get, Action<double> Set, Func<double, string> Text);

    private IReadOnlyList<CardViewModel> _cards = [];
    private ProfileEditorViewModel? _editor;
    private bool _bridge;
    private string _currentId = "Bass";
    // Which of the two kinds was on, to switch the same one on again.
    private bool _harmonics, _boost, _crossfeed;

    public PanelViewModel() => Loc.Instance.LanguageChanged += () => { foreach (var z in Zones) z.OnLanguage(); foreach (var t in Tiles) t.OnLanguage(); Refresh(); };

    /// <summary>The four zones of the sound, and the tools last.</summary>
    public ObservableCollection<ZoneViewModel> Zones { get; } = [];
    public IReadOnlyList<ZoneViewModel> SoundZones { get; private set; } = [];
    public ZoneViewModel? Tools => Zones.FirstOrDefault(z => z.Number == 0);
    private IEnumerable<TileViewModel> Tiles => Zones.SelectMany(z => z.Tiles);

    /// <summary>The switches of the app's own cards (analyser, hearing, microphone…), which are not the profile's.</summary>
    internal Dictionary<string, (Func<bool> Get, Action<bool> Set)> AppSwitches { get; } = [];

    /// <summary>The cockpit shows the chosen function's whole card instead of its main setting.</summary>
    [ObservableProperty] private bool _moreOpen;
    /// <summary>Cards by zone is on screen: its cards carry their drawing.</summary>
    internal bool DrawInCards { get => _drawInCards; set { _drawInCards = value; Refresh(); } }
    private bool _drawInCards;

    partial void OnMoreOpenChanged(bool value) { Notify(); Chosen?.Invoke(); }

    // ───────────── The chosen function (cockpit) ─────────────

    public TileViewModel? Current => Tiles.FirstOrDefault(t => t.Card.Id == _currentId);
    public bool IsMode => _currentId == "Mode";
    public bool HasQuick => Current is { } t && QuickOf(t.Card.Id) is not null;
    /// <summary>The slim bar with the main setting; functions without one open their card straight away.</summary>
    public bool ShowsQuick => HasQuick && !MoreOpen && Current!.Card.IsShown;
    public bool ShowsLess => HasQuick && MoreOpen;
    /// <summary>The cards open under the tiles (none while the slim bar is enough).</summary>
    public ObservableCollection<CardViewModel> OpenCards { get; } = [];

    private void UpdateOpenCards()
    {
        List<CardViewModel> wanted = [];
        if (!IsMode && !ShowsQuick && Current is { } t)
        {
            wanted.Add(t.Card);
            if (t.Card.Id == "Headphones" && _cards.FirstOrDefault(c => c.Id == "Measurement") is { } measurement) wanted.Add(measurement);
        }
        ZoneViewModel.Match(OpenCards, wanted);
    }

    public string QuickLabel => Q is { } q ? Loc.T(q.LabelKey) : "";
    public string QuickText => Q is { } q ? q.Text(q.Get()) : "";
    public double QuickStep => Q is { } q ? q.Step / (q.Max - q.Min) : 0.05;
    /// <summary>0..1 over its range: the slider's own limits never change, so choosing another function cannot move a value.</summary>
    public double QuickValue
    {
        get => Q is { } q ? Math.Clamp((q.Get() - q.Min) / (q.Max - q.Min), 0, 1) : 0;
        set
        {
            if (Q is not { } q || Current is not { } t || _editor is not { } e) return;
            double v = Math.Round((q.Min + value * (q.Max - q.Min)) / q.Step) * q.Step;
            if (Math.Abs(v - q.Get()) < q.Step / 100) return;
            // Moving it is asking for it: a function that was off comes on, all as one change.
            e.AsOneChange(() => { if (t is { CanSwitch: true, IsOn: false }) Set(t.Card.Id, true); q.Set(v); });
        }
    }
    private Quick? Q => Current is { } t ? QuickOf(t.Card.Id) : null;

    /// <summary>The chosen function's settings have just been put under the tiles.</summary>
    public event Action? Chosen;

    internal void Choose(string id)
    {
        if (id == _currentId) return;
        _currentId = id;
        foreach (var t in Tiles) t.OnSelection();
        Notify();
        Chosen?.Invoke();
    }

    [RelayCommand]
    private void SelectMode(ModeOption mode)
    {
        _editor?.SelectModeCommand.Execute(mode.Mode);
        Choose("Mode");
    }

    [RelayCommand] private void More() => MoreOpen = true;
    [RelayCommand] private void Less() => MoreOpen = false;

    private void Notify()
    {
        foreach (var n in new[] { nameof(Current), nameof(IsMode), nameof(HasQuick), nameof(ShowsQuick), nameof(ShowsLess) }) OnPropertyChanged(n);
        NotifyQuick();
        UpdateOpenCards();
    }

    private void NotifyQuick()
    {
        foreach (var n in new[] { nameof(QuickLabel), nameof(QuickText), nameof(QuickStep), nameof(QuickValue) }) OnPropertyChanged(n);
    }

    // ───────────── Every function's switch and main setting ─────────────

    private static string Percent(double v) => $"{v * 100:0} %";
    private static string Gain(double v) => $"{v:+0.0;−0.0;0} dB";

    private Quick? QuickOf(string id)
    {
        if (_editor is not { } e) return null;
        return id switch
        {
            "Bass" when e.BassHarmonics || (e.BassOff && _harmonics) => new("Intensity", 0, 1, 0.05, () => e.VirtualBassAmount, v => e.VirtualBassAmount = v, Percent),
            "Bass" => new("BassAmount", 0, 15, 0.5, () => e.BassGainDb, v => e.BassGainDb = v, Gain),
            "Exciter" => new("Intensity", 0, 1, 0.05, () => e.ExciterAmount, v => e.ExciterAmount = v, Percent),
            "Dialogue" when e.DialogueAllowed => new("Intensity", 0, 1, 0.05, () => e.DialogueAmount, v => e.DialogueAmount = v, Percent),
            "Haptic" => new("HapticAmount", 0, 1, 0.05, () => e.HapticAmount, v => e.HapticAmount = v, Percent),
            "Surround" when e.SpaceCrossfeed || (e.SpaceOff && _crossfeed && !_bridge) => new("Intensity", 0, 1, 0.05, () => e.CrossfeedStrength, v => e.CrossfeedStrength = v, Percent),
            "Surround" when !e.IsHesuvi => new("Width", 0, 1, 0.05, () => e.Width, v => e.Width = v, Percent),
            "Level" when e.LevelBoost || (e.LevelNormal && _boost) => new("BoostAmount", 0, 12, 0.5, () => e.BoostGainDb, v => e.BoostGainDb = v, Gain),
            "Level" => new("Intensity", 0, 1, 0.05, () => e.NightAmount, v => e.NightAmount = v, Percent),
            "Loudness" => new("Intensity", 0, 1, 0.05, () => e.LoudnessAmount, v => e.LoudnessAmount = v, Percent),
            "Balance" => new("BalanceTitle", -6, 6, 0.5, () => e.BalanceDb, v => e.BalanceDb = v, _ => e.BalanceText),
            _ => null,
        };
    }

    /// <summary>Whether it is switched on; null: it has no switch (or nothing to switch yet).</summary>
    private bool? Get(string id)
    {
        if (AppSwitches.TryGetValue(id, out var app)) return app.Get();
        if (_editor is not { } e) return null;
        return id switch
        {
            "Headphones" => e.HasAutoEq ? e.AutoEqEnabled : null,
            "Bass" => !e.BassOff,
            "Exciter" => e.ExciterEnabled,
            "Dialogue" => e.DialogueAllowed ? e.DialogueEnabled : null,
            "Haptic" => e.HapticEnabled,
            "Surround" => _bridge ? null : !e.SpaceOff,
            "Level" => !e.LevelNormal,
            "Loudness" => e.LoudnessEnabled,
            _ => null,
        };
    }

    internal void Set(string id, bool on)
    {
        if (AppSwitches.TryGetValue(id, out var app)) { app.Set(on); return; }
        if (_editor is not { } e) return;
        switch (id)
        {
            case "Headphones": e.AutoEqEnabled = on; break;
            case "Bass": if (!on) e.BassOff = true; else if (_harmonics) e.BassHarmonics = true; else e.BassBoost = true; break;
            case "Exciter": e.ExciterEnabled = on; break;
            case "Dialogue": e.DialogueEnabled = on; break;
            case "Haptic": e.HapticEnabled = on; break;
            case "Surround": if (!on) e.SpaceOff = true; else if (_crossfeed) e.SpaceCrossfeed = true; else e.Space3D = true; break;
            case "Level": if (!on) e.LevelNormal = true; else if (_boost) e.LevelBoost = true; else e.LevelNight = true; break;
            case "Loudness": e.LoudnessEnabled = on; break;
        }
    }

    // ───────────── Filling and following the profile ─────────────

    /// <summary>The cards by zone, in the order of the index.</summary>
    internal void Fill(IReadOnlyList<CardViewModel> cards, IEnumerable<IndexGroupViewModel> groups)
    {
        var open = Tiles.Where(t => t.IsOpen).Select(t => t.Card.Id).ToHashSet();
        _cards = cards;
        Zones.Clear();
        foreach (var g in groups)
        {
            var zone = new ZoneViewModel(g);
            foreach (var item in g.Items.Where(i => !Apart.Contains(i.Card.Id)))
                zone.Tiles.Add(new TileViewModel(this, item) { IsOpen = open.Contains(item.Card.Id) });
            Zones.Add(zone);
        }
        SoundZones = Zones.Where(z => z.Number > 0).ToList();
        foreach (var n in new[] { nameof(SoundZones), nameof(Tools) }) OnPropertyChanged(n);
        Refresh();
        Notify();
    }

    internal void Describe(ProfileEditorViewModel? editor, Profile? profile, bool bridge)
    {
        bool other = editor?.Id != _editor?.Id;
        (_editor, _bridge, _profile) = (editor, bridge, profile);
        if (editor is not null)
        {
            if (other) (_harmonics, _boost, _crossfeed) = (editor.VirtualBassAmount > 0 && editor.BassHarmonics, editor.LevelBoost, editor.SpaceCrossfeed);
            if (!editor.BassOff) _harmonics = editor.BassHarmonics;
            if (!editor.LevelNormal) _boost = editor.LevelBoost;
            if (!editor.SpaceOff) _crossfeed = editor.SpaceCrossfeed;
        }
        // Another profile: folded again, except the headphones while there are none chosen (the first thing to do).
        if (other) foreach (var t in Tiles) t.IsOpen = t.Card.Id == "Headphones" && editor is { HasAutoEq: false };
        Refresh();
        Notify();
    }

    private Profile? _profile;

    /// <summary>A card was shown or hidden, or something changed in the profile or in the app's switches.</summary>
    internal void Refresh()
    {
        foreach (var t in Tiles)
        {
            var id = t.Card.Id;
            bool? on = Get(id);
            t.CanSwitch = on is not null;
            t.IsOn = on ?? (t.Item.IsActive == true || (id == "Surround" && _bridge));
            // Without a switch it could fold while being dragged through zero: once open it stays.
            if (t is { CanSwitch: false, IsOn: true }) t.IsOpen = true;
            // No headphones chosen yet: the search is always there.
            if (id == "Headphones" && on is null) t.IsOpen = true;
            t.State = id switch
            {
                "ParametricEq" when _profile is { CustomFilters.Count: > 0 and var n } => n == 1 ? Loc.T("SummaryBandOne") : Loc.F("SummaryBands", n),
                _ when t.Item.State.Length > 0 => t.Item.State,
                "Headphones" => Loc.T("ChainNoCorrection"),
                "Balance" when _editor is not null => _editor.BalanceText,
                _ when on == false => Loc.T("SpaceOffLabel"),
                _ => "",
            };
            t.Graphic = _profile is { } p && t.Card.Scope == CardScope.Profile && id != "Lab" ? new TileGraphic(id, p, t.IsOn, _bridge) : null;
            t.Card.Graphic = DrawInCards && id is not ("Haptic" or "ParametricEq") && !(id == "Headphones" && _profile is { } q && Controls.TileGraph.Empty(q)) ? t.Graphic : null; // the vibration has a bigger one of its own
        }
        foreach (var z in Zones) z.Update();
        OnPropertyChanged(nameof(ShowsQuick));
        UpdateOpenCards();
        NotifyQuick();
    }
}

/// <summary>One of the four zones of the sound, or the tools (number 0).</summary>
public sealed partial class ZoneViewModel(IndexGroupViewModel group) : ObservableObject
{
    public int Number => group.Number;
    public string NumberText => Number > 0 ? $"{Number} " : "";
    public string Title => group.PlainTitle;
    public ObservableCollection<TileViewModel> Tiles { get; } = [];
    /// <summary>Cards by zone: those shown whole (on, or opened to look), and the line with the others.</summary>
    public ObservableCollection<CardViewModel> Open { get; } = [];
    public ObservableCollection<TileViewModel> Folded { get; } = [];
    [ObservableProperty] private bool _hasShown = true;
    [ObservableProperty] private bool _hasFolded;

    internal void OnLanguage() => OnPropertyChanged(nameof(Title));

    internal void Update()
    {
        var shown = Tiles.Where(t => t.Card.IsShown).ToList();
        HasShown = shown.Count > 0;
        Match(Open, shown.Where(t => t.IsOn || t.IsOpen || t.Card.Customizing).Select(t => t.Card).ToList());
        Match(Folded, shown.Where(t => !t.IsOn && !t.Card.Customizing && t is not { Card.Id: "Headphones", CanSwitch: false }).ToList());
        HasFolded = Folded.Count > 0;
        // A card alone in its zone takes the whole width.
        foreach (var c in Open) c.WideInZone = Open.Count == 1;
    }

    /// <summary>Only what changed is added or taken out: a card being used is not built again.</summary>
    internal static void Match<T>(ObservableCollection<T> list, IReadOnlyList<T> wanted) where T : class
    {
        for (int i = list.Count - 1; i >= 0; i--) if (!wanted.Contains(list[i])) list.RemoveAt(i);
        for (int i = 0; i < wanted.Count; i++) if (i >= list.Count || !ReferenceEquals(list[i], wanted[i])) list.Insert(i, wanted[i]);
    }
}

/// <summary>A function in the graphic layouts.</summary>
public sealed partial class TileViewModel(PanelViewModel panel, IndexItemViewModel item) : ObservableObject
{
    public IndexItemViewModel Item => item;
    public CardViewModel Card => item.Card;
    /// <summary>Shorter than the card's title where that would not fit in a tile.</summary>
    public string Name => Card.Id switch { "ParametricEq" => Loc.T("TileEq"), "Loudness" => Loc.T("TileLoudness"), _ => Card.Title };
    internal void OnLanguage() => OnPropertyChanged(nameof(Name));
    [ObservableProperty] private string _state = "";
    [ObservableProperty] private bool _isOn;
    [ObservableProperty] private bool _canSwitch;
    [ObservableProperty] private TileGraphic? _graphic;
    /// <summary>Cards by zone: opened to look at it although it is off.</summary>
    [ObservableProperty] private bool _isOpen;

    partial void OnIsOpenChanged(bool value) => panel.Refresh();
    partial void OnIsOnChanged(bool value) => OnPropertyChanged(nameof(Switch));

    /// <summary>The function's own switch.</summary>
    public bool Switch { get => IsOn; set { if (value != IsOn) panel.Set(Card.Id, value); } }

    // Only ever switched on: a radio button being unchecked must not choose anything.
    public bool IsSelected { get => panel.Current == this; set { if (value) panel.Choose(Card.Id); } }
    internal void OnSelection() => OnPropertyChanged(nameof(IsSelected));
}
