using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Apo;
using LamekEQ.Core.Dsp;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>
/// Help when "nothing changes": a warning on the Space card when the output cannot take it (more than two channels, a
/// sample rate the 3D has no filters for, not the output that is playing…) and a diagnostic report to send.
/// Also the link from the app's name to its website.
/// </summary>
public sealed partial class MainViewModel
{
    // ───────────── Website ─────────────

    public const string WebsiteUrl = "https://hernanrodeblas-tech.github.io/lamek-eq/";
    private static readonly string[] SiteLanguages = ["es", "en", "fr", "de", "it", "pt"];

    /// <summary>The website in the app's language.</summary>
    public string WebsiteLink => WebsiteUrl + (SiteLanguages.Contains(Language) ? Language + "/" : "");
    public string WebsiteTip => Loc.F("WebsiteTip", WebsiteLink.Replace("https://", ""));

    [RelayCommand]
    private void OpenWebsite() => Updater.OpenPage(WebsiteLink);

    // ───────────── Space card: why it may not be heard ─────────────

    /// <summary>Why Space may have no effect on the output being edited, or null when nothing stands in its way.</summary>
    [ObservableProperty] private string? _spaceWarning;
    /// <summary>The warning is fixed in Windows' sound settings (format of the output).</summary>
    [ObservableProperty] private bool _spaceWarningOpensSound;

    private readonly Dictionary<string, (int Channels, int SampleRate)?> _formats = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Channels and rate of an output, asked once per device change (opening an audio client costs a few ms).</summary>
    private (int Channels, int SampleRate)? FormatOf(string id)
    {
        if (!_formats.TryGetValue(id, out var f)) _formats[id] = f = _devices.MixFormat(id);
        return f;
    }

    private void ForgetFormats() => _formats.Clear();

    private void UpdateSpaceWarning()
    {
        string? text = null;
        bool sound = false;
        if (SelectedDevice?.Device is { } device && Editor is { } editor && !editor.SpaceOff)
        {
            bool bridgeHere = BridgeRunning && _bridgeTarget?.Id == device.Id;
            var format = FormatOf(device.Id);
            if (!editor.Enabled)
                text = Loc.T("SpaceWarnProfileOff");
            else if (_apo.Installed && SelectedDevice.ApoAttached == false)
                text = Loc.T("SpaceWarnNoApo");
            else if (format is { Channels: not 2 } f)
            {
                text = Loc.F("SpaceWarnChannels", ChannelsName(f.Channels));
                sound = true;
            }
            else if (editor.Space3D && format is { } g && !SpatialIrGenerator.SupportedSampleRates.Contains(g.SampleRate))
            {
                text = Loc.F("SpaceWarnRate", g.SampleRate / 1000.0);
                sound = true;
            }
            else if (!bridgeHere && !DeviceService.Demo && _devices.DefaultOutputId() is { } playing && playing != device.Id
                     && !(BridgeRunning && playing == _cableId))
                text = Loc.T("SpaceWarnNotPlaying");
        }
        SpaceWarning = text;
        SpaceWarningOpensSound = sound;
        UpdateSpaceApps();
        UpdateChain();
    }

    /// <summary>Tells the layouts that sum things up how everything stands.</summary>
    private void UpdateChain()
    {
        var p = Editor?.ToProfile();
        Dashboard.Chain.Describe(p, BridgeOnHere, Editor?.LikeNotice, Editor?.FidelityNotice ?? Editor?.BassNotice ?? Editor?.HapticNotice, SpaceWarning, Editor?.LevelNotice);
        Dashboard.Index.Describe(p, BridgeOnHere,
            id => id switch
            {
                "Headphones" => Editor?.LikeNotice, "Mode" => Editor?.FidelityNotice, "Bass" => Editor?.BassNotice, "Haptic" => Editor?.HapticNotice,
                "Surround" => SpaceWarning, "Level" => Editor?.LevelNotice, _ => null,
            },
            id => id switch { "Analyzer" => Analyzer?.Enabled, "Hearing" => Hearing?.Enabled, "Microphone" => Microphone?.Enabled, "AutoSwitch" => AutoSwitch?.Enabled, "Hotkeys" => Hotkeys?.Enabled, _ => null });
        Dashboard.Panel.Describe(Editor, p, BridgeOnHere);
    }

    private static string ChannelsName(int channels) => channels switch
    {
        1 => "mono",
        6 => "5.1",
        8 => "7.1",
        _ => Loc.F("ChannelsCount", channels),
    };

    // ───────────── Diagnostic report ─────────────

    [ObservableProperty] private string _diagnosticsStatus = "";

    /// <summary>
    /// Writes a plain-text report (versions, Equalizer APO, every output with its format and settings, and what Lamek EQ
    /// wrote for Equalizer APO) to the desktop and the clipboard, for the user to send when something does not work.
    /// The user's own folder is shown as %USERPROFILE%; nothing is sent anywhere by the app.
    /// </summary>
    [RelayCommand]
    private void CreateDiagnostics()
    {
        string text;
        try { text = BuildDiagnostics(); }
        catch (Exception ex) { text = "Lamek EQ diagnostics failed: " + ex; }
        text = WithoutHearingFit(text);
        text = Redact(text);

        string? path = null;
        try
        {
            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (string.IsNullOrEmpty(desktop)) desktop = SettingsStore.DefaultDirectory;
            path = Path.Combine(desktop, $"LamekEQ-diagnostico-{DateTime.Now:yyyyMMdd-HHmm}.txt");
            File.WriteAllText(path, text, new UTF8Encoding(true));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { path = null; }

        bool copied = false;
        try { Clipboard.SetText(text); copied = true; }
        catch (Exception ex) when (ex is COMException or ExternalException) { }

        DiagnosticsStatus = path is not null
            ? Loc.F(copied ? "DiagSavedCopied" : "DiagSaved", Path.GetFileName(path))
            : copied ? Loc.T("DiagCopied") : Loc.T("DiagFailed");
        if (path is not null)
            try { Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true }); }
            catch (System.ComponentModel.Win32Exception) { }
    }

    /// <summary>The EQ lines of a hearing fit say something about someone's hearing: they are left out of the report.</summary>
    private string WithoutHearingFit(string text)
    {
        var personal = _settings.Devices.SelectMany(d => d.Profiles).Where(p => p.HearingFit is not null)
            .SelectMany(p => p.HearingFit!.FiltersLeft.Concat(p.HearingFit.FiltersRight)).Select(f => f.ToApoLine()).ToHashSet();
        return personal.Count == 0 ? text : string.Join(Environment.NewLine,
            text.Split(["\r\n", "\n"], StringSplitOptions.None).Select(l => personal.Contains(l.Trim()) ? "(hearing fit: left out)" : l));
    }

    /// <summary>The user's profile folder and account name never leave in the report.</summary>
    private static string Redact(string text)
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (profile.Length > 3) text = text.Replace(profile, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
        var user = Environment.UserName;
        if (user.Length > 2) text = text.Replace(user, "<user>", StringComparison.OrdinalIgnoreCase);
        return text;
    }

    private string BuildDiagnostics()
    {
        var sb = new StringBuilder();
        void Line(string s = "") => sb.AppendLine(s);

        Line("Lamek EQ — informe de diagnóstico / diagnostic report");
        Line($"Fecha / date: {DateTime.Now:yyyy-MM-dd HH:mm}");
        Line($"Lamek EQ {Updater.CurrentVersionText} ({(Updater.IsInstalledCopy ? "installer" : "portable/ZIP or dev")}), {RuntimeInformation.ProcessArchitecture}");
        Line($"Windows: {RuntimeInformation.OSDescription}");
        Line($"UI: {Language}, theme {Theme}, view {Dashboard.Layout.ToString().ToLowerInvariant()} (opens with {Dashboard.DefaultLayout.ToString().ToLowerInvariant()})");
        Line();

        Line("== Equalizer APO ==");
        Line($"Installed: {_apo.Installed}");
        Line($"InstallPath: {_apo.InstallPath ?? "-"}");
        Line($"ConfigPath: {_apo.ConfigPath ?? "-"}");
        if (_writer is { } w)
        {
            Line($"config.txt includes Lamek EQ: {SafeBool(w.IsIncluded)}; old OpenAural line: {SafeBool(w.HasLegacyInclude)}; other settings in config.txt: {SafeBool(w.HasForeignSettings)}");
            Line($"Needs setup (button in the app): {ApoNeedsSetup}");
            Line($"Main file: {w.MainFile} — {FileInfoText(w.MainFile)}");
            try
            {
                var plugins = Directory.Exists(w.OurDirectory) ? Directory.GetFiles(w.OurDirectory, "LamekEQDsp-*.dll").Select(Path.GetFileName) : [];
                Line($"DSP plugin deployed: {string.Join(", ", plugins.DefaultIfEmpty("none"))}; next to the app: {File.Exists(PluginSourcePath)}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Line("DSP plugin: " + ex.Message); }
        }
        Line($"HeSuVi switched on in config.txt (stacks on our 3D): {HesuviActive}");
        Line($"Status shown: {ApoStatus}");
        Line();

        Line("== Windows output ==");
        var defaultId = _devices.DefaultOutputId();
        Line($"Default (playing): {_devices.GetOutputs().FirstOrDefault(d => d.Id == defaultId)?.Name ?? "-"}");
        Line($"Real 7.1: running={BridgeRunning}, target={_bridgeTarget?.Name ?? "-"}, cable={(_cableId is null ? "not found" : _cableChannels + " ch")}, status: {BridgeStatus}");
        Line($"Space warning on the card: {SpaceWarning ?? "none"}");
        Line();

        Line("== Outputs ==");
        foreach (var d in OutputDevices(includeHidden: true))
        {
            var f = _devices.MixFormat(d.Id);
            bool? apo = !_apo.Installed ? null : DeviceService.Demo ? true : ApoLocator.IsAttachedTo(d.EndpointGuid);
            Line($"- {d.Name}{(d.Id == defaultId ? "  [PLAYING]" : "")}{(SelectedDevice?.Device.Id == d.Id ? "  [EDITING]" : "")}{(_hiddenDevices.Contains(d.EndpointGuid) ? "  [hidden]" : "")}");
            Line($"    id …{d.EndpointGuid[^Math.Min(13, d.EndpointGuid.Length)..]}  format: {(f is { } x ? $"{x.Channels} ch, {x.SampleRate} Hz" : "unknown")}  Equalizer APO: {(apo is null ? "?" : apo.Value ? "yes" : "NO")}");
            var p = FindDevice(d.EndpointGuid)?.ActiveProfile;
            if (p is null) { Line("    no profile"); continue; }
            Line($"    profile \"{p.Name}\": effects {(p.Enabled ? "on" : "OFF")}, mode {p.Mode}, bass {(p.Bass.Enabled ? p.Bass.GainDb + " dB" : "off")}, bands {p.CustomFilters.Count}, AutoEQ {(p.AutoEq is { Enabled: true } a ? a.Name : "off")}");
            var s = p.Surround;
            Line($"    space: {(s.Enabled ? "3D" : p.Crossfeed.Enabled ? "crossfeed" : "off")}"
                 + (s.Enabled ? $" (layout {(s.Upmix71 ? "7.1" : s.Upmix51 ? "5.1" : "stereo")}, head {s.HrtfName ?? "model"}, width {s.Width:0.00}, room {s.Room:0.00} {s.RoomType})" : "")
                 + (p.Crossfeed.Enabled && !s.Enabled ? $" (strength {p.Crossfeed.Strength:0.00})" : ""));
            Line($"    haptic {(p.HapticActive ? "on" : "off")}, dialogue {(p.DialogueActive ? "on" : "off")}, loudness {(p.Loudness.Enabled ? "on" : "off")}, plugin needed {p.UsesDspPlugin}");
        }
        Line();

        Line("== Microphone ==");
        Line($"enabled={_settings.Microphone.Enabled}, device={_settings.Microphone.DisplayName ?? "-"}");
        Line();

        if (_writer is { } writer)
        {
            AppendFile(sb, "lamekeq.txt (what Lamek EQ gives Equalizer APO)", writer.MainFile);
            if (_apo.ConfigPath is { } cfg) AppendFile(sb, "config.txt (Equalizer APO's main file)", Path.Combine(cfg, "config.txt"));
        }
        return sb.ToString();
    }

    private static string SafeBool(Func<bool> f)
    {
        try { return f() ? "yes" : "no"; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return "? (" + ex.Message + ")"; }
    }

    private static string FileInfoText(string path)
    {
        try
        {
            var i = new FileInfo(path);
            return i.Exists ? $"{i.Length} bytes, written {i.LastWriteTime:yyyy-MM-dd HH:mm:ss}" : "MISSING";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return ex.Message; }
    }

    private static void AppendFile(StringBuilder sb, string title, string path)
    {
        sb.AppendLine($"== {title} ==");
        try
        {
            var lines = File.ReadAllLines(path);
            foreach (var l in lines.Take(400)) sb.AppendLine(l.Length > 300 ? l[..300] + "…" : l); // plugin settings are long base64
            if (lines.Length > 400) sb.AppendLine($"… ({lines.Length - 400} more lines)");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { sb.AppendLine("(" + ex.Message + ")"); }
        sb.AppendLine();
    }
}

public sealed partial class MainViewModel
{
    // ───────────── HeSuVi switched on by its own program ─────────────

    /// <summary>
    /// HeSuVi's own Include is active in config.txt: its virtualisation runs on every output on top of Lamek EQ's 3D
    /// (Lamek EQ only uses HeSuVi files as head and room profiles). Shown as a banner with a one-click switch-off.
    /// </summary>
    [ObservableProperty] private bool _hesuviActive;

    private static bool SafeHesuvi(ApoConfigWriter writer)
    {
        try { return writer.HasActiveHesuvi(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    [RelayCommand]
    private void DisableHesuvi()
    {
        if (_writer is null) return;
        try
        {
            _writer.DisableHesuvi();
            Show(Loc.T("HesuviDisabled"), error: false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Show(Loc.F("HesuviDisableFailed", ex.Message), error: true); }
        RefreshApo();
    }
}

public sealed partial class MainViewModel
{
    // ───────────── Space card: which apps sound with the effect right now ─────────────

    /// <summary>"With effect now: Brave, Spotify" — the programs playing through the output the 3D/crossfeed is on.</summary>
    [ObservableProperty] private string _spaceAppsText = "";
    private System.Windows.Threading.DispatcherTimer? _spaceAppsTimer;

    /// <summary>Every 2 s while the window is on screen (the Mixer's on-screen flag): cheap, one session list.</summary>
    public void UpdateSpaceApps()
    {
        _spaceAppsTimer ??= CreateSpaceAppsTimer();
        if (SelectedDevice?.Device is not { } device || Editor is not { } editor || (editor.SpaceOff && !editor.BridgeActive))
        {
            SpaceAppsText = "";
            return;
        }
        // With real 7.1 the apps play into the cable, and the bridge does the 3D from there.
        var id = editor.BridgeActive && _cableId is { } cable ? cable : device.Id;
        var apps = AppAudioSessions.PlayingOn(id);
        SpaceAppsText = apps.Count == 0 ? Loc.T("SpaceAppsNone") : Loc.F("SpaceApps", string.Join(", ", apps));
    }

    private System.Windows.Threading.DispatcherTimer CreateSpaceAppsTimer()
    {
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += (_, _) => { if (Mixer.Active) UpdateSpaceApps(); };
        timer.Start();
        return timer;
    }
}
