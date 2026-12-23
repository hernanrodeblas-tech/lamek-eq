using System.IO;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>
/// One line of the assistant's set-up check: what was checked, whether it is fine, and the way to fix it. An optional one is an
/// extra that opens more features: without it nothing is wrong.
/// </summary>
public sealed record SetupCheck(string Title, string Detail, bool Ok, bool Blocking, string? ActionText, ICommand? Action, bool Optional = false);

/// <summary>
/// The first-start assistant (WelcomeWindow) and the guided tour: what they need from the main view model — the set-up
/// check, the choices they apply (cards, layout, the playing output's mode) and whether they are still due.
/// </summary>
public sealed partial class MainViewModel
{
    /// <summary>true = done or skipped; false = due (new install); null = an update from before the assistant existed.</summary>
    private bool? _welcomeDone;

    /// <summary>Show the assistant at start: a new install that has not finished it (LAMEKEQ_WELCOME=1 forces it, for testing).</summary>
    public bool WelcomeDue => Environment.GetEnvironmentVariable("LAMEKEQ_WELCOME") == "1" || (!DeviceService.Demo && _welcomeDone == false);

    /// <summary>The assistant was finished or skipped: not shown again on its own (Settings can start it).</summary>
    public void MarkWelcomeDone()
    {
        _welcomeDone = true;
        SaveUi();
    }

    public event Action? WelcomeRequested;
    public event Action? TourRequested;

    /// <summary>Settings → "Run the start assistant again".</summary>
    [RelayCommand]
    private void OpenWelcome() => WelcomeRequested?.Invoke();

    public void StartTour() => TourRequested?.Invoke();

    /// <summary>Everything Lamek EQ needs to be heard, in the order it matters, each with its fix.</summary>
    public IReadOnlyList<SetupCheck> SetupChecks()
    {
        RefreshApo();
        ForgetFormats();
        var list = new List<SetupCheck>();
        list.Add(new SetupCheck(Loc.T("CheckApoTitle"), Loc.T(_apo.Installed ? "CheckApoOk" : "CheckApoMissing"), _apo.Installed, true,
            _apo.Installed ? null : Loc.T("DownloadApo"), OpenApoDownloadCommand));
        if (_apo.Installed)
            list.Add(new SetupCheck(Loc.T("CheckConnectTitle"), Loc.T(ApoNeedsSetup ? "CheckConnectMissing" : "CheckConnectOk"), !ApoNeedsSetup, true,
                ApoNeedsSetup ? Loc.T("ConnectApo") : null, SetupApoCommand));

        if (DefaultOutput() is { } output)
        {
            bool? attached = !_apo.Installed ? null : DeviceService.Demo ? true : ApoLocator.IsAttachedTo(output.EndpointGuid);
            if (_apo.Installed)
                list.Add(new SetupCheck(Loc.F("CheckOutputTitle", output.Name), Loc.T(attached == true ? "CheckOutputOk" : "CheckOutputMissing"),
                    attached == true, true, attached == true ? null : Loc.T("OpenDeviceSelector"), OpenDeviceSelectorCommand));
            var format = FormatOf(output.Id);
            bool stereo = format is null or { Channels: 2 };
            list.Add(new SetupCheck(Loc.T("CheckStereoTitle"),
                stereo ? Loc.T("CheckStereoOk") : Loc.F("CheckStereoNot", ChannelsName(format!.Value.Channels)),
                stereo, false, stereo ? null : Loc.T("BridgeOpenSound"), OpenSoundSettingsCommand));
        }
        else list.Add(new SetupCheck(Loc.T("CheckNoOutputTitle"), Loc.T("CheckNoOutput"), false, true, null, null));

        if (HesuviActive)
            list.Add(new SetupCheck(Loc.T("CheckHesuviTitle"), Loc.T("HesuviActiveBanner"), false, false, Loc.T("HesuviDisable"), DisableHesuviCommand));

        bool plugin = File.Exists(PluginSourcePath);
        list.Add(new SetupCheck(Loc.T("CheckPluginTitle"), Loc.T(plugin ? "CheckPluginOk" : "CheckPluginMissing"), plugin, false, null, null));

        // The extras: what each one is for, as in the installer (whoever uses the portable ZIP has not seen it).
        RecheckBridge();
        list.Add(new SetupCheck(Loc.T("CheckCableTitle"), Loc.T(BridgeHasCable ? "CheckCableOk" : "CheckCableMissing"), BridgeHasCable, false,
            BridgeHasCable ? null : Loc.T("BridgeGetCable"), GetVbCableCommand, Optional: true));
        bool hesuvi = LamekEQ.Core.Dsp.HesuviHrir.FindInstalled(_apo.ConfigPath).Count > 0;
        list.Add(new SetupCheck(Loc.T("CheckHeadsTitle"), Loc.T(hesuvi ? "CheckHeadsOk" : "CheckHeadsMissing"), hesuvi, false,
            hesuvi ? null : Loc.T("HesuviGet"), GetHesuviCommand, Optional: true));
        return list;
    }

    /// <summary>The cards to show to begin with.</summary>
    public void ApplyWelcomeCards(ISet<string> visibleCards)
    {
        Dashboard.ShowOnly(visibleCards);
        SaveUi();
    }

    public void ShowWelcomeGraph()
    {
        Dashboard.GraphCard.Visible = Dashboard.AnalyzerCard.Visible = true;
        SaveUi();
    }

    /// <summary>Guided path: the playing output in front, its mode, and the headphones model already searched for.</summary>
    public void ApplyWelcomeGuided(SoundMode mode, string? headphones)
    {
        if (Devices.FirstOrDefault(d => d.IsDefault) is { } playing) SelectedDevice = playing;
        SetDefaultDeviceMode(mode);
        if (string.IsNullOrWhiteSpace(headphones) || Editor is not { } editor) return;
        editor.SearchText = headphones.Trim();
        Dashboard.Panel.Choose("Headphones"); // the cockpit has the results open under the tiles
    }
}
