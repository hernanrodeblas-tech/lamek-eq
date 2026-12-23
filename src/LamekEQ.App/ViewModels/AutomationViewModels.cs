using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

public sealed partial class AppRuleViewModel(string process, SoundMode mode) : ObservableObject
{
    public string Process { get; } = process;
    [ObservableProperty] private SoundMode _mode = mode;
}

/// <summary>What the automation needs from the rest of the app.</summary>
public interface IModeHost
{
    /// <summary>Mode of the active profile on the default output, or null when there is none.</summary>
    SoundMode? DefaultDeviceMode();
    /// <summary>A rule takes over: how the profile is now comes back with <see cref="RestoreAfterRule"/>.</summary>
    void RememberBeforeRule();
    void SetModeByRule(SoundMode mode);
    void RestoreAfterRule(SoundMode mode);
    void SaveAutomation();
    void Notify(string text);
}

/// <summary>
/// "Automatic mode by app": while a program with a rule is in front (or, failing that, playing audio), its mode
/// is applied to the default output; when it goes away the previous mode comes back. Choosing a mode by hand
/// while a rule is active wins until the active program changes.
/// </summary>
public sealed partial class AutoSwitchViewModel : ObservableObject
{
    private readonly IModeHost _host;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private AppRule? _activeRule;
    private SoundMode? _baseline, _applied;

    public ObservableCollection<AppRuleViewModel> Rules { get; } = [];
    public ObservableCollection<string> Candidates { get; } = [];
    public IReadOnlyList<ModeOption> ModeChoices { get; } = SoundModes.All.Select(m => new ModeOption(m)).ToList();

    [ObservableProperty] private bool _enabled;
    [ObservableProperty] private string _newProcess = "";
    [ObservableProperty] private SoundMode _newMode = SoundMode.Game;
    [ObservableProperty] private string _status = "";
    /// <summary>Picked from the list of open programs: copied into the name box.</summary>
    [ObservableProperty] private string? _selectedCandidate;

    partial void OnSelectedCandidateChanged(string? value)
    {
        if (value is not null) NewProcess = value;
    }

    public AutoSwitchViewModel(AutoSwitchSettings settings, IModeHost host)
    {
        _host = host;
        _enabled = settings.Enabled;
        foreach (var r in settings.Rules) AddRuleVm(new AppRuleViewModel(r.Process, r.Mode));
        _timer.Tick += (_, _) => Tick();
        RefreshCandidates();
        if (_enabled) _timer.Start();
        UpdateStatus();
        Loc.Instance.LanguageChanged += UpdateStatus;
    }

    public AutoSwitchSettings ToSettings() =>
        new() { Enabled = Enabled, Rules = Rules.Select(r => new AppRule(r.Process, r.Mode)).ToList() };

    partial void OnEnabledChanged(bool value)
    {
        if (value) { _timer.Start(); Tick(); }
        else { _timer.Stop(); Restore(); }
        UpdateStatus();
        _host.SaveAutomation();
    }

    private void AddRuleVm(AppRuleViewModel vm)
    {
        vm.PropertyChanged += (_, _) => { _host.SaveAutomation(); _activeRule = null; if (Enabled) Tick(); };
        Rules.Add(vm);
    }

    [RelayCommand]
    private void RefreshCandidates()
    {
        var ruled = Rules.Select(r => AutoSwitchResolver.Clean(r.Process)).ToHashSet();
        Candidates.Clear();
        foreach (var c in AppActivityMonitor.CandidateApps().Where(c => !ruled.Contains(AutoSwitchResolver.Clean(c))))
            Candidates.Add(c);
    }

    [RelayCommand]
    private void AddRule()
    {
        var process = AutoSwitchResolver.Clean(NewProcess);
        if (process.Length == 0 || Rules.Any(r => AutoSwitchResolver.Clean(r.Process) == process)) return;
        AddRuleVm(new AppRuleViewModel(process, NewMode));
        NewProcess = "";
        Candidates.Remove(Candidates.FirstOrDefault(c => AutoSwitchResolver.Clean(c) == process) ?? "");
        _host.SaveAutomation();
        if (Enabled) Tick();
    }

    [RelayCommand]
    private void RemoveRule(AppRuleViewModel rule)
    {
        Rules.Remove(rule);
        _host.SaveAutomation();
        if (Enabled) Tick();
    }

    private void Tick()
    {
        var current = _host.DefaultDeviceMode();
        if (current is null) return;

        // The user picked a mode by hand while a rule was active: theirs wins, nothing to restore later.
        if (_applied is not null && current != _applied) { _baseline = null; _applied = null; }

        var rule = AutoSwitchResolver.Resolve(ToSettings(), AppActivityMonitor.ForegroundProcess(), AppActivityMonitor.PlayingProcesses());
        if (rule == _activeRule) return;
        _activeRule = rule;

        if (rule is not null)
        {
            if (_applied is null) _host.RememberBeforeRule();
            _baseline ??= _applied is null ? current : _baseline;
            if (current != rule.Mode)
            {
                _host.SetModeByRule(rule.Mode);
                _host.Notify(Loc.F("NoticeAuto", rule.Process, Loc.T("Mode" + rule.Mode)));
            }
            _applied = rule.Mode;
        }
        else Restore();
        UpdateStatus();
    }

    /// <summary>Puts back the mode the user had before a rule took over.</summary>
    private void Restore()
    {
        if (_baseline is { } b && _applied is not null && _host.DefaultDeviceMode() == _applied && b != _applied)
        {
            _host.RestoreAfterRule(b);
            _host.Notify(Loc.F("NoticeMode", Loc.T("Mode" + b)));
        }
        _baseline = null;
        _applied = null;
        _activeRule = null;
    }

    private void UpdateStatus() => Status = !Enabled ? Loc.T("AutoSwitchOff")
        : _activeRule is { } r ? Loc.F("AutoSwitchNow", r.Process, Loc.T("Mode" + r.Mode))
        : Loc.T("AutoSwitchIdle");

    public void Stop() => _timer.Stop();
}

public sealed partial class HotkeyItemViewModel : ObservableObject
{
    public HotkeyItemViewModel(HotkeyAction action, string gesture)
    {
        Action = action;
        _gesture = gesture;
        Loc.Instance.LanguageChanged += () => OnPropertyChanged(nameof(Title));
    }

    public HotkeyAction Action { get; }
    public string Title => Loc.T("Hotkey" + Action);
    [ObservableProperty] private string _gesture;
    [ObservableProperty] private bool _failed;
}

/// <summary>Global keyboard shortcuts, editable by pressing the combination in the action's box.</summary>
public sealed partial class HotkeysViewModel : ObservableObject
{
    private readonly HotkeyService _service;
    private readonly Action _save;

    public ObservableCollection<HotkeyItemViewModel> Items { get; } = [];
    [ObservableProperty] private bool _enabled;

    public HotkeysViewModel(HotkeySettings settings, HotkeyService service, Action save)
    {
        _service = service;
        _save = save;
        _enabled = settings.Enabled;
        var defaults = new HotkeySettings().Bindings;
        foreach (var action in Enum.GetValues<HotkeyAction>())
        {
            var gesture = settings.Bindings.FirstOrDefault(b => b.Action == action)?.Gesture
                          ?? defaults.First(b => b.Action == action).Gesture;
            var item = new HotkeyItemViewModel(action, gesture);
            item.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(HotkeyItemViewModel.Gesture)) Changed(); };
            Items.Add(item);
        }
        Register();
    }

    public HotkeySettings ToSettings() =>
        new() { Enabled = Enabled, Bindings = Items.Select(i => new HotkeyBinding(i.Action, i.Gesture)).ToList() };

    partial void OnEnabledChanged(bool value) => Changed();

    private void Changed()
    {
        Register();
        _save();
    }

    private void Register()
    {
        var failed = _service.Apply(ToSettings());
        foreach (var i in Items) i.Failed = Enabled && failed.Contains(i.Action);
    }

    [RelayCommand]
    private void Clear(HotkeyItemViewModel item) => item.Gesture = "";

    /// <summary>While a shortcut box has focus: release the shortcuts so pressing one records it.</summary>
    public void Suspend() => _service.Apply(new HotkeySettings { Enabled = false });

    public void Resume() => Register();
}
