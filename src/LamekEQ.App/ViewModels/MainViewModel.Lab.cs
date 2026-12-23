using System.IO;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>A window of the lab: works on one output, and changes what Equalizer APO applies to it while it is open.</summary>
public interface ILabViewModel : IDisposable { }

/// <summary>
/// The lab (card "Lab"): the hearing fit, the blind comparison and the 3D stage. All of them write a temporary version of
/// the output's profile for Equalizer APO while they run; the saved settings never change until the user applies a result.
/// </summary>
public sealed partial class MainViewModel
{
    public event Action<ILabViewModel>? LabRequested;

    /// <summary>What Equalizer APO gets for one output instead of its active profile (null: nothing is being tested).</summary>
    private (string Guid, Func<Profile, Profile> Change)? _testOverride;

    /// <summary>
    /// Writes one output with a changed profile until called again with null. The task ends when Equalizer APO's file is
    /// written. The change is made to the active profile each time, so what is edited meanwhile in the main window counts.
    /// </summary>
    public Task SetTestOverride(string? endpointGuid, Func<Profile, Profile>? change = null)
    {
        if (endpointGuid is null && _testOverride is null) return Task.CompletedTask;
        _testOverride = endpointGuid is null || change is null ? null : (endpointGuid, change);
        return ApplyAsync();
    }

    private AppSettings WithTestOverride(AppSettings s)
    {
        if (_testOverride is not { } t) return s;
        bool Same(DeviceProfile d) => string.Equals(d.EndpointGuid, t.Guid, StringComparison.OrdinalIgnoreCase);
        var devices = s.Devices.Any(Same) ? s.Devices : [.. s.Devices, new DeviceProfile { EndpointGuid = t.Guid }];
        return s with
        {
            Devices = devices.Select(d => Same(d) ? d with { Profiles = [t.Change(d.ActiveProfile ?? new Profile())], ActiveProfileId = null } : d).ToList(),
        };
    }

    /// <summary>Exists while Equalizer APO's file holds a test's sound instead of the user's.</summary>
    private static string TestMarkPath => Path.Combine(SettingsStore.DefaultDirectory, "test-running");

    private static void TestMark(bool on)
    {
        try { if (on) File.WriteAllText(TestMarkPath, ""); else File.Delete(TestMarkPath); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>The output being edited, if the lab can work on it (real 7.1 takes the sound another way).</summary>
    private AudioDevice? LabDevice()
    {
        if (Editor is null || SelectedDevice?.Device is not { } device) return null;
        if (!BridgeOnHere) return device;
        Show(Loc.T("LabBridge"), error: true);
        return null;
    }

    [RelayCommand]
    private void OpenEarFit()
    {
        if (LabDevice() is { } d) LabRequested?.Invoke(new EarFitViewModel(d, Editor!, SetTestOverride, () => _devices.VolumeDb(d.Id)));
    }

    /// <summary>Comparing depends on Equalizer APO: without it both versions would sound the same, and the verdict would be false.</summary>
    private AudioDevice? CompareDevice()
    {
        if (LabDevice() is not { } d) return null;
        if (_apo.Installed && !ApoNeedsSetup && SelectedDevice?.ApoAttached != false) return d;
        Show(Loc.T("BlindNoApo"), error: true);
        return null;
    }

    [RelayCommand]
    private void OpenTaste()
    {
        if (CompareDevice() is { } d) LabRequested?.Invoke(new TasteViewModel(d, Editor!, SetTestOverride));
    }

    [RelayCommand]
    private void OpenBlindTest()
    {
        if (CompareDevice() is not { } d) return;
        LabRequested?.Invoke(new BlindTestViewModel(d, ProfilesOf(d).Profiles, Editor!.ToProfile(), SetTestOverride, id => ActivateProfile(d, id)));
    }

    [RelayCommand]
    private void OpenStage()
    {
        if (LabDevice() is { } d) LabRequested?.Invoke(new StageViewModel(d, Editor!, SetTestOverride));
    }
}
