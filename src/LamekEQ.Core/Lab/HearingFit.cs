using LamekEQ.Core.Dsp;

namespace LamekEQ.Core.Lab;

/// <summary>Quietest tone one ear heard at a frequency, in dB relative to digital full scale.</summary>
public sealed record HearingPoint(double Hz, double Db);

/// <summary>
/// A profile fitted to the listener: the thresholds measured for each ear on these headphones and the gentle EQ that
/// follows from them. Personal (it says something about someone's hearing), so it is never exported with a profile
/// nor written in the diagnostic report. Not a medical test: only the shape and the left/right difference count.
/// </summary>
public sealed record HearingFit
{
    public bool Enabled { get; init; } = true;
    /// <summary>0..1: how much of the calculated compensation is applied.</summary>
    public double Strength { get; init; } = DefaultStrength;
    public List<HearingPoint> Left { get; init; } = [];
    public List<HearingPoint> Right { get; init; } = [];
    public DateTime Taken { get; init; }
    /// <summary>Headphone correction that was on during the test: with another one the fit no longer applies.</summary>
    public string? Correction { get; init; }
    /// <summary>The EQ of each ear, calculated from the points and the strength when either changes.</summary>
    public List<EqFilter> FiltersLeft { get; init; } = [];
    public List<EqFilter> FiltersRight { get; init; } = [];

    public const double DefaultStrength = 0.7;
    /// <summary>Highest gain at any test frequency, whatever the thresholds say.</summary>
    public const double MaxGainDb = 9;
    /// <summary>Differences up to this are the test's own uncertainty (5 dB steps) and normal variation: left alone.</summary>
    public const double DeadbandDb = 5;

    public IReadOnlyList<EqFilter> Filters(bool right) => right ? FiltersRight : FiltersLeft;

    /// <summary>
    /// Threshold of hearing of young listeners with normal hearing, free field, dB SPL (ISO 389-7). The right reference
    /// for headphones corrected to a target that includes the ear's own gain, as Harman-like ones do.
    /// </summary>
    private static readonly (double Hz, double Db)[] Reference =
        [(500, 4.4), (1000, 2.4), (2000, -1.3), (3000, -5.8), (4000, -5.4), (6000, 4.3), (8000, 12.6)];

    public static double ReferenceDb(double hz)
    {
        if (hz <= Reference[0].Hz) return Reference[0].Db;
        for (int i = 1; i < Reference.Length; i++)
            if (hz <= Reference[i].Hz)
            {
                double t = Math.Log(hz / Reference[i - 1].Hz) / Math.Log(Reference[i].Hz / Reference[i - 1].Hz);
                return Reference[i - 1].Db + t * (Reference[i].Db - Reference[i - 1].Db);
            }
        return Reference[^1].Db;
    }

    /// <summary>
    /// How many dB more each tone needed than expected, relative to the better ear's midrange. That common zero drops
    /// the unknown volume and headphone sensitivity and keeps the difference between the ears.
    /// </summary>
    public static (double[] Left, double[] Right) Excess(IReadOnlyList<HearingPoint> left, IReadOnlyList<HearingPoint> right)
    {
        static double[] Raw(IReadOnlyList<HearingPoint> p) => p.Select(x => x.Db - ReferenceDb(x.Hz)).ToArray();
        var (l, r) = (Raw(left), Raw(right));
        static double Mid(IReadOnlyList<HearingPoint> p, double[] v)
        {
            var mid = v.Where((_, i) => p[i].Hz is >= 500 and <= 2000).Order().ToArray();
            return mid.Length == 0 ? double.PositiveInfinity : mid[mid.Length / 2];
        }
        double zero = Math.Min(Mid(left, l), Mid(right, r));
        if (!double.IsFinite(zero)) zero = 0;
        return (l.Select(x => x - zero).ToArray(), r.Select(x => x - zero).ToArray());
    }

    /// <summary>
    /// Gain for an excess: half of what is above the deadband at full strength. Loud sounds are heard nearly normally
    /// even where the threshold is raised, so giving back the whole difference would be far too much for music.
    /// </summary>
    public static double GainFor(double excessDb, double strength) =>
        Math.Min(MaxGainDb, 0.5 * Math.Max(0, excessDb - DeadbandDb)) * Math.Clamp(strength, 0, 1);

    /// <summary>A fit from the test's thresholds, with its filters calculated.</summary>
    public static HearingFit From(IReadOnlyList<HearingPoint> left, IReadOnlyList<HearingPoint> right, DateTime taken, double strength = DefaultStrength)
    {
        var (el, er) = Excess(left, right);
        return new HearingFit
        {
            Left = [.. left], Right = [.. right], Taken = taken, Strength = strength,
            FiltersLeft = Fit(left.Select(p => p.Hz).ToArray(), el.Select(e => GainFor(e, strength)).ToArray()),
            FiltersRight = Fit(right.Select(p => p.Hz).ToArray(), er.Select(e => GainFor(e, strength)).ToArray()),
        };
    }

    public HearingFit WithStrength(double strength) => From(Left, Right, Taken, strength) with { Enabled = Enabled, Correction = Correction };

    /// <summary>Bells at the test frequencies whose combined curve passes through the wanted gains (neighbours overlap).</summary>
    public static List<EqFilter> Fit(double[] hz, double[] wantedDb)
    {
        if (wantedDb.All(g => g < 0.25)) return [];
        // Narrower where the test frequencies are closer together, so a loss that starts at one does not spill over.
        var qs = hz.Select(f => f < 2500 ? 1.4 : 2.4).ToArray();
        var gains = (double[])wantedDb.Clone();
        for (int pass = 0; pass < 200; pass++)
        {
            var filters = gains.Select((g, i) => new EqFilter(FilterType.Peak, hz[i], g, qs[i])).ToArray();
            double worst = 0;
            for (int i = 0; i < hz.Length; i++)
            {
                double error = wantedDb[i] - filters.Sum(f => f.MagnitudeDb(hz[i]));
                worst = Math.Max(worst, Math.Abs(error));
                gains[i] = Math.Clamp(gains[i] + 0.5 * error, -MaxGainDb, MaxGainDb);
            }
            if (worst < 0.05) break;
        }
        return gains.Select((g, i) => new EqFilter(FilterType.Peak, hz[i], Math.Round(g, 1), qs[i])).Where(f => Math.Abs(f.GainDb) >= 0.2).ToList();
    }
}
