using System.Text.Json.Serialization;
using LamekEQ.Core.Dsp;
using LamekEQ.Core.Lab;

namespace LamekEQ.Core.Profiles;

/// <summary>
/// The listener's own tone (mode "Taste"): three simple controls, set by hand or found by <see cref="TasteTest"/>.
/// It is a mode, not one more effect: like Music or Game, only one tone is on at a time.
/// </summary>
public sealed record TasteSettings
{
    public double BassDb { get; init; }
    public double VoiceDb { get; init; }
    public double TrebleDb { get; init; }
    /// <summary>When the tuner found it; null while only set by hand.</summary>
    public DateTime? Tuned { get; init; }

    public static (double Min, double Max) Range(TasteAxis axis) => axis switch
    {
        TasteAxis.Bass => (-6, 12),
        TasteAxis.Treble => (-8, 8),
        _ => (-6, 6),
    };

    public double Of(TasteAxis axis) => axis switch { TasteAxis.Bass => BassDb, TasteAxis.Treble => TrebleDb, _ => VoiceDb };

    [JsonIgnore] public bool IsFlat => BassDb == 0 && VoiceDb == 0 && TrebleDb == 0;

    [JsonIgnore]
    public IReadOnlyList<EqFilter> Filters =>
        new[]
        {
            new EqFilter(FilterType.LowShelf, 110, Math.Round(BassDb, 1), 0.7),
            new EqFilter(FilterType.Peak, 2200, Math.Round(VoiceDb, 1), 0.7),
            new EqFilter(FilterType.HighShelf, 7000, Math.Round(TrebleDb, 1), 0.7),
        }.Where(f => f.GainDb != 0).ToList();
}

/// <summary>Things that act on the same part of the sound at the same time.</summary>
public enum Overlap
{
    /// <summary>Bass boost and psychoacoustic bass (a profile from before they were one choice).</summary>
    BassTwice,
    /// <summary>Volume boost and night mode (idem).</summary>
    LevelTwice,
    /// <summary>The bass boost and the vibration both raise the deep bass.</summary>
    BassAndVibration,
    /// <summary>The bass boost on top of the bass already in the listener's own tone.</summary>
    BassOnTaste,
    /// <summary>Imitating other headphones with something colouring the sound on top.</summary>
    ColouredImitation,
    /// <summary>Voice mode already brings voices forward: dialogue clarity does not add to it.</summary>
    DialogueInVoiceMode,
}

/// <summary>
/// Which features step on each other. Three answers, from firm to mild: those that do the same job are one choice
/// (space, bass, level, tone mode, what the correction aims at); one that a mode already does is left out while that mode
/// is on; and the ones that merely add up are pointed out.
/// </summary>
public static class Overlaps
{
    public static IReadOnlySet<Overlap> In(Profile p)
    {
        var found = new HashSet<Overlap>();
        bool bass = p.Bass is { Enabled: true, GainDb: > 0 };
        if (bass && p.VirtualBassActive) found.Add(Overlap.BassTwice);
        if (p.Boost is { Enabled: true, GainDb: > 0 } && p.Night is { Enabled: true, Amount: > 0 }) found.Add(Overlap.LevelTwice);
        if (bass && p.HapticActive) found.Add(Overlap.BassAndVibration);
        if (bass && p.Mode == SoundMode.Taste && p.Taste.BassDb > 0) found.Add(Overlap.BassOnTaste);
        if (p.AutoEq is { Enabled: true, Like: not null } && (bass || p.VirtualBassActive || p.ExciterActive || p.Voicing.Count > 0))
            found.Add(Overlap.ColouredImitation);
        if (p.Dialogue is { Enabled: true, Amount: > 0 } && p.Mode == SoundMode.Voice) found.Add(Overlap.DialogueInVoiceMode);
        return found;
    }

    /// <summary>The headphone correction and nothing that colours it (own bands, balance and volume stay).</summary>
    public static Profile OnlyCorrection(this Profile p) => p.WithMode(SoundMode.Fidelity) with
    {
        VirtualBass = p.VirtualBass with { Enabled = false },
        Exciter = p.Exciter with { Enabled = false },
        Dialogue = p.Dialogue with { Enabled = false },
    };
}
