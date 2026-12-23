using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NAudio.CoreAudioApi;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Dsp;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>One step of getting real 7.1 ready, as the Space card lists them: done, the one to do now (with its details), or still to come.</summary>
public sealed record BridgeStep(string Number, string Title, string Detail, bool Done, bool Current);

/// <summary>
/// "Real 7.1" (see <see cref="SurroundBridge"/>): the Windows output becomes VB-CABLE's CABLE Input, set up as 7.1, and
/// Lamek EQ plays its channels in 3D on the chosen headphones. Safeguards: the Windows output goes back to the
/// headphones when it is switched off, when the app closes, when it fails, and at the next start if the app was killed
/// while it ran. While it runs, the headphones' own 3D and crossfeed are left out of Equalizer APO (the bridge does the
/// 3D); their EQ, bass, vibration… stay.
/// </summary>
public sealed partial class MainViewModel
{
    private readonly SurroundBridge _bridge = new();
    private readonly DispatcherTimer _bridgeTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    /// <summary>Headphones the bridge plays on while it runs (their 3D is left out of Equalizer APO).</summary>
    private AudioDevice? _bridgeTarget;
    private SurroundSettings? _bridgeSurround;
    private bool _bridgeRetried;

    [ObservableProperty] private string _bridgeStatus = "";
    [ObservableProperty] private bool _bridgeRunning;
    [ObservableProperty] private bool _bridgeHasCable;
    [ObservableProperty] private bool _bridgeNeedsSetup;
    [ObservableProperty] private bool _bridgeIsError;
    /// <summary>The way to get it going, step by step; empty once it is on.</summary>
    [ObservableProperty] private IReadOnlyList<BridgeStep> _bridgeSteps = [];

    /// <summary>The switch on the Space card: on when the bridge plays on the device being edited.</summary>
    public bool BridgeOnHere
    {
        get => BridgeRunning && _bridgeTarget is { } t && SelectedDevice?.Device.Id == t.Id;
        set
        {
            if (value == BridgeOnHere) return;
            if (value && SelectedDevice?.Device is { } device) StartBridge(device, remember: true);
            else StopBridge(restoreOutput: true, remember: true);
        }
    }

    public bool BridgeCanStart => BridgeHasCable && !BridgeNeedsSetup;

    private void InitBridge()
    {
        _bridge.Failed += message => Application.Current?.Dispatcher.BeginInvoke(() => OnBridgeFailed(message));
        _bridgeTimer.Tick += (_, _) => UpdateBridgeStatus();
        Loc.Instance.LanguageChanged += UpdateBridgeStatus;
        if (DeviceService.Demo) { UpdateBridgeStatus(); return; }
        RefreshBridgeCable();

        // It was on: start again. If its headphones are gone, do not leave Windows playing into the cable (Lamek EQ put
        // it there). When it was off, the cable as Windows output is someone's own choice: left alone.
        if (_settings.Bridge is { Enabled: true, TargetGuid: { } guid })
        {
            if (Devices.FirstOrDefault(d => d.Device.EndpointGuid == guid) is { } target) StartBridge(target.Device, remember: false);
            else RestoreOutputFromCable(guid);
        }
        UpdateBridgeStatus();
    }

    // VB-CABLE as found at the last device change (listing every output with its name is slow: not every second).
    private string? _cableId;
    private int _cableChannels;

    private void RefreshBridgeCable()
    {
        if (DeviceService.Demo) return;
        var cable = SurroundBridge.FindCable();
        _cableId = cable?.ID;
        _cableChannels = cable is null ? 0 : SurroundBridge.MixChannels(cable);
    }

    /// <summary>Devices changed (plugged, unplugged, reconfigured): look for the cable again.</summary>
    private void OnDevicesChangedForBridge()
    {
        RefreshBridgeCable();
        UpdateBridgeStatus();
    }

    private void StartBridge(AudioDevice target, bool remember)
    {
        BridgeIsError = false;
        RefreshBridgeCable();
        if (_cableId is not { } cableId || _cableChannels < 6) { UpdateBridgeStatus(); return; }
        try
        {
            _bridgeSurround = SurroundFor(target);
            _bridge.Start(target.Id, _bridgeSurround);
            _bridgeTarget = target;
            _bridgeRetried = false;
            if (!DefaultDeviceSwitcher.TrySetDefault(cableId)) Show(Loc.T("SwitchFailed"), error: true);
            if (remember) SaveBridge(true, target.EndpointGuid);
            _bridgeTimer.Start();
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException or ArgumentException)
        {
            _bridge.Stop();
            _bridgeTarget = null;
            BridgeIsError = true;
            BridgeStatus = Loc.F("BridgeFailed", ex.Message);
            RestoreOutputFromCable(target.EndpointGuid);
            return;
        }
        BridgeRunning = true;
        Monitor.Source = target.Id; // spectrum and hearing protection listen to the headphones, not the cable
        ScheduleApply(); // write the headphones without their own 3D
        UpdateBridgeStatus();
        UpdateSpaceWarning();
    }

    private void StopBridge(bool restoreOutput, bool remember)
    {
        var target = _bridgeTarget;
        _bridge.Stop();
        _bridgeTimer.Stop();
        Monitor.Source = null;
        _bridgeTarget = null;
        BridgeRunning = false;
        if (restoreOutput) RestoreOutputFromCable(target?.EndpointGuid);
        if (remember) SaveBridge(false, target?.EndpointGuid ?? _settings.Bridge.TargetGuid);
        ScheduleApply(); // their own 3D back in Equalizer APO
        UpdateBridgeStatus();
        UpdateSpaceWarning();
    }

    /// <summary>If Windows plays into the cable, back to the headphones (or the first other output).</summary>
    private void RestoreOutputFromCable(string? targetGuid)
    {
        if (DeviceService.Demo) return;
        RefreshBridgeCable();
        if (_cableId is not { } cableId || _devices.DefaultOutputId() != cableId) return;
        var outputs = _devices.GetOutputs().Where(d => d.Id != cableId && !d.Name.Contains("VB-Audio", StringComparison.OrdinalIgnoreCase)).ToList();
        var back = outputs.FirstOrDefault(d => string.Equals(d.EndpointGuid, targetGuid, StringComparison.OrdinalIgnoreCase))
                   ?? Ordered(outputs).FirstOrDefault();
        if (back is not null) DefaultDeviceSwitcher.TrySetDefault(back.Id);
    }

    private void OnBridgeFailed(string message)
    {
        // Devices come and go (a format change, a reconnect): one more try, then give up and give the sound back.
        if (_bridgeTarget is { } target && !_bridgeRetried && Devices.Any(d => d.Device.Id == target.Id))
        {
            _bridgeRetried = true;
            try
            {
                _bridge.Start(target.Id, _bridgeSurround ?? SurroundFor(target));
                return;
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException or ArgumentException) { message = ex.Message; }
        }
        var guid = _bridgeTarget?.EndpointGuid;
        StopBridge(restoreOutput: true, remember: false);
        BridgeIsError = true;
        BridgeStatus = Loc.F("BridgeFailed", message);
        RestoreOutputFromCable(guid);
    }

    /// <summary>
    /// The output whose Windows volume reaches the ears: the default one, or with real 7.1 on, its headphones (the
    /// bridge copies the cable's volume to them, and the cable's dB scale is not theirs).
    /// </summary>
    private string? VolumeOutputId() => BridgeRunning && _bridgeTarget is { } t ? t.Id : _devices.DefaultOutputId();

    /// <summary>The 3D settings the bridge uses: those of the headphones' active profile (whatever its Space choice).</summary>
    private SurroundSettings SurroundFor(AudioDevice device) =>
        (FindDevice(device.EndpointGuid)?.ActiveProfile?.Surround ?? new SurroundSettings()) with { Enabled = true };

    /// <summary>After every apply: the bridge follows changes to its headphones' 3D settings.</summary>
    private void SyncBridgeSettings()
    {
        if (!BridgeRunning || _bridgeTarget is not { } target) return;
        var now = SurroundFor(target);
        if (now == _bridgeSurround) return;
        _bridgeSurround = now;
        _bridge.UpdateSurround(now);
    }

    /// <summary>The headphones the bridge plays on are written without their own 3D (the bridge does it).</summary>
    private AppSettings WithoutBridgeTarget3D(AppSettings s) => _bridgeTarget is not { } t || !BridgeRunning ? s : s with
    {
        Devices = s.Devices.Select(d => !string.Equals(d.EndpointGuid, t.EndpointGuid, StringComparison.OrdinalIgnoreCase) ? d : d with
        {
            Profiles = d.Profiles.Select(p => p with
            {
                Surround = p.Surround with { Enabled = false },
                Crossfeed = p.Crossfeed with { Enabled = false },
            }).ToList(),
        }).ToList(),
    };

    private void SaveBridge(bool enabled, string? guid)
    {
        _settings = _settings with { Bridge = new SurroundBridgeSettings { Enabled = enabled, TargetGuid = guid } };
        SaveSettingsOnly();
    }

    private void UpdateBridgeStatus()
    {
        BridgeHasCable = _cableId is not null;
        BridgeNeedsSetup = _cableId is not null && _cableChannels < 6;
        OnPropertyChanged(nameof(BridgeCanStart));
        OnPropertyChanged(nameof(BridgeOnHere));
        if (Editor is not null) Editor.BridgeActive = BridgeOnHere;
        UpdateBridgeSteps();
        if (BridgeIsError && !BridgeRunning) return; // keep the error visible until something changes
        BridgeStatus = BridgeRunning && _bridgeTarget is { } t
                ? (SelectedDevice?.Device.Id == t.Id
                    ? Loc.F("BridgeActive", _bridge.CableChannels, _bridge.LatencyMs, Loc.T(_bridge.Multichannel ? "BridgeGettingSurround" : "BridgeGettingStereo"))
                    : Loc.F("BridgeActiveOther", t.Name))
                : Loc.T("BridgeSwitch"); // the steps above say what to do
    }

    private void UpdateBridgeSteps()
    {
        int now = BridgeRunning ? 0 : !BridgeHasCable ? 1 : BridgeNeedsSetup ? 2 : 3;
        var steps = now == 0 ? [] : new[] { "BridgeStepInstall", "BridgeStepLayout", "BridgeStepOn" }
            .Select((key, i) => new BridgeStep($"{i + 1}", Loc.T(key), Loc.T(key + "How"), i + 1 < now, i + 1 == now)).ToArray();
        if (!steps.SequenceEqual(BridgeSteps)) BridgeSteps = steps; // called every second: leave the list alone when it is the same
    }

    [RelayCommand]
    private static void OpenSoundSettings()
    {
        try { Process.Start(new ProcessStartInfo("control.exe", "mmsys.cpl,,0") { UseShellExecute = true }); }
        catch (System.ComponentModel.Win32Exception) { }
    }

    [RelayCommand]
    private static void GetVbCable()
    {
        try { Process.Start(new ProcessStartInfo("https://vb-audio.com/Cable/") { UseShellExecute = true }); }
        catch (System.ComponentModel.Win32Exception) { }
    }

    [RelayCommand]
    private static void GetHesuvi()
    {
        try { Process.Start(new ProcessStartInfo(HesuviDownloadUrl) { UseShellExecute = true }); }
        catch (System.ComponentModel.Win32Exception) { }
    }

    [RelayCommand]
    private void RecheckBridge()
    {
        BridgeIsError = false;
        RefreshBridgeCable();
        UpdateBridgeStatus();
    }

    /// <summary>At exit: stop, give the Windows output back to the headphones; it starts again next time if it was on.</summary>
    private void DisposeBridge()
    {
        if (!BridgeRunning) return;
        var guid = _bridgeTarget?.EndpointGuid;
        _bridge.Stop();
        Monitor.Source = null;
        _bridgeTarget = null;
        BridgeRunning = false;
        RestoreOutputFromCable(guid);
    }
}
