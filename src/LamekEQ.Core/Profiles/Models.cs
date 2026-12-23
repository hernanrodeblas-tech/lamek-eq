using System.Text.Json.Serialization;
using LamekEQ.Core.Dsp;

namespace LamekEQ.Core.Profiles;

/// <summary>Bass booster: a low shelf with adjustable corner and amount.</summary>
public sealed record BassSettings
{
    public bool Enabled { get; init; }
    /// <summary>Boost in dB (0..15).</summary>
    public double GainDb { get; init; } = 6;
    /// <summary>Shelf corner frequency in Hz (40..200).</summary>
    public double FrequencyHz { get; init; } = 90;
    /// <summary>
    /// Dynamic: the shelf runs in the Lamek EQ DSP plugin and gives way when the track already has plenty of bass
    /// (full boost on thin tracks, none on bass-heavy ones), so it never booms or overdrives.
    /// </summary>
    public bool Dynamic { get; init; }
}

/// <summary>
/// Psychoacoustic bass (Lamek EQ DSP plugin): harmonics of the deep bass, which the ear reads as the fundamental,
/// so bass sounds deeper and punchier, also at low volume and on drivers that roll off.
/// </summary>
public sealed record VirtualBassSettings
{
    public bool Enabled { get; init; }
    /// <summary>0..1.</summary>
    public double Amount { get; init; } = 0.5;
    /// <summary>Bass below this frequency (40..160 Hz) gets harmonics.</summary>
    public double FrequencyHz { get; init; } = 100;
}

/// <summary>
/// Loudness compensation (Equalizer APO's own LoudnessCorrection, which follows the Windows volume): below the
/// reference volume the bass and treble are kept while the midrange goes down, as the ear's equal-loudness
/// contours ask for; above it, the bass is trimmed.
/// </summary>
public sealed record LoudnessSettings
{
    public bool Enabled { get; init; }
    /// <summary>Windows volume of this device, in dB (≤ 0), at which the sound stays flat: the usual listening volume.</summary>
    public int ReferenceDb { get; init; }
    /// <summary>0..1 strength of the correction.</summary>
    public double Amount { get; init; } = 0.5;
}

/// <summary>Speaker-like crossfeed for headphones (see <see cref="Crossfeed"/>). Not combined with the 3D virtualiser.</summary>
public sealed record CrossfeedSettings
{
    public bool Enabled { get; init; }
    /// <summary>0..1, from a subtle −12 dB feed to the classic −4.5 dB.</summary>
    public double Strength { get; init; } = 0.5;
}

/// <summary>
/// Dialogue clarity: lifts the voice band of the centre (mid) signal, where film and series dialogue sits, and pulls the
/// ambience (side) back a little in that band. Stereo outputs only.
/// </summary>
public sealed record DialogueSettings
{
    public bool Enabled { get; init; }
    /// <summary>
    /// 0..1: up to +6 dB on the centre and −2 dB on the sides around 2.5 kHz. Lifting the centre also narrows the image
    /// in that band (a hard-panned sound leaks to the other side at about −12 dB at 50 %), so the range stays moderate.
    /// </summary>
    public double Amount { get; init; } = 0.5;

    public const double CenterHz = 2500, Q = 0.6;
    [JsonIgnore] public double MidGainDb => Math.Round(6 * Math.Clamp(Amount, 0, 1), 2);
    [JsonIgnore] public double SideGainDb => Math.Round(-2 * Math.Clamp(Amount, 0, 1), 2);
}

/// <summary>Treble exciter (Lamek EQ DSP plugin): harmonics of the treble above a corner, for more air and detail.</summary>
public sealed record ExciterSettings
{
    public bool Enabled { get; init; }
    /// <summary>0..1.</summary>
    public double Amount { get; init; } = 0.4;
    /// <summary>Treble above this frequency (2..8 kHz) gets harmonics.</summary>
    public double FrequencyHz { get; init; } = 4000;
}

/// <summary>
/// Vibration for headphones with haptic drivers (Skullcandy Crusher and similar): they shake with the deep bass, so
/// Lamek EQ reinforces the band they react to (Lamek EQ DSP plugin). The headphones' own slider still applies.
/// Defaults: a Skullcandy Crusher Evo as measured with the vibration test (15–80 Hz, peak 48 Hz); KZ Vibe X sit higher
/// (about 80–100 Hz, peak 90).
/// </summary>
public sealed record HapticSettings
{
    public bool Enabled { get; init; }
    /// <summary>0..1: up to about +14 dB in the vibration band.</summary>
    public double Amount { get; init; } = 0.5;
    /// <summary>Where the vibration is strongest: the peak of the range (15..150 Hz; the vibration test finds it).</summary>
    public double FrequencyHz { get; init; } = 48;
    /// <summary>Start of the range the vibration acts on (below the peak); it fades from the peak towards here.</summary>
    public double LowHz { get; init; } = 15;
    /// <summary>End of that range (above the peak).</summary>
    public double HighHz { get; init; } = 80;
    /// <summary>0..1: sub-octave generated from the octave above, so music with little deep bass still shakes.</summary>
    public double Synth { get; init; } = 0.3;
    /// <summary>0..1: only the onsets (kicks, explosions) shake; a held bass note does not.</summary>
    public double Punch { get; init; }
    /// <summary>The sound mode scales it: full for Movie, Game and Custom, less for Music and Taste, none for Voice and Fidelity.</summary>
    public bool FollowMode { get; init; } = true;

    public const double MinHz = 15, MaxHz = 150;

    /// <summary>Low, peak and high, clamped to 15..150 Hz and ordered (low ≤ peak ≤ high).</summary>
    public (double Low, double Peak, double High) Range()
    {
        double peak = Math.Clamp(FrequencyHz, MinHz, MaxHz);
        return (Math.Clamp(Math.Min(LowHz, peak), MinHz, MaxHz), peak, Math.Clamp(Math.Max(HighHz, peak), MinHz, MaxHz));
    }

    public static double ModeFactor(SoundMode mode) => mode switch
    {
        SoundMode.Music or SoundMode.Taste => 0.7,
        SoundMode.Voice or SoundMode.Fidelity => 0,
        _ => 1,
    };

    /// <summary>Amount actually sent to the plugin for a profile in <paramref name="mode"/>.</summary>
    public double EffectiveAmount(SoundMode mode) =>
        Enabled ? Math.Clamp(Amount, 0, 1) * (FollowMode ? ModeFactor(mode) : 1) : 0;
}

/// <summary>Volume above 100 %: gain into Lamek EQ's look-ahead limiter, so it never clips.</summary>
public sealed record VolumeBoostSettings
{
    public bool Enabled { get; init; }
    /// <summary>0..12 dB.</summary>
    public double GainDb { get; init; } = 6;
}

/// <summary>Night mode: a leveller that turns loud passages down and quiet ones (dialogue) up.</summary>
public sealed record NightModeSettings
{
    public bool Enabled { get; init; }
    /// <summary>0..1.</summary>
    public double Amount { get; init; } = 0.5;
}

/// <summary>
/// Headphone correction: either a ready-made AutoEQ result, or a fit computed by Lamek EQ from a
/// squig.link measurement (then <see cref="Origin"/> is <see cref="SquigOrigin"/> and the squig fields are set).
/// </summary>
public sealed record AutoEqSelection
{
    public const string AutoEqOrigin = "AutoEQ";
    public const string SquigOrigin = "squig.link";

    public required string Name { get; init; }
    /// <summary>Who measured it (AutoEQ source or squig.link reviewer).</summary>
    public required string Source { get; init; }
    /// <summary>AutoEQ: path below results/, e.g. "oratory1990/over-ear/Sennheiser HD 600". squig.link: the measurement file name.</summary>
    public required string Path { get; init; }
    public List<EqFilter> Filters { get; init; } = [];
    public bool Enabled { get; init; } = true;

    public string Origin { get; init; } = AutoEqOrigin;
    /// <summary>squig.link: the reviewer database URL (ends with "/") and its type ("IEMs", "5128"…).</summary>
    public string? DatabaseUrl { get; init; }
    public string? DatabaseType { get; init; }
    /// <summary>squig.link: target curve name and weighted RMS deviation from it before and after correction.</summary>
    public string? Target { get; init; }
    public double? ErrorBeforeDb { get; init; }
    public double? ErrorAfterDb { get; init; }

    /// <summary>squig.link: when several reviewers' measurements are averaged, all of them (including the main one).</summary>
    public List<SquigMeasurementRef>? Averaged { get; init; }

    /// <summary>
    /// Per-ear correction: when set, <see cref="Filters"/> corrects the left ear and this list the right one, and
    /// <see cref="RightMinusLeftDb"/> is the measured level difference between the channels (midrange).
    /// </summary>
    public List<EqFilter>? FiltersRight { get; init; }
    public double RightMinusLeftDb { get; init; }

    /// <summary>Imitation: these headphones are corrected towards how another model measures, instead of a target curve.</summary>
    public SoundsLike? Like { get; init; }

    /// <summary>What the correction aims at: the imitated model or the target curve.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? AimName => Like?.Name ?? Target;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsPerEar => FiltersRight is not null;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsSquig => Origin == SquigOrigin;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsAveraged => Averaged is { Count: > 1 };
}

/// <summary>Enough to download a squig.link measurement again.</summary>
public sealed record SquigMeasurementRef(string SiteName, string DatabaseType, string DatabaseUrl, string File);

/// <summary>Another model whose sound is imitated, and the measurement of it that is used.</summary>
public sealed record SoundsLike(string Name, SquigMeasurementRef Measurement);

/// <summary>Everything applied to one output device.</summary>
public sealed record Profile
{
    /// <summary>Stable id, so a profile can be renamed and still be the active one.</summary>
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Name { get; init; } = "Profile";
    public bool Enabled { get; init; } = true;
    public AutoEqSelection? AutoEq { get; init; }
    /// <summary>EQ fitted to the listener's own ears (hearing test); personal, so exported profiles leave it out.</summary>
    public LamekEQ.Core.Lab.HearingFit? HearingFit { get; init; }
    /// <summary>User's own parametric bands, applied after AutoEQ.</summary>
    public List<EqFilter> CustomFilters { get; init; } = [];
    public BassSettings Bass { get; init; } = new();
    public VirtualBassSettings VirtualBass { get; init; } = new();
    public SurroundSettings Surround { get; init; } = new();
    public CrossfeedSettings Crossfeed { get; init; } = new();
    public LoudnessSettings Loudness { get; init; } = new();
    public VolumeBoostSettings Boost { get; init; } = new();
    public NightModeSettings Night { get; init; } = new();
    public DialogueSettings Dialogue { get; init; } = new();
    public ExciterSettings Exciter { get; init; } = new();
    public HapticSettings Haptic { get; init; } = new();
    /// <summary>Listening mode layered on top (voicing EQ; its bass and 3D values are copied in when chosen).</summary>
    [JsonIgnore] public SoundMode Mode { get; init; } = SoundMode.Custom;
    // "Taste" is saved apart: versions before 1.1.0 do not know it, and a value they do not know makes them drop the whole file.
    [JsonInclude, JsonPropertyName("mode")] private SoundMode SavedMode { get => Mode == SoundMode.Taste ? SoundMode.Custom : Mode; init { if (Mode != SoundMode.Taste) Mode = value; } }
    [JsonInclude, JsonPropertyName("tasteMode"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] private bool SavedTaste { get => Mode == SoundMode.Taste; init { if (value) Mode = SoundMode.Taste; } }
    /// <summary>The listener's own tone, applied in mode <see cref="SoundMode.Taste"/>.</summary>
    public TasteSettings Taste { get; init; } = new();
    /// <summary>EQ of the current mode.</summary>
    [JsonIgnore]
    public IReadOnlyList<EqFilter> Voicing => Mode == SoundMode.Taste ? Taste.Filters : SoundModes.Voicing(Mode);
    /// <summary>Left/right balance in dB: positive turns the left channel down, negative the right one.</summary>
    public double BalanceDb { get; init; }
    /// <summary>Extra user gain in dB applied on top of the automatic anti-clipping preamp (≤ 0 recommended).</summary>
    public double ExtraPreampDb { get; init; }

    /// <summary>All enabled filters in processing order (for the left ear when the correction is per-ear).</summary>
    public IEnumerable<EqFilter> ActiveFilters() => ActiveFilters(Ear.Left);

    /// <summary>All enabled filters one ear hears, in processing order.</summary>
    public IEnumerable<EqFilter> ActiveFilters(Ear ear) => CorrectionFilters(ear).Concat(SharedFilters());

    /// <summary>What corrects one ear: the headphone correction (the same list for both unless it is per-ear), then the listener's own fit.</summary>
    public IEnumerable<EqFilter> CorrectionFilters(Ear ear)
    {
        IEnumerable<EqFilter> list = AutoEq is not { Enabled: true } ? []
            : ear == Ear.Right && AutoEq.FiltersRight is { } right ? right : AutoEq.Filters;
        if (HearingFit is { Enabled: true } fit) list = list.Concat(fit.Filters(ear == Ear.Right));
        return list.Where(f => f.Enabled);
    }

    /// <summary>Filters applied identically to both ears: own bands, mode voicing, bass boost.</summary>
    /// <param name="withoutBassShelf">Leave the bass shelf out (it runs in the DSP plugin when dynamic).</param>
    public IEnumerable<EqFilter> SharedFilters(bool withoutBassShelf = false)
    {
        foreach (var f in CustomFilters.Where(f => f.Enabled)) yield return f;
        foreach (var f in Voicing) yield return f;
        if (Bass.Enabled && Bass.GainDb != 0 && !withoutBassShelf)
            yield return new EqFilter(FilterType.LowShelf, Bass.FrequencyHz, Bass.GainDb, 0.707);
    }

    /// <summary>
    /// Channel gains in dB (≤ 0): the balance setting plus, for a per-ear correction, evening out the measured level
    /// difference by turning the louder side down.
    /// </summary>
    public (double Left, double Right) ChannelGainsDb()
    {
        double left = Math.Min(0, -BalanceDb), right = Math.Min(0, BalanceDb);
        if (AutoEq is { Enabled: true, IsPerEar: true } a)
        {
            if (a.RightMinusLeftDb > 0) right -= a.RightMinusLeftDb;
            else left += a.RightMinusLeftDb;
        }
        return (left, right);
    }

    /// <summary>Whether the two channels get different processing (per-ear correction, the listener's fit or balance).</summary>
    public bool HasChannelDifferences => ChannelGainsDb() != (0, 0) || AutoEq is { Enabled: true, IsPerEar: true }
        || (HearingFit is { Enabled: true } fit && !fit.FiltersLeft.SequenceEqual(fit.FiltersRight));

    /// <summary>Crossfeed is applied only when the 3D virtualiser is off (both shape the stereo image).</summary>
    [JsonIgnore]
    public bool CrossfeedActive => Crossfeed.Enabled && !Surround.Enabled;

    /// <summary>The bass boost runs dynamically in the DSP plugin instead of as a fixed shelf in Equalizer APO.</summary>
    [JsonIgnore]
    public bool DynamicBassActive => Bass is { Enabled: true, Dynamic: true, GainDb: > 0 };

    [JsonIgnore]
    public bool VirtualBassActive => VirtualBass is { Enabled: true, Amount: > 0 };

    [JsonIgnore]
    public bool ExciterActive => Exciter is { Enabled: true, Amount: > 0 };

    [JsonIgnore]
    public bool HapticActive => Haptic.EffectiveAmount(Mode) > 0;

    /// <summary>Not in Voice mode, which brings the voices forward itself.</summary>
    [JsonIgnore]
    public bool DialogueActive => Dialogue is { Enabled: true, Amount: > 0 } && Mode != SoundMode.Voice;

    /// <summary>Whether the Lamek EQ DSP plugin (boost, night mode, dynamic or psychoacoustic bass) is needed.</summary>
    [JsonIgnore]
    public bool UsesDspPlugin =>
        (Boost.Enabled && Boost.GainDb > 0) || (Night.Enabled && Night.Amount > 0) || DynamicBassActive || VirtualBassActive || ExciterActive || HapticActive;
}

/// <summary>A Windows render endpoint with its profiles (e.g. one per pair of IEMs on the same adapter).</summary>
public sealed record DeviceProfile
{
    /// <summary>Endpoint GUID, e.g. "{ed4e4670-82a2-4d0f-8f35-52d6d1c7b925}" (the part after the dot of the MMDevice id).</summary>
    public required string EndpointGuid { get; init; }
    /// <summary>Friendly name at the time it was saved, for display only.</summary>
    public string DisplayName { get; init; } = "";
    public List<Profile> Profiles { get; init; } = [];
    public string? ActiveProfileId { get; init; }

    /// <summary>Settings files from version 0.1 had a single profile per device: read it, never write it.</summary>
    [JsonPropertyName("profile")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Profile? LegacyProfile { get; init; }

    /// <summary>The profile Equalizer APO applies to this device.</summary>
    [JsonIgnore]
    public Profile? ActiveProfile => Profiles.FirstOrDefault(p => p.Id == ActiveProfileId) ?? Profiles.FirstOrDefault();

    /// <summary>Copy with <paramref name="profile"/> replacing the one with the same id (or appended).</summary>
    public DeviceProfile WithProfile(Profile profile)
    {
        var list = Profiles.ToList();
        int i = list.FindIndex(p => p.Id == profile.Id);
        if (i >= 0) list[i] = profile; else list.Add(profile);
        return this with { Profiles = list };
    }

    /// <summary>
    /// Moves a version-0.1 single profile into <see cref="Profiles"/>, and drops phantom profiles: untouched
    /// "Profile N" duplicates that version 0.2 could create when a device was edited for the first time.
    /// </summary>
    public DeviceProfile Migrated()
    {
        var d = LegacyProfile is null
            ? this
            : Profiles.Count > 0
                ? this with { LegacyProfile = null }
                : this with { Profiles = [LegacyProfile], ActiveProfileId = LegacyProfile.Id, LegacyProfile = null };
        var activeId = d.ActiveProfile?.Id;
        var kept = d.Profiles.Where(p => p.Id == activeId || !IsPhantom(p)).ToList();
        return kept.Count == d.Profiles.Count || kept.Count == 0 ? d : d with { Profiles = kept };
    }

    private static readonly System.Text.RegularExpressions.Regex AutoName = new(@"^(Profile|Perfil) \d+$");

    private static bool IsPhantom(Profile p) =>
        AutoName.IsMatch(p.Name) && p.Enabled && p.AutoEq is null && p.HearingFit is null && p.CustomFilters.Count == 0 && p.Mode == SoundMode.Custom && p.Taste == new TasteSettings()
        && p.Bass == new BassSettings() && p.Surround == new SurroundSettings() && p.ExtraPreampDb == 0 && p.BalanceDb == 0
        && p.Crossfeed == new CrossfeedSettings() && p.Loudness == new LoudnessSettings()
        && p.Boost == new VolumeBoostSettings() && p.Night == new NightModeSettings() && p.VirtualBass == new VirtualBassSettings()
        && p.Dialogue == new DialogueSettings() && p.Exciter == new ExciterSettings() && p.Haptic == new HapticSettings();
}

/// <summary>Interface preferences.</summary>
public sealed record UiSettings
{
    /// <summary>"en" or "es".</summary>
    public string Language { get; init; } = "en";
    /// <summary>The window's close button hides it to the notification area instead of exiting.</summary>
    public bool CloseToTray { get; init; } = true;
    public AppTheme Theme { get; init; } = AppTheme.System;
    public AccentColor Accent { get; init; } = AccentColor.Teal;
    /// <summary>The spectrum analyser card listens while the window is open.</summary>
    public bool AnalyzerEnabled { get; init; } = true;
    /// <summary>Main panel cards in display order; empty means the default layout.</summary>
    public List<CardLayout> Cards { get; init; } = [];
    /// <summary>Order of the outputs in the side list and the tray (endpoint GUIDs); new ones go after, by name.</summary>
    public List<string> DeviceOrder { get; init; } = [];
    /// <summary>Outputs left out of the side list, the tray and the next-output shortcut (endpoint GUIDs).</summary>
    public List<string> HiddenDevices { get; init; } = [];
    /// <summary>The outputs sidebar folded down to a narrow rail of icons.</summary>
    public bool SidebarCollapsed { get; init; }
    /// <summary>What the notification-area menu shows.</summary>
    public TrayMenuSettings Tray { get; init; } = new();
    /// <summary>The main panel as free cards, as a list of groups (Tuning, Extras, Fidelity, Effects), as the chain (the sound's path), as the index (everything named beside the open card), as the cockpit (a tile with its drawing per function) or as cards by zone. This is the one the app opens with.</summary>
    [JsonIgnore] public DashboardLayout Layout { get; init; } = DashboardLayout.Cards;
    // The later ones are saved apart, like the mode "Taste" in Profile, so that earlier versions can still read the file.
    [JsonInclude, JsonPropertyName("layout")] private DashboardLayout SavedLayout { get => Layout > DashboardLayout.Groups ? DashboardLayout.Cards : Layout; init { if (Layout <= DashboardLayout.Groups) Layout = value; } }
    [JsonInclude, JsonPropertyName("view"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] private string? SavedView { get => Layout > DashboardLayout.Groups ? Layout.ToString() : null; init { if (Enum.TryParse<DashboardLayout>(value, out var view) && Enum.IsDefined(view)) Layout = view; } }
    /// <summary>Views left out of the selector above the panel, by name (a name this version does not know is ignored).</summary>
    public List<string> HiddenViews { get; init; } = [];
    /// <summary>No longer used (groups are opened one at a time, nothing to remember); kept so older settings still read.</summary>
    public List<string> CollapsedGroups { get; init; } = [];
    /// <summary>
    /// The first-start assistant: false = still to show (a new install), true = done or skipped, null = settings from
    /// before it existed (an update: not shown, it is in Settings).
    /// </summary>
    public bool? WelcomeDone { get; init; }
}

/// <summary>
/// Microphone processing (Equalizer APO must be enabled on the microphone too): low cut, voice EQ, noise gate and gain
/// with a limiter. Applies to every program that records from it (Discord, Teams, OBS…).
/// </summary>
public sealed record MicrophoneSettings
{
    public bool Enabled { get; init; }
    /// <summary>Capture endpoint GUID, as for outputs.</summary>
    public string? EndpointGuid { get; init; }
    public string DisplayName { get; init; } = "";
    /// <summary>Removes rumble, desk knocks and breath pops below 80 Hz.</summary>
    public bool LowCut { get; init; } = true;
    /// <summary>0..1: less boxiness (−3 dB at 250 Hz) and more presence (+5 dB at 3.5 kHz) at full strength.</summary>
    public double Voice { get; init; } = 0.5;
    /// <summary>0..1 noise gate (0 = off): silences the background between words.</summary>
    public double Gate { get; init; } = 0.4;
    /// <summary>0..12 dB of gain into a limiter, for quiet microphones.</summary>
    public double GainDb { get; init; }

    [JsonIgnore] public double MudDb => Math.Round(-3 * Math.Clamp(Voice, 0, 1), 2);
    [JsonIgnore] public double PresenceDb => Math.Round(5 * Math.Clamp(Voice, 0, 1), 2);

}

/// <summary>Hearing protection: weekly sound-dose meter (on by default, can be switched off).</summary>
public sealed record HearingSettings
{
    public bool Enabled { get; init; } = true;
    /// <summary>dB SPL the headphones produce for a full-scale sine at 100 % Windows volume (typical 95..115).</summary>
    public double HeadphoneSpl { get; init; } = 100;
    /// <summary>Show a notification when the weekly dose is used up.</summary>
    public bool Notify { get; init; } = true;
}

public sealed record AppSettings
{
    public int Version { get; init; } = 2;
    public UiSettings Ui { get; init; } = new();
    public AutoSwitchSettings AutoSwitch { get; init; } = new();
    public HotkeySettings Hotkeys { get; init; } = new();
    public MicrophoneSettings Microphone { get; init; } = new();
    public HearingSettings Hearing { get; init; } = new();
    public UpdateSettings Updates { get; init; } = new();
    public SurroundBridgeSettings Bridge { get; init; } = new();
    public List<DeviceProfile> Devices { get; init; } = [];
}

/// <summary>
/// "Real 7.1": games and films play into a virtual 7.1 device (VB-CABLE's CABLE Input, set as the Windows output),
/// Lamek EQ places every channel in 3D and plays the result on <see cref="TargetGuid"/>'s headphones, with that
/// device's 3D settings. Needs Lamek EQ running; when it is switched off or the app closes, the Windows output goes
/// back to the headphones.
/// </summary>
public sealed record SurroundBridgeSettings
{
    public bool Enabled { get; init; }
    /// <summary>Endpoint GUID of the headphones the bridge plays on.</summary>
    public string? TargetGuid { get; init; }
}

public enum Ear { Left, Right }

/// <summary>Looking for new versions of Lamek EQ (GitHub releases).</summary>
public sealed record UpdateSettings
{
    /// <summary>Ask GitHub at start and every few hours.</summary>
    public bool AutoCheck { get; init; } = true;
    /// <summary>A version the user said "not now" to: not announced again (a newer one is).</summary>
    public string? SkippedVersion { get; init; }
}

/// <summary>How the main panel is laid out.</summary>
public enum DashboardLayout { Cards, Groups, Chain, Index, Cockpit, Zones }

/// <summary>Interface colours: System follows the Windows light/dark setting; Oled is pure black.</summary>
public enum AppTheme { System, Dark, Light, Oled }

/// <summary>Accent colour of the interface; Windows uses the one chosen in Windows settings.</summary>
public enum AccentColor { Teal, Blue, Violet, Green, Amber, Pink, Red, Windows }

/// <summary>Position and visibility of one card of the main panel.</summary>
/// <param name="Id">Card id (see the app's card list).</param>
/// <param name="Wide">Spans both columns.</param>
public sealed record CardLayout(string Id, bool Visible = true, bool Wide = false);

/// <summary>Switch the listening mode while a given program is in front or playing audio.</summary>
/// <param name="Process">Executable name without ".exe", case-insensitive (e.g. "spotify").</param>
[JsonConverter(typeof(AppRuleJson))]
public sealed record AppRule(string Process, SoundMode Mode);

/// <summary>Saves the mode "Taste" apart, as <see cref="Profile"/> does, so that versions before 1.1.0 can still read the file.</summary>
internal sealed class AppRuleJson : JsonConverter<AppRule>
{
    private sealed record Saved(string Process, SoundMode Mode, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool TasteMode = false);

    public override AppRule? Read(ref System.Text.Json.Utf8JsonReader reader, Type type, System.Text.Json.JsonSerializerOptions options) =>
        System.Text.Json.JsonSerializer.Deserialize<Saved>(ref reader, options) is { } s ? new AppRule(s.Process, s.TasteMode ? SoundMode.Taste : s.Mode) : null;

    public override void Write(System.Text.Json.Utf8JsonWriter writer, AppRule r, System.Text.Json.JsonSerializerOptions options) =>
        System.Text.Json.JsonSerializer.Serialize(writer, new Saved(r.Process, r.Mode == SoundMode.Taste ? SoundMode.Custom : r.Mode, r.Mode == SoundMode.Taste), options);
}

public sealed record AutoSwitchSettings
{
    public bool Enabled { get; init; }
    public List<AppRule> Rules { get; init; } = [];
}

public enum HotkeyAction { ToggleEffects, NextMode, NextProfile, NextOutput }

/// <param name="Gesture">E.g. "Ctrl+Alt+E"; empty means unassigned.</param>
public sealed record HotkeyBinding(HotkeyAction Action, string Gesture);

public sealed record HotkeySettings
{
    public bool Enabled { get; init; } = true;
    public List<HotkeyBinding> Bindings { get; init; } =
    [
        new(HotkeyAction.ToggleEffects, "Ctrl+Alt+E"),
        new(HotkeyAction.NextMode, "Ctrl+Alt+M"),
        new(HotkeyAction.NextProfile, "Ctrl+Alt+P"),
        new(HotkeyAction.NextOutput, "Ctrl+Alt+O"),
    ];
}

/// <summary>
/// Sections of the notification-area menu. Open, Settings and Exit are always there; everything off leaves just those
/// three. Compact puts each list in a submenu named after its current choice ("Profile · Games ›").
/// </summary>
public sealed record TrayMenuSettings
{
    public bool Outputs { get; init; } = true;
    public bool Profiles { get; init; } = true;
    public bool Modes { get; init; } = true;
    public bool EffectsToggle { get; init; } = true;
    public bool MuteApps { get; init; } = true;
    public bool Compact { get; init; }
}
