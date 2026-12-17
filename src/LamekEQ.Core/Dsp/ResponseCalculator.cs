using LamekEQ.Core.Profiles;

namespace LamekEQ.Core.Dsp;

/// <summary>Frequency-response maths shared by the config writer (anti-clipping preamp) and the UI graph.</summary>
public static class ResponseCalculator
{
    /// <summary>Log-spaced frequencies from 20 Hz to 20 kHz, <paramref name="perOctave"/> points per octave.</summary>
    public static double[] LogFrequencies(int perOctave = 24)
    {
        var list = new List<double>();
        for (double f = 20; f <= 20000 * 1.0001; f *= Math.Pow(2, 1.0 / perOctave)) list.Add(f);
        return [.. list];
    }

    /// <summary>Combined magnitude of the profile's EQ filters (AutoEQ + custom + bass) in dB.</summary>
    public static double EqDb(Profile profile, double f) =>
        profile.ActiveFilters().Sum(filter => filter.MagnitudeDb(f));

    /// <summary>What one ear gets: its filters plus its channel gain (per-ear correction, balance).</summary>
    public static double EqDb(Profile profile, double f, Ear ear)
    {
        var (left, right) = profile.ChannelGainsDb();
        return profile.ActiveFilters(ear).Sum(filter => filter.MagnitudeDb(f)) + (ear == Ear.Left ? left : right);
    }

    /// <summary>
    /// Preamp (dB, ≤ 0) that keeps the whole chain from clipping:
    /// −(highest boost of EQ × virtualiser) minus a small safety margin, plus the user's extra gain.
    /// The virtualiser's gain is power-averaged over 1/6 octave: its room comb ripple is far narrower
    /// than any musical signal's energy, and following each needle peak would cost several dB of volume.
    /// </summary>
    public static double AutoPreampDb(Profile profile, SpatialIrSet? spatial)
    {
        var freqs = LogFrequencies(48);
        double[]? spatialDb = null;
        if (spatial is not null)
        {
            var power = freqs.Select(f => Math.Pow(spatial.MagnitudeBound(f), 2)).ToArray();
            spatialDb = new double[freqs.Length];
            const int half = 4; // ±4 points at 48/octave = ±1/12 octave
            for (int i = 0; i < freqs.Length; i++)
            {
                int lo = Math.Max(0, i - half), hi = Math.Min(freqs.Length - 1, i + half);
                double avg = 0;
                for (int j = lo; j <= hi; j++) avg += power[j];
                spatialDb[i] = 10 * Math.Log10(Math.Max(avg / (hi - lo + 1), 1e-18));
            }
        }

        // Dialogue clarity lifts the centre: a centred sound gets its full boost.
        var dialogue = profile.DialogueActive
            ? new EqFilter(FilterType.Peak, DialogueSettings.CenterHz, profile.Dialogue.MidGainDb, DialogueSettings.Q)
            : null;
        double peak = double.NegativeInfinity;
        for (int i = 0; i < freqs.Length; i++)
            peak = Math.Max(peak, Math.Max(EqDb(profile, freqs[i], Ear.Left), EqDb(profile, freqs[i], Ear.Right)) + (spatialDb?[i] ?? 0)
                                  + (dialogue?.MagnitudeDb(freqs[i]) ?? 0));
        // Psychoacoustic bass adds harmonics on top of the bass: up to about +4 dB of bass peaks at full strength.
        double harmonics = (profile.VirtualBassActive ? 3 * Math.Clamp(profile.VirtualBass.Amount, 0, 1) : 0)
                           + (profile.ExciterActive ? 2 * Math.Clamp(profile.Exciter.Amount, 0, 1) : 0); // treble harmonics
        double pre = -(Math.Max(0, peak) + 0.3 + harmonics) + Math.Min(0, profile.ExtraPreampDb);
        return Math.Round(pre, 1);
    }
}
