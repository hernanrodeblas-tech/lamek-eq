using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using LamekEQ.App.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.AutoEq;
using LamekEQ.Core.Dsp;
using LamekEQ.Core.Profiles;
using LamekEQ.Core.Squig;

namespace LamekEQ.App.ViewModels;

/// <summary>A filter type with a translated, live-updating name (for the band type combo box).</summary>
public sealed class FilterTypeOption : ObservableObject
{
    private readonly string _key;

    public FilterTypeOption(FilterType type, string key)
    {
        Type = type;
        _key = key;
        Loc.Instance.LanguageChanged += () => OnPropertyChanged(nameof(Name));
    }

    public FilterType Type { get; }
    public string Name => Loc.T(_key);
    public override string ToString() => Name;
}

/// <summary>One editable parametric band.</summary>
public sealed partial class BandViewModel : ObservableObject
{
    public static IReadOnlyList<FilterTypeOption> Types { get; } =
    [
        new(FilterType.Peak, "Peak"),
        new(FilterType.LowShelf, "LowShelf"),
        new(FilterType.HighShelf, "HighShelf"),
    ];

    [ObservableProperty] private FilterType _type;
    [ObservableProperty] private double _frequencyHz;
    [ObservableProperty] private double _gainDb;
    [ObservableProperty] private double _q;
    [ObservableProperty] private bool _enabled;

    public BandViewModel(EqFilter f)
    {
        _type = f.Type;
        _frequencyHz = f.FrequencyHz;
        _gainDb = f.GainDb;
        _q = f.Q;
        _enabled = f.Enabled;
    }

    partial void OnFrequencyHzChanged(double value) { if (value is < 20 or > 20000) FrequencyHz = Math.Clamp(value, 20, 20000); }
    partial void OnGainDbChanged(double value) { if (value is < -24 or > 24) GainDb = Math.Clamp(value, -24, 24); }
    partial void OnQChanged(double value) { if (value is < 0.1 or > 20) Q = Math.Clamp(value, 0.1, 20); }

    public EqFilter ToFilter() => new(Type, FrequencyHz, GainDb, Q, Enabled);
}

/// <summary>Edits one <see cref="Profile"/>; raises <see cref="Changed"/> on every user change.</summary>
public sealed partial class ProfileEditorViewModel : ObservableObject
{
    private readonly AutoEqClient _client;
    private readonly SquigClient _squig;
    private SquigEntry? _lastSquigEntry;
    private FrequencyResponse? _measurement, _measurementTarget, _measurementLeft, _measurementRight;
    private CancellationTokenSource? _measureCts;
    private IReadOnlyList<SquigEntry> _otherMeasurements = [];
    private readonly string _id;
    private readonly bool _hasDefaultName;
    private CancellationTokenSource? _searchCts;
    private bool _loading = true;

    public event Action? Changed;

    public ObservableCollection<BandViewModel> Bands { get; } = [];
    /// <summary>AutoEqEntry or SquigEntry items (both expose Name and Description).</summary>
    public ObservableCollection<object> SearchResults { get; } = [];
    public IReadOnlyList<SquigTarget> Targets => SquigClient.Targets;

    [ObservableProperty] private string _name;
    [ObservableProperty] private bool _enabled;
    [ObservableProperty] private AutoEqSelection? _autoEq;
    [ObservableProperty] private bool _autoEqEnabled;
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private string? _searchStatus;
    [ObservableProperty] private bool _isSearching;
    /// <summary>Search squig.link measurements instead of AutoEQ results.</summary>
    [ObservableProperty] private bool _useSquig;
    [ObservableProperty] private SquigTarget _selectedTarget = SquigClient.Targets[0];

    [ObservableProperty] private SoundMode _mode;
    public IReadOnlyList<ModeOption> Modes { get; } = SoundModes.All.Select(m => new ModeOption(m)).ToList();
    public string ModeDescription => Loc.T("Mode" + Mode + "Desc");

    [ObservableProperty] private bool _bassEnabled;
    [ObservableProperty] private double _bassGainDb;
    [ObservableProperty] private double _bassFrequencyHz;
    [ObservableProperty] private bool _bassDynamic;

    [ObservableProperty] private bool _virtualBassEnabled;
    [ObservableProperty] private double _virtualBassAmount;
    [ObservableProperty] private double _virtualBassFrequencyHz;

    [ObservableProperty] private bool _exciterEnabled;
    [ObservableProperty] private double _exciterAmount;
    [ObservableProperty] private double _exciterFrequencyHz;
    [ObservableProperty] private bool _hapticEnabled;
    [ObservableProperty] private double _hapticAmount;
    [ObservableProperty] private double _hapticFrequencyHz;
    [ObservableProperty] private double _hapticLowHz;
    [ObservableProperty] private double _hapticHighHz;
    [ObservableProperty] private double _hapticSynth;
    [ObservableProperty] private double _hapticPunch;
    [ObservableProperty] private bool _hapticFollowMode;

    /// <summary>"From 30 to 80 Hz · peak at 50 Hz", under the range graph.</summary>
    public string HapticRangeText => Loc.F("HapticRangeText", HapticLowHz, HapticHighHz, HapticFrequencyHz);

    /// <summary>Asks the window to open the vibration test for this profile's device.</summary>
    public event Action? HapticTestRequested;

    [RelayCommand]
    private void OpenHapticTest() => HapticTestRequested?.Invoke();
    [ObservableProperty] private bool _dialogueEnabled;
    [ObservableProperty] private double _dialogueAmount;

    [ObservableProperty] private bool _surroundEnabled;
    [ObservableProperty] private bool _upmix51;
    [ObservableProperty] private bool _upmix71;
    [ObservableProperty] private RoomPreset _roomType;
    public bool RoomStudio { get => RoomType == RoomPreset.Studio; set { if (value) RoomType = RoomPreset.Studio; } }
    public bool RoomLiving { get => RoomType == RoomPreset.Living; set { if (value) RoomType = RoomPreset.Living; } }
    public bool RoomCinema { get => RoomType == RoomPreset.Cinema; set { if (value) RoomType = RoomPreset.Cinema; } }

    // Virtual speaker layout selector (Stereo | 5.1 | 7.1) over Upmix51 / Upmix71.
    public bool LayoutStereo { get => !Upmix51; set { if (value) { Upmix51 = false; Upmix71 = false; } } }
    public bool Layout51 { get => Upmix51 && !Upmix71; set { if (value) { Upmix71 = false; Upmix51 = true; } } }
    public bool Layout71 { get => Upmix51 && Upmix71; set { if (value) { Upmix71 = true; Upmix51 = true; } } }
    private void NotifyLayout()
    {
        OnPropertyChanged(nameof(LayoutStereo));
        OnPropertyChanged(nameof(Layout51));
        OnPropertyChanged(nameof(Layout71));
    }
    [ObservableProperty] private double _width;
    [ObservableProperty] private double _room;
    [ObservableProperty] private double _centerLevel;
    [ObservableProperty] private double _surroundLevel;
    /// <summary>Measured HRTF for the 3D (SOFA file in the settings folder), or null for the spherical head model.</summary>
    [ObservableProperty] private string? _hrtfFile;
    [ObservableProperty] private string? _hrtfName;
    [ObservableProperty] private string? _hrtfError;
    /// <summary>A SOFA file is being read (large ones take up to a minute).</summary>
    [ObservableProperty] private bool _hrtfImporting;
    public bool HasHrtf => HrtfFile is not null;
    public string HrtfText => HrtfFile == SofaHrtf.BuiltInKu100 ? Loc.T("HrtfKu100Desc") : HrtfName ?? Loc.T("HrtfModel");

    // Head selector: the spherical model or the built-in KU 100; an imported SOFA file leaves both unticked.
    public bool HeadModel { get => HrtfFile is null; set { if (value) UseHeadModel(); } }
    public bool HeadKu100
    {
        get => HrtfFile == SofaHrtf.BuiltInKu100;
        set
        {
            if (!value || HeadKu100) return;
            _loading = true;
            HrtfName = "KU 100 (SADIE II D1)";
            _loading = false;
            HrtfFile = SofaHrtf.BuiltInKu100;
            HrtfError = null;
            if (!SurroundEnabled) SurroundEnabled = true;
        }
    }
    public bool HasCustomHrtf => HrtfFile is not null && !HeadKu100;
    /// <summary>A HeSuVi file is the head: it brings its own speakers and room, so width and room are hidden.</summary>
    public bool IsHesuvi => HesuviHrir.IsHesuviPath(HrtfFile);

    /// <summary>Equalizer APO's config folder (set by the main window): where an installed HeSuVi keeps its HRIR files.</summary>
    public static string? ApoConfigFolder { get; set; }

    /// <summary>The HRIR files of an installed HeSuVi, to pick from a list instead of browsing for them.</summary>
    public IReadOnlyList<HesuviChoice> InstalledHesuvi { get; private set; } = FindInstalledHesuvi();

    private static IReadOnlyList<HesuviChoice> FindInstalledHesuvi() =>
        HesuviHrir.FindInstalled(ApoConfigFolder).Select(f => new HesuviChoice(f.Name, f.Path)).ToList();

    /// <summary>"HeSuVi" was picked and there is no file of its kind yet: what it is, and where to get it.</summary>
    [ObservableProperty] private bool _hesuviHelp;
    public bool ShowStageAndRoom => !IsHesuvi;

    /// <summary>
    /// Real 7.1 plays on these headphones: the bridge always does the 3D with these head, width and room settings, so the
    /// off/crossfeed/3D choice does not count and is hidden (set by the main window).
    /// </summary>
    [ObservableProperty] private bool _bridgeActive;
    partial void OnBridgeActiveChanged(bool value) => NotifySpaceViews();
    public bool ShowSpaceChoice => !BridgeActive;
    public bool ShowSpaceOffDesc => SpaceOff && !BridgeActive;
    public bool ShowCrossfeed => SpaceCrossfeed && !BridgeActive;
    public bool Show3DOptions => Space3D || BridgeActive;
    private void NotifySpaceViews()
    {
        OnPropertyChanged(nameof(ShowSpaceChoice));
        OnPropertyChanged(nameof(ShowSpaceOffDesc));
        OnPropertyChanged(nameof(ShowCrossfeed));
        OnPropertyChanged(nameof(Show3DOptions));
    }

    // Space: one choice only (off, crossfeed or 3D), so the two stereo-image effects can never overlap.
    public bool SpaceOff { get => !CrossfeedEnabled && !SurroundEnabled; set { if (value) { CrossfeedEnabled = false; SurroundEnabled = false; } } }
    public bool SpaceCrossfeed { get => CrossfeedEnabled; set { if (value) CrossfeedEnabled = true; } }
    public bool Space3D { get => SurroundEnabled; set { if (value) SurroundEnabled = true; } }
    private void NotifySpace()
    {
        OnPropertyChanged(nameof(SpaceOff));
        OnPropertyChanged(nameof(SpaceCrossfeed));
        OnPropertyChanged(nameof(Space3D));
        NotifySpaceViews();
    }
    /// <summary>Left/right balance in dB (positive turns the left channel down).</summary>
    [ObservableProperty] private double _balanceDb;

    [ObservableProperty] private bool _crossfeedEnabled;
    [ObservableProperty] private double _crossfeedStrength;
    public string CrossfeedText => Loc.F("CrossfeedValue", Crossfeed.FeedDb(CrossfeedStrength));

    [ObservableProperty] private bool _loudnessEnabled;
    [ObservableProperty] private double _loudnessReferenceDb;
    [ObservableProperty] private double _loudnessAmount;
    private readonly Func<int?> _currentVolumeDb;

    [ObservableProperty] private bool _boostEnabled;
    [ObservableProperty] private double _boostGainDb;
    [ObservableProperty] private bool _nightEnabled;
    [ObservableProperty] private double _nightAmount;
    /// <summary>Set by the main view model when boost or night mode is on but the DSP plugin is not installed.</summary>
    [ObservableProperty] private bool _pluginMissing;
    /// <summary>Dynamic bass is chosen but the plugin is missing (the fixed shelf is used instead).</summary>
    public bool BassPluginMissing => PluginMissing && BassDynamic;
    public string BalanceText
    {
        get
        {
            if (Math.Abs(BalanceDb) < 0.05) return Loc.T("Centre");
            return Loc.F("BalanceValue", Math.Min(0, -BalanceDb), Math.Min(0, BalanceDb));
        }
    }
    public bool IsPerEar => AutoEq is { IsPerEar: true };
    /// <summary>Two-way for the switch: changing it refits the measurement per ear or for both ears.</summary>
    public bool PerEarEnabled
    {
        get => IsPerEar;
        set { if (value != IsPerEar) _ = TogglePerEarAsync(); }
    }
    /// <summary>Only while the correction is on: with it switched off, per-ear has nothing to act on and is hidden.</summary>
    public bool CanPerEar => AutoEqEnabled && AutoEq is { IsSquig: true, IsAveraged: false };

    [ObservableProperty] private IReadOnlyList<Point> _totalCurve = [];
    [ObservableProperty] private IReadOnlyList<Point> _autoEqCurve = [];
    /// <summary>Measured response, target and result with this profile's EQ (empty when there is no measurement).</summary>
    [ObservableProperty] private IReadOnlyList<GraphSeries> _measurementSeries = [];
    [ObservableProperty] private bool _hasMeasurement;
    [ObservableProperty] private string? _measurementInfo;
    [ObservableProperty] private int _otherMeasurementCount;

    // ───────────── The listener's own fit (hearing test, card "Lab") ─────────────

    [ObservableProperty] private Core.Lab.HearingFit? _hearingFit;
    [ObservableProperty] private bool _fitEnabled = true;
    /// <summary>0..1 share of the calculated compensation.</summary>
    [ObservableProperty] private double _fitStrength = Core.Lab.HearingFit.DefaultStrength;

    public bool HasFit => HearingFit is not null;
    public string FitText => HearingFit is { } f ? Loc.F("FitTaken", f.Taken.ToString("d", System.Globalization.CultureInfo.CurrentCulture)) : "";
    /// <summary>The headphone correction changed since the test, so the fit describes another sound.</summary>
    public bool FitOutdated => HearingFit is { } f && f.Correction != CorrectionName;
    public string? CorrectionName => AutoEq is { } a && AutoEqEnabled ? $"{a.Name}|{a.Source}|{a.Target}|{a.Like?.Name}|{(a.IsPerEar ? "each ear" : "both")}" : null;

    partial void OnFitStrengthChanged(double value)
    {
        if (!_loading && HearingFit is { } f) HearingFit = f.WithStrength(Math.Round(value, 2));
    }

    [RelayCommand]
    private void RemoveFit() => HearingFit = null;

    /// <summary>Takes a test's result into this profile.</summary>
    public void UseFit(Core.Lab.HearingFit fit)
    {
        _loading = true; // one change for the three values
        FitEnabled = true;
        FitStrength = fit.Strength;
        _loading = false;
        HearingFit = fit;
    }

    public bool HasAutoEq => AutoEq is not null;
    public string AutoEqTitle => AutoEq?.Name ?? "";
    public string AutoEqSubtitle => AutoEq switch
    {
        null => "",
        { IsSquig: true, IsAveraged: true } a => Loc.F("SquigAvgSubtitle", a.Averaged!.Count, string.Join(", ", a.Averaged.Select(m => m.SiteName)), AimText(a), a.Filters.Count, a.ErrorBeforeDb ?? 0, a.ErrorAfterDb ?? 0),
        { IsSquig: true } a => Loc.F("SquigSubtitle", a.Source, AimText(a), a.Filters.Count, a.ErrorBeforeDb ?? 0, a.ErrorAfterDb ?? 0),
        var a => Loc.F("AutoEqSubtitle", a.Source, a.Filters.Count),
    };
    public bool CanOpenMeasurement => AutoEq is { IsSquig: true, DatabaseUrl: not null };
    public string SourceDescription => Loc.T(UseSquig ? "SquigDesc" : "AutoEqDesc");
    public string SearchPlaceholder => UseSquig ? "KZ Castor Pro 2, Moondrop Aria…" : Loc.T("AutoEqPlaceholder");
    public bool CanAverage => AutoEq is { IsSquig: true } a && (a.IsAveraged || OtherMeasurementCount > 0);
    public string AverageButtonText => AutoEq is { IsAveraged: true } ? Loc.T("UseSingle") : Loc.F("AverageWith", OtherMeasurementCount);

    /// <param name="hasDefaultName">The profile still has an automatic name, so choosing headphones renames it.</param>
    /// <param name="currentVolumeDb">Reads the Windows volume of the profile's device, in dB (for the loudness reference).</param>
    public ProfileEditorViewModel(Profile p, AutoEqClient autoEq, SquigClient squig, bool hasDefaultName, Func<int?>? currentVolumeDb = null)
    {
        _currentVolumeDb = currentVolumeDb ?? (() => null);
        _client = autoEq;
        _squig = squig;
        _id = p.Id;
        _hasDefaultName = hasDefaultName;
        _name = p.Name;
        _mode = p.Mode;
        foreach (var m in Modes) m.IsSelected = m.Mode == p.Mode;
        Enabled = p.Enabled;
        AutoEq = p.AutoEq;
        AutoEqEnabled = p.AutoEq?.Enabled ?? true;
        LoadTaste(p.Taste);
        _useLike = p.AutoEq?.Like is not null;
        HearingFit = p.HearingFit;
        FitEnabled = p.HearingFit?.Enabled ?? true;
        FitStrength = p.HearingFit?.Strength ?? Core.Lab.HearingFit.DefaultStrength;
        if (p.AutoEq is { IsSquig: true } sq)
        {
            _useSquig = true;
            _selectedTarget = SquigClient.Targets.FirstOrDefault(t => t.Name == sq.Target) ?? SquigClient.DefaultTarget(sq.DatabaseType ?? "IEMs");
        }
        BassEnabled = p.Bass.Enabled;
        BassGainDb = p.Bass.GainDb;
        BassFrequencyHz = p.Bass.FrequencyHz;
        BassDynamic = p.Bass.Dynamic;
        VirtualBassEnabled = p.VirtualBass.Enabled;
        VirtualBassAmount = p.VirtualBass.Amount;
        VirtualBassFrequencyHz = p.VirtualBass.FrequencyHz;
        ExciterEnabled = p.Exciter.Enabled;
        ExciterAmount = p.Exciter.Amount;
        ExciterFrequencyHz = p.Exciter.FrequencyHz;
        HapticEnabled = p.Haptic.Enabled;
        HapticAmount = p.Haptic.Amount;
        HapticFrequencyHz = p.Haptic.FrequencyHz;
        HapticLowHz = p.Haptic.LowHz;
        HapticHighHz = p.Haptic.HighHz;
        HapticSynth = p.Haptic.Synth;
        HapticPunch = p.Haptic.Punch;
        HapticFollowMode = p.Haptic.FollowMode;
        DialogueEnabled = p.Dialogue.Enabled;
        DialogueAmount = p.Dialogue.Amount;
        SurroundEnabled = p.Surround.Enabled;
        Upmix51 = p.Surround.Upmix51;
        Upmix71 = p.Surround.Upmix71;
        RoomType = p.Surround.RoomType;
        Width = p.Surround.Width;
        Room = p.Surround.Room;
        CenterLevel = p.Surround.CenterLevel;
        BalanceDb = p.BalanceDb;
        SurroundLevel = p.Surround.SurroundLevel;
        HrtfFile = p.Surround.HrtfFile;
        HrtfName = p.Surround.HrtfName;
        CrossfeedEnabled = p.Crossfeed.Enabled;
        CrossfeedStrength = p.Crossfeed.Strength;
        LoudnessEnabled = p.Loudness.Enabled;
        LoudnessReferenceDb = p.Loudness.ReferenceDb;
        LoudnessAmount = p.Loudness.Amount;
        BoostEnabled = p.Boost.Enabled;
        BoostGainDb = p.Boost.GainDb;
        NightEnabled = p.Night.Enabled;
        NightAmount = p.Night.Amount;
        foreach (var f in p.CustomFilters) AddBand(new BandViewModel(f));
        _loading = false;
        UpdateCurves();
        Loc.Instance.LanguageChanged += OnLanguageChanged;
        ThemeManager.Changed += UpdateMeasurementSeries;
        _ = LoadMeasurementAsync();
    }

    private void OnLanguageChanged()
    {
        OnPropertyChanged(nameof(FitText));
        OnPropertyChanged(nameof(TasteText));
        OnPropertyChanged(nameof(LikeText));
        NotifyOrder();
        OnPropertyChanged(nameof(AutoEqSubtitle));
        OnPropertyChanged(nameof(HrtfText));
        OnPropertyChanged(nameof(SourceDescription));
        OnPropertyChanged(nameof(SearchPlaceholder));
        OnPropertyChanged(nameof(ModeDescription));
        OnPropertyChanged(nameof(AverageButtonText));
        UpdateMeasurementSeries();
        SearchStatus = null;
    }

    /// <summary>Stops listening to app-wide events (the editor is replaced when another profile is shown).</summary>
    public void Detach()
    {
        Loc.Instance.LanguageChanged -= OnLanguageChanged;
        ThemeManager.Changed -= UpdateMeasurementSeries;
    }

    public Profile ToProfile() => new()
    {
        Id = _id,
        Name = string.IsNullOrWhiteSpace(Name) ? Loc.F("DefaultProfileName", 1) : Name.Trim(),
        Mode = Mode,
        Taste = ToTaste(),
        Enabled = Enabled,
        AutoEq = AutoEq is null ? null : AutoEq with { Enabled = AutoEqEnabled },
        HearingFit = HearingFit is null ? null : HearingFit with { Enabled = FitEnabled },
        CustomFilters = Bands.Select(b => b.ToFilter()).ToList(),
        Bass = new BassSettings { Enabled = BassEnabled, GainDb = Math.Round(BassGainDb, 1), FrequencyHz = Math.Round(BassFrequencyHz), Dynamic = BassDynamic },
        VirtualBass = new VirtualBassSettings { Enabled = VirtualBassEnabled, Amount = Math.Round(VirtualBassAmount, 2), FrequencyHz = Math.Round(VirtualBassFrequencyHz) },
        Exciter = new ExciterSettings { Enabled = ExciterEnabled, Amount = Math.Round(ExciterAmount, 2), FrequencyHz = Math.Round(ExciterFrequencyHz / 100) * 100 },
        Haptic = new HapticSettings
        {
            Enabled = HapticEnabled, Amount = Math.Round(HapticAmount, 2), FrequencyHz = Math.Round(HapticFrequencyHz),
            LowHz = Math.Round(HapticLowHz), HighHz = Math.Round(HapticHighHz),
            Synth = Math.Round(HapticSynth, 2), Punch = Math.Round(HapticPunch, 2), FollowMode = HapticFollowMode,
        },
        Dialogue = new DialogueSettings { Enabled = DialogueEnabled, Amount = Math.Round(DialogueAmount, 2) },
        BalanceDb = Math.Round(BalanceDb, 1),
        Surround = new SurroundSettings
        {
            Enabled = SurroundEnabled,
            Upmix51 = Upmix51,
            Upmix71 = Upmix71,
            RoomType = RoomType,
            Width = Math.Round(Width, 2),
            Room = Math.Round(Room, 2),
            CenterLevel = Math.Round(CenterLevel, 2),
            SurroundLevel = Math.Round(SurroundLevel, 2),
            HrtfFile = HrtfFile,
            HrtfName = HrtfName,
        },
        Crossfeed = new CrossfeedSettings { Enabled = CrossfeedEnabled, Strength = Math.Round(CrossfeedStrength, 2) },
        Loudness = new LoudnessSettings { Enabled = LoudnessEnabled, ReferenceDb = (int)Math.Round(LoudnessReferenceDb), Amount = Math.Round(LoudnessAmount, 2) },
        Boost = new VolumeBoostSettings { Enabled = BoostEnabled, GainDb = Math.Round(BoostGainDb, 1) },
        Night = new NightModeSettings { Enabled = NightEnabled, Amount = Math.Round(NightAmount, 2) },
    };

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName is { } derived && Derived.Contains(derived)) return;
        switch (e.PropertyName)
        {
            case nameof(SearchText):
                _ = SearchAsync(SearchText);
                return;
            case nameof(HearingFit):
                OnPropertyChanged(nameof(HasFit));
                OnPropertyChanged(nameof(FitText));
                OnPropertyChanged(nameof(FitOutdated));
                break;
            case nameof(AutoEqEnabled):
                OnPropertyChanged(nameof(CanPerEar));
                OnPropertyChanged(nameof(FitOutdated));
                break;
            case nameof(AutoEq):
                OnPropertyChanged(nameof(CanImitate));
                OnPropertyChanged(nameof(HasLike));
                OnPropertyChanged(nameof(LikeText));
                OnPropertyChanged(nameof(FitOutdated));
                OnPropertyChanged(nameof(HasAutoEq));
                OnPropertyChanged(nameof(AutoEqTitle));
                OnPropertyChanged(nameof(AutoEqSubtitle));
                OnPropertyChanged(nameof(CanOpenMeasurement));
                OnPropertyChanged(nameof(IsPerEar));
                OnPropertyChanged(nameof(PerEarEnabled));
                OnPropertyChanged(nameof(CanPerEar));
                OnPropertyChanged(nameof(CanAverage));
                OnPropertyChanged(nameof(AverageButtonText));
                _ = LoadMeasurementAsync();
                break;
            case nameof(HrtfFile) or nameof(HrtfName):
                HesuviHelp = false; // another head was chosen
                OnPropertyChanged(nameof(HasHrtf));
                OnPropertyChanged(nameof(HrtfText));
                OnPropertyChanged(nameof(HeadModel));
                OnPropertyChanged(nameof(HeadKu100));
                OnPropertyChanged(nameof(HasCustomHrtf));
                OnPropertyChanged(nameof(IsHesuvi));
                OnPropertyChanged(nameof(ShowStageAndRoom));
                NotifyHead();
                break;
            case nameof(Upmix51) or nameof(Upmix71):
                NotifyLayout();
                break;
            case nameof(RoomType):
                OnPropertyChanged(nameof(RoomStudio));
                OnPropertyChanged(nameof(RoomLiving));
                OnPropertyChanged(nameof(RoomCinema));
                break;
            case nameof(HapticFrequencyHz) or nameof(HapticLowHz) or nameof(HapticHighHz):
                OnPropertyChanged(nameof(HapticRangeText));
                break;
            case nameof(BalanceDb):
                OnPropertyChanged(nameof(BalanceText));
                break;
            case nameof(PluginMissing):
                OnPropertyChanged(nameof(BassPluginMissing));
                return;
            case nameof(BassDynamic):
                OnPropertyChanged(nameof(BassPluginMissing));
                break;
            case nameof(CrossfeedStrength):
                OnPropertyChanged(nameof(CrossfeedText));
                break;
            // One bass and one level at a time, whichever way it is switched on.
            case nameof(BassEnabled):
                if (!_loading && BassEnabled && VirtualBassEnabled) { _loading = true; VirtualBassEnabled = false; _loading = false; }
                NotifyBass();
                break;
            case nameof(VirtualBassEnabled):
                if (!_loading && VirtualBassEnabled && BassEnabled) { _loading = true; BassEnabled = false; _loading = false; }
                NotifyBass();
                break;
            case nameof(BoostEnabled):
                if (!_loading && BoostEnabled && NightEnabled) { _loading = true; NightEnabled = false; _loading = false; }
                NotifyLevel();
                break;
            case nameof(NightEnabled):
                if (!_loading && NightEnabled && BoostEnabled) { _loading = true; BoostEnabled = false; _loading = false; }
                NotifyLevel();
                break;
            case nameof(TasteTuned):
                OnPropertyChanged(nameof(TasteText));
                break;
            // Crossfeed and 3D both shape the stereo image: switching one on switches the other off.
            case nameof(CrossfeedEnabled):
                if (!_loading && CrossfeedEnabled && SurroundEnabled) { _loading = true; SurroundEnabled = false; _loading = false; }
                NotifySpace();
                break;
            case nameof(SurroundEnabled):
                if (!_loading && SurroundEnabled && CrossfeedEnabled) { _loading = true; CrossfeedEnabled = false; _loading = false; }
                NotifySpace();
                break;
            // The first time loudness is switched on, the current volume becomes the reference (flat where you listen now).
            case nameof(LoudnessEnabled):
                if (!_loading && LoudnessEnabled && LoudnessReferenceDb == 0 && _currentVolumeDb() is { } vol)
                { _loading = true; LoudnessReferenceDb = Math.Min(0, vol); _loading = false; }
                break;
            case nameof(Mode):
                foreach (var m in Modes) m.IsSelected = m.Mode == Mode;
                OnPropertyChanged(nameof(ModeDescription));
                OnPropertyChanged(nameof(IsTaste));
                break;
            case nameof(OtherMeasurementCount):
                OnPropertyChanged(nameof(CanAverage));
                OnPropertyChanged(nameof(AverageButtonText));
                return;
            case nameof(UseSquig):
                OnPropertyChanged(nameof(SourceDescription));
                OnPropertyChanged(nameof(SearchPlaceholder));
                SearchResults.Clear();
                _ = SearchAsync(SearchText);
                return;
            case nameof(SelectedTarget):
                // Re-fit the chosen squig.link measurement towards the new target.
                if (!_loading && !UseLike && AutoEq is { IsSquig: true } current)
                    _ = FitSquigAsync(CurrentEntries(current), SelectedTarget, current.IsPerEar);
                return;
            case nameof(SearchStatus) or nameof(IsSearching) or nameof(TotalCurve) or nameof(AutoEqCurve)
                or nameof(HasAutoEq) or nameof(AutoEqTitle) or nameof(AutoEqSubtitle) or nameof(CanOpenMeasurement)
                or nameof(SourceDescription) or nameof(SearchPlaceholder) or nameof(MeasurementSeries)
                or nameof(HasMeasurement) or nameof(MeasurementInfo) or nameof(CanAverage) or nameof(AverageButtonText) or nameof(ModeDescription)
                or nameof(BalanceText) or nameof(IsPerEar) or nameof(CanPerEar) or nameof(PerEarEnabled)
                or nameof(CrossfeedText) or nameof(BassPluginMissing) or nameof(HrtfError) or nameof(HasHrtf) or nameof(HrtfText) or nameof(HrtfImporting) or nameof(HesuviHelp) or nameof(HapticRangeText)
                or nameof(HeadModel) or nameof(HeadKu100) or nameof(HasCustomHrtf) or nameof(RoomStudio) or nameof(RoomLiving) or nameof(RoomCinema)
                or nameof(IsHesuvi) or nameof(ShowStageAndRoom) or nameof(SpaceOff) or nameof(SpaceCrossfeed) or nameof(Space3D)
                or nameof(HasFit) or nameof(FitText) or nameof(FitOutdated)
                or nameof(HeadSofa) or nameof(HeadHesuvi) or nameof(ImportedSofa) or nameof(HesuviChoices) or nameof(CurrentSofa) or nameof(CurrentHesuvi)
                or nameof(BridgeActive) or nameof(ShowSpaceChoice) or nameof(ShowSpaceOffDesc) or nameof(ShowCrossfeed) or nameof(Show3DOptions):
                return;
        }
        NotifyChanged();
    }

    private void NotifyChanged()
    {
        if (_loading) return;
        UpdateCurves();
        UpdateMeasurementSeries();
        Changed?.Invoke();
    }

    /// <summary>The squig.link measurement(s) behind the current correction.</summary>
    private IReadOnlyList<SquigEntry> CurrentEntries(AutoEqSelection s) =>
        s.Averaged is { Count: > 0 } list ? list.Select(SquigClient.FromRef).ToList() : [_lastSquigEntry ?? EntryOf(s)];

    /// <summary>Loads the measurement and target behind the current correction, for the measurement graph.</summary>
    private async Task LoadMeasurementAsync()
    {
        _measureCts?.Cancel();
        var cts = _measureCts = new CancellationTokenSource();
        var selection = AutoEq;
        try
        {
            if (selection is null)
            {
                _measurement = _measurementTarget = null;
                _measurementLeft = _measurementRight = null;
                OtherMeasurementCount = 0;
            }
            else if (selection.IsSquig)
            {
                var entries = CurrentEntries(selection);
                var target = SquigClient.Targets.FirstOrDefault(t => t.Name == selection.Target) ?? SquigClient.DefaultTarget(selection.DatabaseType ?? "IEMs");
                if (selection.IsPerEar && entries.Count == 1)
                    (_measurementLeft, _measurementRight) = await _squig.GetChannelsAsync(entries[0], cts.Token);
                else
                    _measurementLeft = _measurementRight = null;
                var m = await _squig.GetAverageMeasurementAsync(entries, cts.Token);
                var t = await AimAsync(target, selection.Like, cts.Token);
                if (cts.IsCancellationRequested) return;
                (_measurement, _measurementTarget) = (m, t);
                // How many other reviewers measured the same model (uses the cached index when there is one).
                var index = await _squig.GetIndexAsync(ct: cts.Token);
                if (cts.IsCancellationRequested) return;
                var primary = entries[0];
                var others = SquigClient.FindSameModel(index, primary)
                    .Where(o => entries.All(e => e.Database.Url != o.Database.Url)).ToList();
                _otherMeasurements = others;
                OtherMeasurementCount = selection.IsAveraged ? 0 : others.Count;
            }
            else
            {
                var (m, t) = await _client.GetMeasurementAsync(selection.Path, cts.Token);
                if (cts.IsCancellationRequested) return;
                (_measurement, _measurementTarget) = (m, t);
                OtherMeasurementCount = 0;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidDataException or OperationCanceledException)
        {
            if (cts.IsCancellationRequested) return;
            _measurement = _measurementTarget = null;
        }
        UpdateMeasurementSeries();
    }

    private static Color MeasuredColor => ThemeManager.Current.SubText;
    private static Color TargetColor => ThemeManager.WithAlpha(ThemeManager.Current.Text, 200);
    private static Color CorrectedColor => ThemeManager.Current.Accent;

    /// <summary>
    /// Measured response, target and measured + this profile's whole EQ, level-aligned in the midrange and
    /// centred on the target. Updated live while the user edits bands or bass.
    /// </summary>
    private void UpdateMeasurementSeries()
    {
        if (_measurement is null || _measurementTarget is null || AutoEq is null)
        {
            HasMeasurement = false;
            MeasurementSeries = [];
            MeasurementInfo = null;
            return;
        }
        var hz = ResponseCalculator.LogFrequencies(24);
        var t = _measurementTarget.Sample(hz);
        var m = _measurement.Sample(hz);
        var mid = Enumerable.Range(0, hz.Length).Where(i => hz[i] is >= 300 and <= 3000).ToArray();
        // One level for every curve (from the L/R average), so a per-ear level difference stays visible.
        double offset = mid.Average(i => m[i] - t[i]), tMean = mid.Average(i => t[i]);
        // Without the fit to the listener: it makes up for the ears, and against the target it would look like an error.
        var p = ToProfile() with { HearingFit = null };

        // Per-ear correction: one measured and one corrected curve per ear (the right one in lighter colours).
        var channels = p.AutoEq is { IsPerEar: true } && _measurementLeft is not null && _measurementRight is not null
            ? new (double[] M, Ear? Ear, double Alpha)[] { (_measurementLeft.Sample(hz), Ear.Left, 1), (_measurementRight.Sample(hz), Ear.Right, 0.55) }
            : [(m, null, 1)];

        var measuredSeries = new List<GraphSeries>();
        var correctedSeries = new List<GraphSeries>();
        var target = hz.Select((f, i) => new Point(f, t[i] - tMean)).ToArray();
        double before = 0, after = 0, wSum = 0;
        foreach (var (mc, ear, alpha) in channels)
        {
            var measured = new Point[hz.Length];
            var corrected = new Point[hz.Length];
            for (int i = 0; i < hz.Length; i++)
            {
                double eq = ear is { } e ? ResponseCalculator.EqDb(p, hz[i], e) : ResponseCalculator.EqDb(p, hz[i]);
                double mi = mc[i] - offset - tMean, ti = t[i] - tMean, ci = mi + eq;
                measured[i] = new Point(hz[i], mi);
                corrected[i] = new Point(hz[i], ci);
                double w = EqOptimizer.Weight(hz[i]);
                before += w * (mi - ti) * (mi - ti);
                after += w * (ci - ti) * (ci - ti);
                wSum += w;
            }
            measuredSeries.Add(new GraphSeries(measured, WithAlpha(MeasuredColor, alpha), 1.4));
            correctedSeries.Add(new GraphSeries(corrected, WithAlpha(CorrectedColor, alpha), alpha < 1 ? 1.8 : 2.2));
        }
        MeasurementSeries = [.. measuredSeries, new GraphSeries(target, TargetColor, 1.4, Dashed: true), .. correctedSeries];
        MeasurementInfo = Loc.F("DeviationInfo", Math.Sqrt(before / wSum), Math.Sqrt(after / wSum));
        HasMeasurement = true;
    }

    private static Color WithAlpha(Color c, double alpha) => Color.FromArgb((byte)(c.A * alpha), c.R, c.G, c.B);

    /// <summary>Averages the current squig.link measurement with the other reviewers' ones, or goes back to one.</summary>
    [RelayCommand]
    private async Task ToggleAverageAsync()
    {
        if (AutoEq is not { IsSquig: true } current) return;
        var entries = CurrentEntries(current);
        var target = SquigClient.Targets.FirstOrDefault(t => t.Name == current.Target) ?? SelectedTarget;
        await FitSquigAsync(current.IsAveraged ? [entries[0]] : [.. entries, .. _otherMeasurements], target, like: current.Like);
    }

    /// <summary>Switches between one correction for both ears and one per ear (single measurements only).</summary>
    [RelayCommand]
    private async Task TogglePerEarAsync()
    {
        if (AutoEq is not { IsSquig: true, IsAveraged: false } current) return;
        var target = SquigClient.Targets.FirstOrDefault(t => t.Name == current.Target) ?? SelectedTarget;
        await FitSquigAsync(CurrentEntries(current), target, !current.IsPerEar, current.Like);
    }

    [RelayCommand]
    private void CenterBalance() => BalanceDb = 0;

    /// <summary>Makes the current Windows volume the loudness reference.</summary>
    [RelayCommand]
    private void UseCurrentVolume()
    {
        if (_currentVolumeDb() is { } vol) LoudnessReferenceDb = Math.Min(0, vol);
    }

    private void UpdateCurves()
    {
        var p = ToProfile();
        UpdateOverlaps(p);
        var freqs = ResponseCalculator.LogFrequencies(12);
        // Ears with different filters: the curve in between.
        TotalCurve = freqs.Select(f => new Point(f, (p.ActiveFilters(Ear.Left).Sum(x => x.MagnitudeDb(f)) + p.ActiveFilters(Ear.Right).Sum(x => x.MagnitudeDb(f))) / 2)).ToList();
        AutoEqCurve = p.AutoEq is { Enabled: true } ae
            ? freqs.Select(f => new Point(f, ae.Filters.Where(x => x.Enabled).Sum(x => x.MagnitudeDb(f)))).ToList()
            : [];
    }

    private void AddBand(BandViewModel band)
    {
        band.PropertyChanged += (_, _) => NotifyChanged();
        Bands.Add(band);
    }

    [RelayCommand]
    private void AddCustomBand()
    {
        AddBand(new BandViewModel(new EqFilter(FilterType.Peak, 1000, 0, 1.0)));
        NotifyChanged();
    }

    [RelayCommand]
    private void RemoveBand(BandViewModel band)
    {
        Bands.Remove(band);
        NotifyChanged();
    }

    [RelayCommand]
    private void ResetBands()
    {
        Bands.Clear();
        NotifyChanged();
    }

    [RelayCommand]
    private void ClearAutoEq() => AutoEq = null;

    /// <summary>
    /// Imports a measured HRTF (SOFA file) for the 3D: checks that it can be read, copies it into the settings folder
    /// (so the profile keeps working if the original is moved) and switches the virtualiser to it.
    /// </summary>
    [RelayCommand]
    private async Task ImportHrtfAsync()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = Loc.T("HrtfFilter") + " (*.sofa)|*.sofa", Title = Loc.T("HrtfImport") };
        if (dialog.ShowDialog() != true) return;
        HrtfError = null;
        var source = dialog.FileName;
        try
        {
            HrtfImporting = true;
            // Reading a large SOFA file can take a minute: done once, then a compact copy (horizontal-plane directions only)
            // is kept in the settings folder and loads instantly.
            var name = System.IO.Path.GetFileNameWithoutExtension(source);
            var folder = System.IO.Path.Combine(SettingsStore.DefaultDirectory, "hrtf");
            var target = System.IO.Path.Combine(folder, name + SofaHrtf.CompactExtension);
            var hrtf = await Task.Run(() =>
            {
                var compact = SofaHrtf.Load(source).NearHorizontal();
                System.IO.Directory.CreateDirectory(folder);
                compact.SaveCompact(target);
                SofaHrtf.Evict(target);
                return compact;
            });
            _loading = true; // one change for both values
            HrtfFile = target;
            _loading = false;
            HrtfName = Loc.F("HrtfLoaded", name, hrtf.Measurements.Count);
            SurroundEnabled = true;
        }
        catch (Exception ex) when (ex is InvalidDataException or System.IO.IOException or UnauthorizedAccessException)
        {
            HrtfError = Loc.F("HrtfFailed", ex.Message);
        }
        finally { HrtfImporting = false; }
    }

    /// <summary>
    /// A HeSuVi HRIR file (7 or 14-channel WAV) as the 3D's speakers, head and room. It is checked, then copied into
    /// the settings folder (the original can be moved or deleted afterwards). Lamek EQ ships no such files.
    /// </summary>
    [RelayCommand]
    private async Task ImportHesuviAsync()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = Loc.T("HesuviFilter") + " (*.wav)|*.wav", Title = Loc.T("HesuviImport") };
        var installed = ApoConfigFolder is null ? null : System.IO.Path.Combine(ApoConfigFolder, "HeSuVi", "hrir");
        if (installed is not null && System.IO.Directory.Exists(installed)) dialog.InitialDirectory = installed;
        if (dialog.ShowDialog() != true) return;
        await UseHesuviAsync(dialog.FileName);
    }

    /// <summary>Checks a HeSuVi file and copies it into the settings folder, then uses it as the 3D's head.</summary>
    private async Task UseHesuviAsync(string source)
    {
        HrtfError = null;
        try
        {
            HrtfImporting = true;
            var name = System.IO.Path.GetFileNameWithoutExtension(source);
            var folder = System.IO.Path.Combine(SettingsStore.DefaultDirectory, "hrir");
            var target = System.IO.Path.Combine(folder, name + HesuviHrir.Extension);
            var hrir = await Task.Run(() =>
            {
                var loaded = HesuviHrir.Load(source); // throws on anything that is not a 7/14-channel HRIR
                System.IO.Directory.CreateDirectory(folder);
                if (!string.Equals(System.IO.Path.GetFullPath(source), System.IO.Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
                {
                    System.IO.File.Copy(source, target, overwrite: true);
                    System.IO.File.SetLastWriteTimeUtc(target, DateTime.UtcNow); // newest first in the list: import order, not the file's own date
                }
                HesuviHrir.Evict(target);
                return loaded;
            });
            _loading = true; // one change for both values
            HrtfFile = target;
            _loading = false;
            HrtfName = Loc.F("HesuviLoaded", name, hrir.ChannelCount, hrir.SampleRate / 1000.0);
            SurroundEnabled = true;
        }
        catch (Exception ex) when (ex is InvalidDataException or System.IO.IOException or UnauthorizedAccessException or EndOfStreamException)
        {
            HrtfError = Loc.F("HesuviFailed", ex.Message);
        }
        finally { HrtfImporting = false; }
    }


    // ───────────── Head of the 3D: one source at a time ─────────────
    // Model, KU 100, a SOFA file or a HeSuVi file: a single choice (they replace each other), with only the chosen one's
    // panel below, so it never looks as if several were applied together.

    public bool HeadSofa { get => HasCustomHrtf && !IsHesuvi; set { if (value && !HeadSofa) _ = ChooseSofaAsync(); } }
    public bool HeadHesuvi { get => IsHesuvi; set { if (value && !IsHesuvi) _ = ChooseHesuviAsync(); } }

    private static string SofaFolder => System.IO.Path.Combine(SettingsStore.DefaultDirectory, "hrtf");
    private static string HesuviFolder => System.IO.Path.Combine(SettingsStore.DefaultDirectory, "hrir");

    /// <summary>SOFA files imported before (their compact copies), newest first.</summary>
    public IReadOnlyList<HesuviChoice> ImportedSofa => Files(SofaFolder, "*" + SofaHrtf.CompactExtension);

    /// <summary>HeSuVi files imported before, then those of an installed HeSuVi not imported yet.</summary>
    public IReadOnlyList<HesuviChoice> HesuviChoices
    {
        get
        {
            var imported = Files(HesuviFolder, "*" + HesuviHrir.Extension);
            var names = new HashSet<string>(imported.Select(c => System.IO.Path.GetFileName(c.Path)), StringComparer.OrdinalIgnoreCase);
            return [.. imported, .. InstalledHesuvi.Where(c => !names.Contains(System.IO.Path.GetFileName(c.Path)))];
        }
    }

    public HesuviChoice? CurrentSofa
    {
        get => HeadSofa ? ImportedSofa.FirstOrDefault(c => SamePath(c.Path, HrtfFile)) : null;
        set { if (value is not null && !SamePath(value.Path, HrtfFile)) _ = UseSofaAsync(value.Path); }
    }

    public HesuviChoice? CurrentHesuvi
    {
        get => IsHesuvi ? HesuviChoices.FirstOrDefault(c => string.Equals(System.IO.Path.GetFileName(c.Path), System.IO.Path.GetFileName(HrtfFile), StringComparison.OrdinalIgnoreCase)) : null;
        set { if (value is not null && !SamePath(value.Path, HrtfFile)) _ = UseHesuviAsync(value.Path); }
    }

    private static bool SamePath(string? a, string? b) =>
        a is not null && b is not null && string.Equals(System.IO.Path.GetFullPath(a), System.IO.Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);

    private static IReadOnlyList<HesuviChoice> Files(string folder, string pattern)
    {
        try
        {
            return System.IO.Directory.Exists(folder)
                ? new System.IO.DirectoryInfo(folder).GetFiles(pattern).OrderByDescending(f => f.LastWriteTimeUtc)
                    .Select(f => new HesuviChoice(System.IO.Path.GetFileNameWithoutExtension(f.Name), f.FullName)).ToList()
                : [];
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException) { return []; }
    }

    private void NotifyHead()
    {
        OnPropertyChanged(nameof(HeadSofa));
        OnPropertyChanged(nameof(HeadHesuvi));
        OnPropertyChanged(nameof(ImportedSofa));
        OnPropertyChanged(nameof(HesuviChoices));
        OnPropertyChanged(nameof(CurrentSofa));
        OnPropertyChanged(nameof(CurrentHesuvi));
    }

    /// <summary>A head tried on the 3D stage becomes this profile's, with the 3D on.</summary>
    public void UseHead(string? file, string? name)
    {
        _loading = true; // one change for all of them
        HrtfName = name;
        CrossfeedEnabled = false;
        SurroundEnabled = true;
        _loading = false;
        HrtfError = null;
        if (HrtfFile == file) NotifyChanged(); else HrtfFile = file;
    }

    /// <summary>"SOFA" picked: the last imported file, or the file dialog if there is none (cancelled: nothing changes).</summary>
    private async Task ChooseSofaAsync()
    {
        if (ImportedSofa.FirstOrDefault() is { } last) await UseSofaAsync(last.Path);
        else await ImportHrtfAsync();
        NotifyHead();
        OnPropertyChanged(nameof(HeadModel));
        OnPropertyChanged(nameof(HeadKu100));
    }

    /// <summary>"HeSuVi" picked: the last imported or an installed file, or how to get them if there is none (the head stays).</summary>
    [RelayCommand]
    private async Task ChooseHesuviAsync()
    {
        InstalledHesuvi = FindInstalledHesuvi(); // it may have been installed with Lamek EQ open
        if (HesuviChoices.FirstOrDefault() is { } first) await UseHesuviAsync(first.Path);
        else HesuviHelp = true;
        NotifyHead();
        OnPropertyChanged(nameof(HeadModel));
        OnPropertyChanged(nameof(HeadKu100));
    }

    /// <summary>An already imported SOFA (compact copy in the settings folder) as the head.</summary>
    private async Task UseSofaAsync(string path)
    {
        HrtfError = null;
        try
        {
            HrtfImporting = true;
            var hrtf = await Task.Run(() => SofaHrtf.LoadCached(path));
            _loading = true; // one change for both values
            HrtfFile = path;
            _loading = false;
            HrtfName = Loc.F("HrtfLoaded", System.IO.Path.GetFileNameWithoutExtension(path), hrtf.Measurements.Count);
            SurroundEnabled = true;
        }
        catch (Exception ex) when (ex is InvalidDataException or System.IO.IOException or UnauthorizedAccessException or EndOfStreamException)
        {
            HrtfError = Loc.F("HrtfFailed", ex.Message);
        }
        finally { HrtfImporting = false; }
    }

    [RelayCommand]
    private void UseHeadModel()
    {
        _loading = true;
        HrtfName = null;
        _loading = false;
        HrtfFile = null;
        HrtfError = null;
    }

    /// <summary>Switches to a listening mode: its bass and 3D values replace the current ones (still editable).</summary>
    [RelayCommand]
    public void SelectMode(SoundMode mode) => Take(ToProfile().WithMode(mode));

    [RelayCommand]
    private async Task ChooseResultAsync(object result)
    {
        switch (result)
        {
            case AutoEqEntry ae: await ChooseAutoEqAsync(ae); break;
            case SquigEntry sq:
                // Keep the user's target when it suits this kind of measurement, otherwise use the usual one.
                var target = SelectedTarget.Types.Contains(sq.Database.Type) ? SelectedTarget : SquigClient.DefaultTarget(sq.Database.Type);
                await FitSquigAsync([sq], target, like: UseLike ? AutoEq?.Like : null); // still imitating, now from these
                break;
        }
    }

    private async Task ChooseAutoEqAsync(AutoEqEntry entry)
    {
        IsSearching = true;
        SearchStatus = Loc.F("Downloading", entry.Name);
        try
        {
            var eq = await _client.GetParametricEqAsync(entry);
            AutoEqEnabled = true;
            AutoEq = new AutoEqSelection { Name = entry.Name, Source = entry.Source, Path = entry.Path, Filters = [.. eq.Filters] };
            Chosen(entry.Name);
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidDataException or TaskCanceledException)
        {
            SearchStatus = Loc.F("DownloadFailed", ex.Message);
        }
        finally { IsSearching = false; }
    }

    /// <summary>
    /// Downloads squig.link measurement(s) and the target, and fits a parametric EQ between them. With several
    /// entries (other reviewers' measurements of the same model) the fit uses their normalized average.
    /// </summary>
    private async Task FitSquigAsync(IReadOnlyList<SquigEntry> entries, SquigTarget target, bool perEar = false, SoundsLike? like = null)
    {
        var entry = entries[0];
        // Refits rebuild entries from saved references, which only know the file name: keep the display name.
        var name = AutoEq is { IsSquig: true } prev && prev.Path == entry.File ? prev.Name : entry.Name;
        IsSearching = true;
        SearchStatus = Loc.F("Fitting", name, like?.Name ?? target.Name);
        try
        {
            var measurementTask = _squig.GetAverageMeasurementAsync(entries);
            var targetCurve = await AimAsync(target, like);
            var measurement = await measurementTask;
            var fit = await Task.Run(() => EqOptimizer.Fit(measurement, targetCurve));
            // Per-ear: fit each channel of the (single) measurement on its own.
            (EqFitResult L, EqFitResult R, double Diff)? ears = null;
            if (perEar && entries.Count == 1 && await _squig.GetChannelsAsync(entry) is ({ } cl, { } cr))
                ears = await Task.Run(() => EqOptimizer.FitPerEar(cl, cr, targetCurve));
            _lastSquigEntry = entry;
            AutoEqEnabled = true;
            AutoEq = new AutoEqSelection
            {
                Name = name,
                Averaged = entries.Count > 1 ? entries.Select(SquigClient.ToRef).ToList() : null,
                Source = entry.Database.SiteName,
                Path = entry.File,
                Filters = [.. (ears?.L ?? fit).Filters],
                FiltersRight = ears is { } e ? [.. e.R.Filters] : null,
                RightMinusLeftDb = ears?.Diff ?? 0,
                Origin = AutoEqSelection.SquigOrigin,
                DatabaseUrl = entry.Database.Url,
                DatabaseType = entry.Database.Type,
                Target = target.Name,
                Like = like,
                ErrorBeforeDb = Math.Round(ears is { } eb ? (eb.L.RmsBeforeDb + eb.R.RmsBeforeDb) / 2 : fit.RmsBeforeDb, 1),
                ErrorAfterDb = Math.Round(ears is { } ea ? (ea.L.RmsAfterDb + ea.R.RmsAfterDb) / 2 : fit.RmsAfterDb, 1),
            };
            if (SelectedTarget != target)
            {
                _loading = true; // changing the combo box must not trigger another fit
                SelectedTarget = target;
                _loading = false;
            }
            Chosen(name);
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidDataException or TaskCanceledException)
        {
            SearchStatus = Loc.F("DownloadFailed", ex.Message);
        }
        finally { IsSearching = false; }
    }

    private void Chosen(string headphoneName)
    {
        // A profile still called "Profile 1" is renamed after the headphones it now corrects.
        if (_hasDefaultName) Name = headphoneName;
        SearchText = "";
        SearchResults.Clear();
        SearchStatus = null;
    }

    private static SquigEntry EntryOf(AutoEqSelection s) => new(
        "", s.Name, "", s.Path,
        new SquigDatabase("", s.Source, s.DatabaseType ?? "IEMs", s.DatabaseUrl ?? "https://squig.link/"));

    /// <summary>Opens the reviewer's own graph page for the chosen measurement.</summary>
    [RelayCommand]
    private void OpenMeasurement()
    {
        if (AutoEq is not { IsSquig: true, DatabaseUrl: { } url } a) return;
        var link = $"{url}?share={Uri.EscapeDataString(a.Path.Replace(' ', '_'))}";
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(link) { UseShellExecute = true });
    }

    private async Task SearchAsync(string text)
    {
        _searchCts?.Cancel();
        var cts = _searchCts = new CancellationTokenSource();
        try
        {
            await Task.Delay(250, cts.Token);
            if (string.IsNullOrWhiteSpace(text))
            {
                SearchResults.Clear();
                SearchStatus = null;
                return;
            }
            IsSearching = true;
            SearchStatus = Loc.T("Searching");
            IReadOnlyList<object> results;
            string status;
            if (UseSquig)
            {
                var progress = new Progress<(int Done, int Total)>(p =>
                {
                    if (_searchCts == cts && p.Done < p.Total) SearchStatus = Loc.F("LoadingSquig", p.Done, p.Total);
                });
                var index = await _squig.GetIndexAsync(progress, ct: cts.Token);
                results = await Task.Run(() => SquigClient.Search(index, text, 60), cts.Token);
                status = Loc.F("SquigResultCount", results.Count, index.Count);
            }
            else
            {
                var index = await _client.GetIndexAsync(ct: cts.Token);
                results = await Task.Run(() => AutoEqClient.Search(index, text, 40), cts.Token);
                status = Loc.F("ResultCount", results.Count, index.Count);
            }
            cts.Token.ThrowIfCancellationRequested();
            SearchResults.Clear();
            foreach (var r in results) SearchResults.Add(r);
            SearchStatus = results.Count == 0 ? Loc.T("NoResults") : status;
        }
        catch (OperationCanceledException) { }
        catch (HttpRequestException ex)
        {
            SearchStatus = Loc.F("Offline", ex.Message);
        }
        finally
        {
            if (_searchCts == cts) IsSearching = false;
        }
    }
}

/// <summary>An HRIR file of an installed HeSuVi, as shown in the head list.</summary>
public sealed record HesuviChoice(string Name, string Path);
