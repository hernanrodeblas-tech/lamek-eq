using LamekEQ.Core.Dsp;

namespace LamekEQ.Core.Profiles;

/// <summary>Listening modes: a voicing EQ plus bass and 3D presets, layered on top of the headphone correction.</summary>
public enum SoundMode
{
    /// <summary>No mode layer: only the user's own settings.</summary>
    Custom,
    /// <summary>Headphone correction only: no voicing, no bass boost, no 3D.</summary>
    Fidelity,
    Music,
    Movie,
    Game,
    Voice,
    /// <summary>The listener's own tone (<see cref="TasteSettings"/>).</summary>
    Taste,
}

/// <param name="Voicing">EQ the mode adds while it is active (on top of correction and the user's bands).</param>
/// <param name="Bass">Bass booster values the mode sets when chosen (the user may change them afterwards).</param>
/// <param name="Surround">3D values the mode sets when chosen (the user may change them afterwards).</param>
public sealed record SoundModePreset(SoundMode Mode, IReadOnlyList<EqFilter> Voicing, BassSettings Bass, SurroundSettings Surround);

public static class SoundModes
{
    public static IReadOnlyList<SoundMode> All { get; } =
        [SoundMode.Fidelity, SoundMode.Music, SoundMode.Movie, SoundMode.Game, SoundMode.Voice, SoundMode.Taste, SoundMode.Custom];

    /// <summary>The modes worth offering in quick lists (tray, shortcut): "Taste" only once it says something.</summary>
    public static IReadOnlyList<SoundMode> For(Profile? p) =>
        All.Where(m => m != SoundMode.Taste || p is { Mode: SoundMode.Taste } or { Taste.IsFlat: false }).ToList();

    private static readonly Dictionary<SoundMode, SoundModePreset> Presets = new()
    {
        [SoundMode.Fidelity] = new(SoundMode.Fidelity, [],
            new BassSettings { Enabled = false, GainDb = 6, FrequencyHz = 90 },
            new SurroundSettings { Enabled = false }),

        // A little low end and air, and a gentle speaker-like stage that keeps the stereo image natural.
        [SoundMode.Music] = new(SoundMode.Music,
            [new EqFilter(FilterType.HighShelf, 9000, 1.0, 0.7)],
            new BassSettings { Enabled = true, GainDb = 3, FrequencyHz = 100 },
            new SurroundSettings { Enabled = true, Upmix51 = false, Width = 0.35, Room = 0.15, CenterLevel = 0.5, SurroundLevel = 0.5 }),

        // Virtual 7.1 in a room (side and back pairs wrap a little more than 5.1, at no extra cost), dialogue kept in
        // front and clear, cinema-style low end.
        [SoundMode.Movie] = new(SoundMode.Movie,
            [new EqFilter(FilterType.Peak, 300, -1.0, 0.8), new EqFilter(FilterType.Peak, 2500, 2.0, 1.0)],
            new BassSettings { Enabled = true, GainDb = 6, FrequencyHz = 80 },
            new SurroundSettings { Enabled = true, Upmix51 = true, Upmix71 = true, Width = 0.65, Room = 0.45, CenterLevel = 0.75, SurroundLevel = 0.65 }),

        // Positional cues first: wide and nearly dry stage (reverb blurs localisation), less rumble masking
        // footsteps, more presence where steps, reloads and voices live. 7.1: a side pair at ±90° for what is beside you.
        [SoundMode.Game] = new(SoundMode.Game,
            [
                new EqFilter(FilterType.LowShelf, 120, -2.5, 0.7),
                new EqFilter(FilterType.Peak, 3200, 3.0, 0.9),
                new EqFilter(FilterType.HighShelf, 8000, 1.5, 0.7),
            ],
            new BassSettings { Enabled = false, GainDb = 6, FrequencyHz = 90 },
            new SurroundSettings { Enabled = true, Upmix51 = true, Upmix71 = true, Width = 0.8, Room = 0.12, CenterLevel = 0.4, SurroundLevel = 0.8 }),

        // Speech intelligibility: rumble and boom out, presence up, a touch of de-essing.
        [SoundMode.Voice] = new(SoundMode.Voice,
            [
                new EqFilter(FilterType.LowShelf, 160, -6.0, 0.7),
                new EqFilter(FilterType.Peak, 3000, 3.0, 1.0),
                new EqFilter(FilterType.Peak, 6500, -1.5, 2.0),
            ],
            new BassSettings { Enabled = false, GainDb = 6, FrequencyHz = 90 },
            new SurroundSettings { Enabled = false }),
    };

    /// <summary>The preset of a mode; null for <see cref="SoundMode.Custom"/> and <see cref="SoundMode.Taste"/>, whose values are the user's.</summary>
    public static SoundModePreset? Preset(SoundMode mode) => Presets.GetValueOrDefault(mode);

    public static IReadOnlyList<EqFilter> Voicing(SoundMode mode) => Preset(mode)?.Voicing ?? [];

    /// <summary>
    /// Switches a profile to <paramref name="mode"/>: sets its bass and 3D values to the preset's (keeping the
    /// user's 3D values the preset does not care about off), or only clears the mode for Custom. Taste brings its own bass, so the booster goes off.
    /// </summary>
    public static Profile WithMode(this Profile profile, SoundMode mode) =>
        Preset(mode) is { } p
            ? profile with
            {
                Mode = mode,
                // Fixed, dynamic or psychoacoustic is the user's choice, and only one at a time: a mode never adds its boost to the last.
                Bass = p.Bass with { Dynamic = profile.Bass.Dynamic, Enabled = p.Bass.Enabled && !profile.VirtualBass.Enabled },
                // The head (HRTF), 7.1 instead of 5.1 and the room are the listener's own choices: modes never replace them
                // (Movie and Game are 7.1; a 5.1 mode plays as 7.1 for someone who picked 7.1).
                Surround = (p.Surround.Enabled ? p.Surround : profile.Surround with { Enabled = false })
                    with { HrtfFile = profile.Surround.HrtfFile, HrtfName = profile.Surround.HrtfName, Upmix71 = p.Surround.Upmix71 || profile.Surround.Upmix71, RoomType = profile.Surround.RoomType },
                // A mode with 3D replaces crossfeed; Fidelity is correction only.
                Crossfeed = p.Surround.Enabled || mode == SoundMode.Fidelity ? profile.Crossfeed with { Enabled = false } : profile.Crossfeed,
            }
            : mode == SoundMode.Taste
                ? profile with { Mode = mode, Bass = profile.Bass with { Enabled = false } } // it has its own bass control
                : profile with { Mode = SoundMode.Custom };
}
