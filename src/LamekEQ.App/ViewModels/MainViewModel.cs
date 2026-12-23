using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Apo;
using LamekEQ.Core.AutoEq;
using LamekEQ.Core.Profiles;
using LamekEQ.Core.Squig;

namespace LamekEQ.App.ViewModels;

public sealed partial class DeviceItemViewModel(AudioDevice device) : ObservableObject
{
    public AudioDevice Device { get; } = device;
    public string Name => Device.Name;
    public bool IsDefault => Device.IsDefault;

    [ObservableProperty] private string _summary = "";
    [ObservableProperty] private bool? _apoAttached;
    /// <summary>Left out of the list (shown, dimmed, only while sorting).</summary>
    [ObservableProperty] private bool _isHidden;

    /// <summary>Icon for the folded sidebar (Segoe Fluent Icons): headphones, a screen (HDMI, DisplayPort) or a speaker.</summary>
    public string Icon { get; } = IconFor(device.Name);

    private static string IconFor(string name)
    {
        string n = name.ToLowerInvariant();
        if (new[] { "auricular", "headphone", "headset", "casque", "kopfh", "cuffie", "fone", "earbud", "buds" }.Any(n.Contains)) return "\uE7F6";
        if (new[] { "monitor", "hdmi", "display", "nvidia", "pantalla", "écran", "bildschirm", "schermo", "tela", " tv" }.Any(n.Contains)) return "\uE7F4";
        return "\uE7F5";
    }
}

public sealed partial class ProfileItemViewModel(string id, string name) : ObservableObject
{
    public string Id { get; } = id;
    [ObservableProperty] private string _name = name;
    public override string ToString() => Name;
}

public sealed partial class MainViewModel : ObservableObject, IModeHost, IDisposable
{
    public const string EqualizerApoDownloadUrl = "https://sourceforge.net/projects/equalizerapo/";
    public const string HesuviDownloadUrl = "https://sourceforge.net/projects/hesuvi/";

    private readonly SettingsStore _store = SettingsStore.CreateDefault();
    private readonly AutoEqClient _autoEq;
    private readonly SquigClient _squig;
    private readonly DeviceService _devices = new();
    private readonly DispatcherTimer _applyTimer;
    private readonly object _writeLock = new();
    private AppSettings _settings;
    private ApoInfo _apo = ApoLocator.Detect();
    private ApoConfigWriter? _writer;
    private bool _loadingProfiles;
    private readonly HotkeyService _hotkeys = new();

    /// <summary>Short message for the notification area (shortcuts and automatic switches give feedback there).</summary>
    public event Action<string>? Notice;

    public DashboardViewModel Dashboard { get; }
    public AutoSwitchViewModel AutoSwitch { get; }
    public HotkeysViewModel Hotkeys { get; }
    /// <summary>Sections of the notification-area menu (Settings window).</summary>
    public TrayMenuViewModel TrayMenu { get; }
    public AnalyzerViewModel Analyzer { get; }
    /// <summary>Per-app volume on the default output.</summary>
    public MixerViewModel Mixer { get; } = new();
    public MicrophoneViewModel Microphone { get; }
    public HearingViewModel Hearing { get; }
    public UpdateViewModel Updates { get; }
    /// <summary>Loopback listener shared by the analyser and the hearing-protection meter.</summary>
    public AudioMonitor Monitor { get; } = new();

    /// <summary>Asks the view to show the settings window.</summary>
    public event Action? SettingsRequested;
    /// <summary>Lamek EQ must close (an update is being installed).</summary>
    public event Action? ExitRequested;
    /// <summary>The vibration test was asked for (the window shows it).</summary>
    public event Action<HapticTestViewModel>? HapticTestRequested;
    /// <summary>The help was asked for, for a card (its id) or in general (null).</summary>
    public event Action<string?>? HelpRequested;

    public ObservableCollection<DeviceItemViewModel> Devices { get; } = [];
    public ObservableCollection<ProfileItemViewModel> Profiles { get; } = [];
    public IReadOnlyList<LanguageOption> Languages => Loc.Languages;

    [ObservableProperty] private DeviceItemViewModel? _selectedDevice;
    [ObservableProperty] private ProfileItemViewModel? _selectedProfile;
    [ObservableProperty] private ProfileEditorViewModel? _editor;
    [ObservableProperty] private string _apoStatus = "";
    [ObservableProperty] private bool _apoInstalled;
    [ObservableProperty] private bool _apoNeedsSetup;
    [ObservableProperty] private string? _statusMessage;
    [ObservableProperty] private bool _isError;
    [ObservableProperty] private string _language;
    [ObservableProperty] private bool _closeToTray;
    [ObservableProperty] private bool _startWithWindows = Autostart.IsEnabled;
    [ObservableProperty] private AppTheme _theme;
    [ObservableProperty] private AccentColor _accent;

    public IReadOnlyList<ChoiceOption<AppTheme>> Themes { get; } =
        Enum.GetValues<AppTheme>().Select(t => new ChoiceOption<AppTheme>(t, "Theme" + t)).ToList();
    public IReadOnlyList<AccentOption> Accents { get; } = Enum.GetValues<AccentColor>().Select(a => new AccentOption(a)).ToList();

    public MainViewModel()
    {
        // A new install has no settings file yet: the first-start assistant is shown (and stays due until finished).
        bool firstRun = !File.Exists(_store.Path);
        _settings = _store.Load();
        _welcomeDone = _settings.Ui.WelcomeDone ?? (firstRun ? false : null);
        _language = _settings.Ui.Language;
        _deviceOrder = [.. _settings.Ui.DeviceOrder];
        _hiddenDevices = new(_settings.Ui.HiddenDevices, StringComparer.OrdinalIgnoreCase);
        _isSidebarCollapsed = _settings.Ui.SidebarCollapsed;
        _closeToTray = _settings.Ui.CloseToTray;
        _theme = _settings.Ui.Theme;
        _accent = _settings.Ui.Accent;
        Services.ThemeManager.Apply(_theme, _accent);
        Loc.Instance.Language = _language;

        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"LamekEQ/{Updater.CurrentVersionText} (+open-source equalizer)");
        _autoEq = new AutoEqClient(http, SettingsStore.DefaultDirectory);
        _squig = new SquigClient(http, SettingsStore.DefaultDirectory);
        _applyTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
        _applyTimer.Tick += (_, _) => { _applyTimer.Stop(); _ = ApplyAsync(); };
        // Windows sends a burst of notifications when an output is reconfigured (dozens while Equalizer APO's Device
        // Selector installs): one refresh after they stop, not one per notification, which froze the window.
        _deviceRefreshTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _deviceRefreshTimer.Tick += (_, _) => { _deviceRefreshTimer.Stop(); OnDevicesChanged(); };
        _devices.Changed += () => Application.Current?.Dispatcher.BeginInvoke(ScheduleDeviceRefresh);
        Dashboard = new DashboardViewModel(_settings.Ui.Cards, _settings.Ui.Layout, _settings.Ui.HiddenViews);
        Dashboard.LayoutChanged += SaveUi;
        AutoSwitch = new AutoSwitchViewModel(_settings.AutoSwitch, this);
        Hotkeys = new HotkeysViewModel(_settings.Hotkeys, _hotkeys, SaveAutomation);
        TrayMenu = new TrayMenuViewModel(_settings.Ui.Tray, _ => SaveUi());
        Analyzer = new AnalyzerViewModel(Monitor, _settings.Ui.AnalyzerEnabled, SaveUi);
        Microphone = new MicrophoneViewModel(_settings.Microphone, _devices, () => _apo.Installed, OpenDeviceSelectorCommand,
            m => { _settings = _settings with { Microphone = m }; ScheduleApply(); })
        { PluginMissing = !File.Exists(PluginSourcePath) };
        Hearing = new HearingViewModel(_settings.Hearing, Monitor,
            // Every 2 s on the UI thread: only the default id, never the full device list (that took ~250 ms).
            () => VolumeOutputId() is { } id ? (_devices.VolumeDb(id), _devices.IsMuted(id)) : (null, false),
            text => Notify(text), () => { if (Hearing is not null) { _settings = _settings with { Hearing = Hearing.ToSettings() }; SaveSettingsOnly(); } });
        // Its own client: an installer download takes longer than the 20 s the measurement lookups get.
        var updateHttp = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
        updateHttp.DefaultRequestHeaders.UserAgent.ParseAdd($"LamekEQ/{Updater.CurrentVersionText} (+open-source equalizer)");
        Updates = new UpdateViewModel(_settings.Updates, updateHttp, u => { _settings = _settings with { Updates = u }; SaveSettingsOnly(); },
            text => Notify(text), () => ExitRequested?.Invoke());
        _hotkeys.Pressed += OnHotkey;
        foreach (var c in Dashboard.Cards.Where(c => c.Scope == CardScope.App)) c.Content = this;
        var switches = Dashboard.Panel.AppSwitches;
        switches["Hearing"] = (() => Hearing.Enabled, v => Hearing.Enabled = v);
        switches["Microphone"] = (() => Microphone.Enabled, v => Microphone.Enabled = v);
        switches["AutoSwitch"] = (() => AutoSwitch.Enabled, v => AutoSwitch.Enabled = v);
        switches["Hotkeys"] = (() => Hotkeys.Enabled, v => Hotkeys.Enabled = v);
        foreach (var tool in new System.ComponentModel.INotifyPropertyChanged[] { Analyzer, Hearing, Microphone, AutoSwitch, Hotkeys })
            tool.PropertyChanged += (_, e) => { if (e.PropertyName == "Enabled") UpdateChain(); };

        RefreshApo();
        RefreshDevices();
        InitBridge();
        // Lamek EQ ended abruptly during a test (vibration, lab): the output still has the test's sound. Give it back.
        if (File.Exists(TestMarkPath)) _ = ApplyAsync();
    }

    // ───────────── Equalizer APO ─────────────

    /// <summary>The DSP plugin (volume boost, night mode), built from native/ and shipped next to the app.</summary>
    public static string PluginSourcePath { get; } = Path.Combine(AppContext.BaseDirectory, "LamekEQDsp.dll");

    private void RefreshApo()
    {
        _apo = ApoLocator.Detect();
        ProfileEditorViewModel.ApoConfigFolder = _apo.ConfigPath;
        ApoInstalled = _apo.Installed;
        _writer = _apo.ConfigPath is null ? null : new ApoConfigWriter(_apo.ConfigPath) { PluginSource = PluginSourcePath };
        ApoNeedsSetup = _writer is not null && !ApoSetup.IsReady(_writer);
        HesuviActive = _writer is not null && SafeHesuvi(_writer);
        ApoStatus = Loc.T(!_apo.Installed ? "ApoNotInstalled"
            : ApoNeedsSetup ? "ApoNeedsSetup"
            : _writer!.HasForeignSettings() ? "ApoConnectedForeign"
            : "ApoConnected");
    }

    [RelayCommand]
    private async Task SetupApoAsync()
    {
        if (_writer is null) return;
        var writer = _writer;
        var error = await Task.Run(() => ApoSetup.Run(writer));
        RefreshApo();
        if (error is not null) { Show(error, error: true); return; }
        await ApplyAsync();
    }

    [RelayCommand]
    private void RecheckApo()
    {
        RefreshApo();
        RefreshDevices();
        _ = ApplyAsync();
    }

    [RelayCommand]
    private static void OpenApoDownload() =>
        Process.Start(new ProcessStartInfo(EqualizerApoDownloadUrl) { UseShellExecute = true });

    [RelayCommand]
    private void OpenDeviceSelector()
    {
        if (_apo.DeviceSelectorPath is not { } path) { Show(Loc.T("NoSelector"), error: true); return; }
        // Its own folder as working directory: an elevated process otherwise starts in System32, and DeviceSelector
        // looks for its Qt plugins in a relative "qt" folder ("no Qt platform plugin could be initialized").
        Process? selector;
        try
        {
            selector = Process.Start(new ProcessStartInfo(path)
            {
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = Path.GetDirectoryName(path)!,
            });
        }
        catch (System.ComponentModel.Win32Exception) { return; /* UAC prompt cancelled */ }
        // When it closes, outputs may have gained or lost Equalizer APO, and Windows' audio may have been restarted:
        // reconnect and read everything again.
        try
        {
            if (selector is null) return;
            selector.EnableRaisingEvents = true;
            selector.Exited += (_, _) => Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                _devices.Reconnect();
                RefreshApo();
                _deviceRetries = 0;
                OnDevicesChanged();
                _ = ApplyAsync();
            });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { }
    }

    // ───────────── Devices ─────────────

    private readonly DispatcherTimer _deviceRefreshTimer;
    private int _deviceRetries;

    private void ScheduleDeviceRefresh()
    {
        _deviceRefreshTimer.Stop();
        _deviceRefreshTimer.Start();
    }

    private void OnDevicesChanged()
    {
        ForgetFormats();
        RefreshDevices();
        Microphone?.Refresh();
        Monitor.Restart();
        OnDevicesChangedForBridge();
        UpdateSpaceWarning();
    }

    [RelayCommand]
    private void RefreshDevices()
    {
        var selectedGuid = SelectedDevice?.Device.EndpointGuid;
        var outputs = _devices.GetOutputs();
        // Windows' audio restarting (Device Selector, a driver update) answers with errors or an empty list for a few
        // seconds, and may send no notification when it is back: keep the list shown and ask again a while later.
        if (!DeviceService.Demo && (_devices.LastListFailed || outputs.Count == 0))
        {
            if (_deviceRetries++ < 30)
            {
                _deviceRefreshTimer.Interval = TimeSpan.FromSeconds(1.5);
                ScheduleDeviceRefresh();
            }
            if (outputs.Count == 0 && Devices.Count > 0) return;
        }
        else
        {
            _deviceRetries = 0;
            _deviceRefreshTimer.Interval = TimeSpan.FromMilliseconds(400);
        }
        var all = Ordered(outputs);
        HiddenDeviceCount = all.Count(IsHiddenDevice);
        Devices.Clear();
        foreach (var d in all)
        {
            bool hidden = IsHiddenDevice(d);
            if (hidden && !IsSortingDevices) continue;
            var item = new DeviceItemViewModel(d)
            {
                ApoAttached = _apo.Installed ? (DeviceService.Demo ? true : ApoLocator.IsAttachedTo(d.EndpointGuid)) : null,
                IsHidden = hidden,
            };
            UpdateSummary(item);
            Devices.Add(item);
        }
        SelectedDevice = Devices.FirstOrDefault(d => d.Device.EndpointGuid == selectedGuid)
                         ?? Devices.FirstOrDefault(d => d.IsDefault)
                         ?? Devices.FirstOrDefault();
    }

    /// <summary>The outputs in the user's order, without the hidden ones (tray, next-output shortcut) unless asked.</summary>
    public IReadOnlyList<AudioDevice> OutputDevices(bool includeHidden = false) =>
        Ordered(_devices.GetOutputs()).Where(d => includeHidden || !IsHiddenDevice(d)).ToList();

    // ───────────── Output order and visibility (sort mode, drag in the side list, or its context menu) ─────────────

    private List<string> _deviceOrder = [];
    private HashSet<string> _hiddenDevices = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The outputs sidebar folded to a rail of icons (more room for the cards).</summary>
    [ObservableProperty] private bool _isSidebarCollapsed;
    partial void OnIsSidebarCollapsedChanged(bool value)
    {
        if (value) IsSortingDevices = false;
        SaveUi();
    }

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarCollapsed = !IsSidebarCollapsed;

    /// <summary>Sort mode: the list shows the hidden outputs too, with arrows and a show/hide eye on every row.</summary>
    [ObservableProperty] private bool _isSortingDevices;
    /// <summary>Connected outputs left out of the list.</summary>
    [ObservableProperty] private int _hiddenDeviceCount;

    public string HiddenDevicesText => Loc.F("DeviceHiddenCount", HiddenDeviceCount);
    /// <summary>The "N hidden" link under the header (outside sort mode, when something is hidden).</summary>
    public bool ShowHiddenDevicesHint => !IsSortingDevices && HiddenDeviceCount > 0;
    partial void OnHiddenDeviceCountChanged(int value)
    {
        OnPropertyChanged(nameof(HiddenDevicesText));
        OnPropertyChanged(nameof(ShowHiddenDevicesHint));
    }
    partial void OnIsSortingDevicesChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowHiddenDevicesHint));
        RefreshDevices();
    }

    private bool IsHiddenDevice(AudioDevice d) => _hiddenDevices.Contains(d.EndpointGuid);

    [RelayCommand]
    private void ToggleSortDevices() => IsSortingDevices = !IsSortingDevices;

    /// <summary>Eye button (sort mode) or context menu: leaves an output out of the list, or brings it back.</summary>
    [RelayCommand]
    private void ToggleDeviceHidden(DeviceItemViewModel? item)
    {
        if (item is null) return;
        item.IsHidden = !item.IsHidden;
        if (item.IsHidden) _hiddenDevices.Add(item.Device.EndpointGuid);
        else _hiddenDevices.Remove(item.Device.EndpointGuid);
        SaveUi();
        // Outside sort mode (context menu) the row goes away; in sort mode it stays, dimmed.
        if (!IsSortingDevices) RefreshDevices();
        else HiddenDeviceCount = Devices.Count(d => d.IsHidden);
    }

    [RelayCommand]
    private void MoveDeviceTop(DeviceItemViewModel? item) { if (item is not null) MoveDevice(item, 0); }

    /// <summary>The user's order; outputs never placed yet go after it, by name.</summary>
    private List<AudioDevice> Ordered(IEnumerable<AudioDevice> devices) => devices
        .OrderBy(d => _deviceOrder.FindIndex(g => string.Equals(g, d.EndpointGuid, StringComparison.OrdinalIgnoreCase)) is var i and >= 0 ? i : int.MaxValue)
        .ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

    /// <summary>Moves an output in the list (drag and drop) and remembers the order.</summary>
    public void MoveDevice(DeviceItemViewModel item, int newIndex)
    {
        int from = Devices.IndexOf(item);
        newIndex = Math.Clamp(newIndex, 0, Devices.Count - 1);
        if (from < 0 || from == newIndex) return;
        Devices.Move(from, newIndex);
        _deviceOrder = DeviceOrdering.Merge(_deviceOrder, Devices.Select(d => d.Device.EndpointGuid).ToList());
        SaveUi();
    }

    [RelayCommand]
    private void MoveDeviceUp(DeviceItemViewModel? item) { if (item is not null) MoveDevice(item, Devices.IndexOf(item) - 1); }

    [RelayCommand]
    private void MoveDeviceDown(DeviceItemViewModel? item) { if (item is not null) MoveDevice(item, Devices.IndexOf(item) + 1); }

    /// <summary>Double-click or context menu: this output becomes the one Windows uses.</summary>
    [RelayCommand]
    private void UseDevice(DeviceItemViewModel? item)
    {
        if (item is null || item.IsDefault) return;
        SetDefaultDevice(item.Device);
    }

    public void SetDefaultDevice(AudioDevice device)
    {
        // Choosing another output by hand while the real 7.1 runs means leaving it.
        if (BridgeRunning && _cableId != device.Id) StopBridge(restoreOutput: false, remember: true);
        bool ok = DeviceService.Demo ? _devices.SetDemoDefault(device.Id) : DefaultDeviceSwitcher.TrySetDefault(device.Id);
        if (!ok) Show(Loc.T("SwitchFailed"), error: true);
        // The device-change notification refreshes the list.
    }

    private void UpdateSummary(DeviceItemViewModel item)
    {
        var device = FindDevice(item.Device.EndpointGuid);
        var p = device?.ActiveProfile;
        if (p is null) { item.Summary = Loc.T("SummaryNone"); return; }
        item.Summary = device!.Profiles.Count > 1 ? $"{p.Name} · {SummaryOf(p)}" : SummaryOf(p);
    }

    /// <summary>What a profile does, in a few words.</summary>
    private static string SummaryOf(Profile p)
    {
        if (!p.Enabled) return Loc.T("SummaryOff");
        var parts = new List<string>();
        if (p.AutoEq is { Enabled: true } && (p.AutoEq.Name != p.Name || p.AutoEq.Like is not null))
            parts.Add(p.AutoEq.Like is { } like ? Loc.F("SummaryLike", like.Name) : p.AutoEq.Name);
        if (p.Mode != SoundMode.Custom) parts.Add(Loc.T("Mode" + p.Mode));
        if (p.CustomFilters.Count > 0) parts.Add(p.CustomFilters.Count == 1 ? Loc.T("SummaryBandOne") : Loc.F("SummaryBands", p.CustomFilters.Count));
        if (p.Bass.Enabled) parts.Add(Loc.F(p.Bass.Dynamic ? "SummaryBassDynamic" : "SummaryBass", p.Bass.GainDb));
        if (p.VirtualBassActive) parts.Add(Loc.T("SummaryVirtualBass"));
        if (p.Boost is { Enabled: true, GainDb: > 0 }) parts.Add(Loc.T("BoostTitle"));
        if (p.Night is { Enabled: true, Amount: > 0 }) parts.Add(Loc.T("NightTitle"));
        if (p.DialogueActive) parts.Add(Loc.T("SummaryDialogue"));
        if (p.HapticActive) parts.Add(Loc.F("SummaryHaptic", p.Haptic.FrequencyHz));
        if (p.Surround.Enabled) parts.Add(Loc.T(!p.Surround.Upmix51 ? "Summary3D" : p.Surround.Upmix71 ? "Summary3D71" : "Summary3D51"));
        return parts.Count == 0 ? Loc.T("SummaryFlat") : string.Join(" · ", parts);
    }

    private DeviceProfile? FindDevice(string guid) =>
        _settings.Devices.FirstOrDefault(d => d.EndpointGuid.Equals(guid, StringComparison.OrdinalIgnoreCase));

    /// <summary>The device's stored profiles, or an unsaved one-profile device if it has none yet.</summary>
    /// <summary>Unsaved first profiles of devices that have none yet, created once so their id stays the same.</summary>
    private readonly Dictionary<string, DeviceProfile> _unsaved = new(StringComparer.OrdinalIgnoreCase);

    private DeviceProfile DeviceOrNew(AudioDevice d)
    {
        if (FindDevice(d.EndpointGuid) is { Profiles.Count: > 0 } existing) return existing;
        if (_unsaved.TryGetValue(d.EndpointGuid, out var pending)) return pending;
        var first = new Profile { Name = Loc.F("DefaultProfileName", 1) };
        return _unsaved[d.EndpointGuid] =
            new DeviceProfile { EndpointGuid = d.EndpointGuid, DisplayName = d.Name, Profiles = [first], ActiveProfileId = first.Id };
    }

    private void Store(DeviceProfile device)
    {
        NoteChange(FindDevice(device.EndpointGuid) is { Profiles.Count: > 0 } stored ? stored : _unsaved.GetValueOrDefault(device.EndpointGuid), device);
        _unsaved.Remove(device.EndpointGuid);
        var list = _settings.Devices.Where(d => !d.EndpointGuid.Equals(device.EndpointGuid, StringComparison.OrdinalIgnoreCase)).Append(device).ToList();
        _settings = _settings with { Devices = list };
        foreach (var item in Devices.Where(i => i.Device.EndpointGuid == device.EndpointGuid)) UpdateSummary(item);
    }

    partial void OnSelectedDeviceChanged(DeviceItemViewModel? value)
    {
        LoadProfiles();
        UpdateBridgeStatus();
        UpdateSpaceWarning();
        NotifyUndo();
    }

    // ───────────── Profiles ─────────────

    private static readonly Regex AutoName = new(@"^(Profile|Perfil) \d+$", RegexOptions.CultureInvariant);

    private void LoadProfiles()
    {
        _loadingProfiles = true;
        try
        {
            Profiles.Clear();
            if (SelectedDevice is null) { SelectedProfile = null; ShowEditor(null, null); return; }
            var device = DeviceOrNew(SelectedDevice.Device);
            foreach (var p in device.Profiles) Profiles.Add(new ProfileItemViewModel(p.Id, p.Name));
            var active = device.ActiveProfile!;
            SelectedProfile = Profiles.First(p => p.Id == active.Id);
            ShowEditor(device, active);
        }
        finally { _loadingProfiles = false; }
        DeleteProfileCommand.NotifyCanExecuteChanged();
    }

    private void ShowEditor(DeviceProfile? device, Profile? profile)
    {
        if (Editor is not null)
        {
            Editor.Changed -= OnEditorChanged;
            Editor.HapticTestRequested -= OnHapticTestRequested;
            Editor.PropertyChanged -= OnEditorPropertyChanged;
            Editor.Detach();
        }
        if (profile is null) { Editor = null; UpdateProfileCards(); return; }
        bool autoName = AutoName.IsMatch(profile.Name) || profile.Name == device?.DisplayName;
        var deviceId = SelectedDevice?.Device.Id;
        Editor = new ProfileEditorViewModel(profile, _autoEq, _squig, autoName,
            () => deviceId is null ? null : _devices.VolumeDb(deviceId))
        { PluginMissing = !File.Exists(PluginSourcePath) };
        var guid = SelectedDevice?.Device.EndpointGuid ?? "";
        Editor.Find = (old, bring) => FindEditor(old, guid, bring);
        Editor.Changed += OnEditorChanged;
        Editor.HapticTestRequested += OnHapticTestRequested;
        Editor.PropertyChanged += OnEditorPropertyChanged;
        UpdateProfileCards();
    }

    private void OnHapticTestRequested()
    {
        if (Editor is { } editor && SelectedDevice?.Device is { } device)
            HapticTestRequested?.Invoke(new HapticTestViewModel(device, editor, SetTestBypass));
    }

    private void OnEditorPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ProfileEditorViewModel.Enabled) or nameof(ProfileEditorViewModel.HasMeasurement))
            UpdateProfileCards();
        if (e.PropertyName is nameof(ProfileEditorViewModel.Enabled)) UpdateSpaceWarning();
    }

    /// <summary>Points the profile cards at the current editor and works out which ones have something to show.</summary>
    private void UpdateProfileCards()
    {
        foreach (var c in Dashboard.Cards.Where(c => c.Scope == CardScope.Profile))
        {
            c.Content = Editor;
            c.ContentEnabled = Editor?.Enabled ?? false;
            c.Available = Editor is not null && (c.Id != "Measurement" || Editor.HasMeasurement);
        }
        UpdateChain();
    }

    partial void OnSelectedProfileChanged(ProfileItemViewModel? value)
    {
        if (_loadingProfiles || value is null || SelectedDevice is null) return;
        ActivateProfile(SelectedDevice.Device, value.Id);
    }

    /// <summary>Makes a profile the one Equalizer APO applies to the device, immediately.</summary>
    public void ActivateProfile(AudioDevice d, string profileId)
    {
        var device = DeviceOrNew(d);
        if (device.Profiles.All(p => p.Id != profileId)) return;
        Store(device with { ActiveProfileId = profileId, DisplayName = d.Name });
        if (SelectedDevice?.Device.EndpointGuid == d.EndpointGuid) LoadProfiles();
        _ = ApplyAsync();
    }

    public (IReadOnlyList<Profile> Profiles, string? ActiveId) ProfilesOf(AudioDevice d)
    {
        var device = DeviceOrNew(d);
        return (device.Profiles, device.ActiveProfile?.Id);
    }

    /// <summary>Tray: switches the listening mode of a device's active profile, immediately.</summary>
    public void SetMode(AudioDevice d, SoundMode mode)
    {
        if (SelectedDevice?.Device.EndpointGuid == d.EndpointGuid && Editor is not null)
        {
            Editor.SelectMode(mode); // goes through the editor so the window stays in sync
            _ = ApplyAsync();
            return;
        }
        var device = DeviceOrNew(d);
        Store(device.WithProfile(device.ActiveProfile!.WithMode(mode)) with { DisplayName = d.Name });
        _ = ApplyAsync();
    }

    private void OnEditorChanged()
    {
        if (SelectedDevice is null || Editor is null) return;
        var profile = Editor.ToProfile();
        var device = DeviceOrNew(SelectedDevice.Device).WithProfile(profile) with
        {
            ActiveProfileId = profile.Id,
            DisplayName = SelectedDevice.Name,
        };
        Store(device);
        if (Profiles.FirstOrDefault(p => p.Id == profile.Id) is { } item) item.Name = profile.Name;
        ScheduleApply();
        UpdateSpaceWarning();
    }

    [RelayCommand]
    private void NewProfile() => AddProfile(n => new Profile { Name = Loc.F("DefaultProfileName", n) });

    [RelayCommand]
    private void DuplicateProfile()
    {
        if (Editor is null) return;
        var current = Editor.ToProfile();
        AddProfile(_ => current with { Id = Guid.NewGuid().ToString("N"), Name = Loc.F("CopyOf", current.Name) });
    }

    /// <summary>Saves the profile being edited to a file (to keep a copy or share it).</summary>
    [RelayCommand]
    private void ExportProfile()
    {
        if (Editor is null) return;
        var profile = Editor.ToProfile();
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = Loc.T("ExportProfileTip"),
            Filter = $"{Loc.T("ProfileFileFilter")} (*{ProfileFile.Extension})|*{ProfileFile.Extension}",
            FileName = string.Concat(profile.Name.Split(Path.GetInvalidFileNameChars())) + ProfileFile.Extension,
        };
        if (dialog.ShowDialog() != true) return;
        try
        {
            ProfileFile.Save(profile, dialog.FileName);
            Notify(Loc.F("ProfileExported", Path.GetFileName(dialog.FileName)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Notify(Loc.F("ProfileFileError", ex.Message)); }
    }

    /// <summary>Adds a profile from a file to this output, and makes it the active one.</summary>
    [RelayCommand]
    private void ImportProfile()
    {
        if (SelectedDevice is null) return;
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = Loc.T("ImportProfileTip"),
            Filter = $"{Loc.T("ProfileFileFilter")} ({ProfileFile.OpenPattern})|{ProfileFile.OpenPattern}",
            Multiselect = true,
        };
        if (dialog.ShowDialog() != true) return;
        foreach (var file in dialog.FileNames)
        {
            try
            {
                var profile = ProfileFile.Load(file);
                AddProfile(_ => profile);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                Notify(Loc.F("ProfileFileError", $"{Path.GetFileName(file)}: {ex.Message}"));
            }
        }
    }

    private void AddProfile(Func<int, Profile> create)
    {
        if (SelectedDevice is null) return;
        var device = DeviceOrNew(SelectedDevice.Device);
        var profile = create(device.Profiles.Count + 1);
        Store(device.WithProfile(profile) with { ActiveProfileId = profile.Id, DisplayName = SelectedDevice.Name });
        LoadProfiles();
        _ = ApplyAsync();
    }

    private bool CanDeleteProfile() => Profiles.Count > 1;

    [RelayCommand(CanExecute = nameof(CanDeleteProfile))]
    private void DeleteProfile()
    {
        if (SelectedDevice is null || SelectedProfile is null) return;
        var device = DeviceOrNew(SelectedDevice.Device);
        if (device.Profiles.Count < 2) return;
        var rest = device.Profiles.Where(p => p.Id != SelectedProfile.Id).ToList();
        Store(device with { Profiles = rest, ActiveProfileId = rest[0].Id });
        LoadProfiles();
        _ = ApplyAsync();
    }

    /// <summary>Tray: effects on/off for the profile active on the default device.</summary>
    public bool? DefaultDeviceEffectsOn()
    {
        var def = Devices.FirstOrDefault(d => d.IsDefault);
        return def is null ? null : DeviceOrNew(def.Device).ActiveProfile?.Enabled;
    }

    public void ToggleDefaultDevice()
    {
        var def = Devices.FirstOrDefault(d => d.IsDefault);
        if (def is null) return;
        SelectedDevice = def;
        if (Editor is not null) Editor.Enabled = !Editor.Enabled;
    }

    // ───────────── Apply ─────────────

    private void ScheduleApply()
    {
        _applyTimer.Stop();
        _applyTimer.Start();
    }

    private async Task ApplyAsync()
    {
        _applyTimer.Stop();
        var snapshot = _settings;
        try
        {
            _store.Save(snapshot);
            if (_writer is null || ApoNeedsSetup)
            {
                Show(Loc.T(_writer is null ? "SavedNoApo" : "SavedNeedsSetup"), error: false);
                return;
            }
            var writer = _writer;
            var toWrite = ForWriting(snapshot);
            // Two quick changes run on different threads: the older one must never be the last to reach the file.
            int turn = ++_applyTurn;
            bool testing = _testOverride is not null;
            await Task.Run(() =>
            {
                lock (_writeLock)
                {
                    if (turn < _writtenTurn) return;
                    if (testing) TestMark(true); // before the file: a crash in between must not go unnoticed
                    writer.Write(toWrite);
                    _writtenTurn = turn;
                    _bypassOnDisk = !ReferenceEquals(toWrite, snapshot);
                    if (!testing) TestMark(false);
                }
            });
            Show(Loc.F("Applied", DateTime.Now), error: false);
            SyncBridgeSettings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Show(Loc.F("ApplyFailed", ex.Message), error: true);
        }
    }

    private int _applyTurn, _writtenTurn;
    /// <summary>The config on disk was last written with the test's bypass (rewritten at exit if so).</summary>
    private volatile bool _bypassOnDisk;

    /// <summary>
    /// The vibration test measures the headphones themselves: while its tone plays, Lamek EQ writes that device as
    /// switched off (EQ, bass and the vibration band would otherwise shape the tone). The saved settings never change.
    /// </summary>
    public void SetTestBypass(string? endpointGuid) => _ = SetTestOverride(endpointGuid, p => p with { Enabled = false });

    private AppSettings ForWriting(AppSettings s) => WithoutBridgeTarget3D(WithTestOverride(s));

    private void Show(string message, bool error)
    {
        StatusMessage = message;
        IsError = error;
    }

    // ───────────── Settings ─────────────

    [RelayCommand]
    private void OpenSettings() => SettingsRequested?.Invoke();

    [RelayCommand]
    private void OpenHelp(string? cardId) => HelpRequested?.Invoke(cardId);

    partial void OnLanguageChanged(string value)
    {
        Loc.Instance.Language = value;
        SaveUi();
        RefreshApo();
        foreach (var item in Devices) UpdateSummary(item);
        NotifyUndo();
        OnPropertyChanged(nameof(HiddenDevicesText));
        OnPropertyChanged(nameof(WebsiteLink));
        OnPropertyChanged(nameof(WebsiteTip));
        UpdateSpaceWarning();
        StatusMessage = null;
    }

    partial void OnCloseToTrayChanged(bool value) => SaveUi();

    partial void OnThemeChanged(AppTheme value) { Services.ThemeManager.Apply(value, Accent); SaveUi(); }

    partial void OnAccentChanged(AccentColor value) { Services.ThemeManager.Apply(Theme, value); SaveUi(); }

    partial void OnStartWithWindowsChanged(bool value) => Autostart.Set(value);

    private void SaveUi()
    {
        _settings = _settings with
        {
            Ui = new UiSettings
            {
                Language = Language, CloseToTray = CloseToTray, Theme = Theme, Accent = Accent,
                AnalyzerEnabled = Analyzer?.Enabled ?? _settings.Ui.AnalyzerEnabled,
                Cards = Dashboard?.ToLayout() ?? _settings.Ui.Cards,
                DeviceOrder = _deviceOrder,
                HiddenDevices = [.. _hiddenDevices],
                Tray = TrayMenu?.ToSettings() ?? _settings.Ui.Tray,
                SidebarCollapsed = IsSidebarCollapsed,
                WelcomeDone = _welcomeDone,
                Layout = Dashboard?.DefaultLayout ?? _settings.Ui.Layout,
                HiddenViews = Dashboard?.HiddenViews ?? _settings.Ui.HiddenViews,
                CollapsedGroups = Dashboard?.CollapsedGroups ?? _settings.Ui.CollapsedGroups,
            },
        };
        SaveSettingsOnly();
    }

    private void SaveSettingsOnly()
    {
        try { _store.Save(_settings); }
        catch (IOException ex) { Show(Loc.F("ApplyFailed", ex.Message), error: true); }
    }

    // ───────────── Automation: app rules, shortcuts ─────────────

    public void SaveAutomation()
    {
        // Called from the automation view models' constructors too, before they are assigned.
        if (AutoSwitch is null || Hotkeys is null) return;
        _settings = _settings with { AutoSwitch = AutoSwitch.ToSettings(), Hotkeys = Hotkeys.ToSettings() };
        SaveSettingsOnly();
    }

    /// <summary>
    /// The default output. Called often (auto mode every 1.5 s, hotkeys), so it looks the id up in the device list kept
    /// by <see cref="RefreshDevices"/> (refreshed on every device change) instead of listing all outputs again: that
    /// takes about 250 ms on a PC with many outputs and froze the window, the analyser included.
    /// </summary>
    private AudioDevice? DefaultOutput()
    {
        if (_devices.DefaultOutputId() is not { } id) return null;
        return Devices.Select(x => x.Device).FirstOrDefault(d => d.Id == id)
               ?? _devices.GetOutputs().FirstOrDefault(d => d.Id == id);
    }

    public SoundMode? DefaultDeviceMode() =>
        DefaultOutput() is { } d ? DeviceOrNew(d).ActiveProfile?.Mode : null;

    public void SetDefaultDeviceMode(SoundMode mode)
    {
        if (DefaultOutput() is { } d) SetMode(d, mode);
    }

    public void Notify(string text) => Notice?.Invoke(text);

    private void OnHotkey(HotkeyAction action)
    {
        if (DefaultOutput() is not { } d) return;
        var device = DeviceOrNew(d);
        var active = device.ActiveProfile!;
        switch (action)
        {
            case HotkeyAction.ToggleEffects:
                ToggleDefaultDevice();
                Notify(Loc.T(Editor?.Enabled == true ? "NoticeEffectsOn" : "NoticeEffectsOff"));
                break;
            case HotkeyAction.NextMode:
                var modes = SoundModes.For(active);
                var next = modes[(modes.ToList().IndexOf(active.Mode) + 1) % modes.Count];
                SetMode(d, next);
                Notify(Loc.F("NoticeMode", Loc.T("Mode" + next)));
                break;
            case HotkeyAction.NextProfile:
                var profiles = device.Profiles;
                var nextProfile = profiles[(profiles.FindIndex(p => p.Id == active.Id) + 1) % profiles.Count];
                ActivateProfile(d, nextProfile.Id);
                Notify(Loc.F("NoticeProfile", nextProfile.Name));
                break;
            case HotkeyAction.NextOutput:
                var outputs = OutputDevices();
                if (outputs.Count < 2) return;
                var nextOutput = outputs[(outputs.ToList().FindIndex(o => o.Id == d.Id) + 1) % outputs.Count];
                SetDefaultDevice(nextOutput);
                Notify(Loc.F("NoticeOutput", nextOutput.Name));
                break;
        }
    }

    public void Dispose()
    {
        _applyTimer.Stop();
        Updates.Dispose();
        // First the bridge: the Windows output back to the headphones, and their own 3D written back just below.
        DisposeBridge();
        // Never leave a device switched off in Equalizer APO because the vibration test was open at exit.
        _testOverride = null;
        if (_writer is { } writer && !ApoNeedsSetup)
        {
            try
            {
                lock (_writeLock)
                {
                    _writtenTurn = int.MaxValue; // whatever is still waiting to be written comes too late
                    if (_bypassOnDisk) { writer.Write(_settings); _bypassOnDisk = false; TestMark(false); }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        AutoSwitch.Stop();
        _hotkeys.Dispose();
        _devices.Dispose();
        Hearing.Dispose();
        Monitor.Dispose();
    }
}
