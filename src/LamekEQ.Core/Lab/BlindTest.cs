using LamekEQ.Core.Dsp;
using LamekEQ.Core.Profiles;

namespace LamekEQ.Core.Lab;

/// <summary>
/// How loud a profile makes music sound, so two can be compared fairly: people reliably prefer whichever is louder,
/// even by a decibel that nobody notices as "louder".
/// </summary>
public static class LoudnessMatch
{
    /// <summary>
    /// Estimated loudness change in dB: the profile's EQ and automatic preamp over a typical music spectrum (level up to
    /// 500 Hz, falling 4 dB per octave above), weighted like ITU-R BS.1770, both ears averaged by power. The 3D and the
    /// crossfeed keep their level by design; night mode depends on the music and cannot be estimated.
    /// </summary>
    public static double EstimateDb(Profile p, SpatialIrSet? spatial)
    {
        if (!p.Enabled) return 0;
        double sum = 0, weights = 0;
        for (double f = 31.5; f <= 16000; f *= Math.Pow(2, 1.0 / 6))
        {
            double weightDb = (f > 500 ? -4 * Math.Log2(f / 500) : 0) + KWeightDb(f);
            double w = Math.Pow(10, weightDb / 10);
            double left = Math.Pow(10, ResponseCalculator.EqDb(p, f, Ear.Left) / 10), right = Math.Pow(10, ResponseCalculator.EqDb(p, f, Ear.Right) / 10);
            sum += w * (left + right) / 2;
            weights += w;
        }
        double boost = p.Boost.Enabled ? Math.Max(0, p.Boost.GainDb) : 0;
        return 10 * Math.Log10(sum / weights) + ResponseCalculator.AutoPreampDb(p, spatial) + boost;
    }

    /// <summary>BS.1770's K curve, closely: +4 dB above about 1.7 kHz, rolling off below 38 Hz.</summary>
    private static double KWeightDb(double f) =>
        new EqFilter(FilterType.HighShelf, 1682, 4, 0.707).MagnitudeDb(f) - 10 * Math.Log10(1 + Math.Pow(38 / f, 4));

    /// <summary>Both at the level of the quieter one (extra preamp only ever turns down, so nothing can clip).</summary>
    public static (Profile A, Profile B, double DifferenceDb) Match(Profile a, SpatialIrSet? spatialA, Profile b, SpatialIrSet? spatialB)
    {
        double la = EstimateDb(a, spatialA), lb = EstimateDb(b, spatialB), low = Math.Min(la, lb);
        return (Down(a, la - low), Down(b, lb - low), Math.Round(la - lb, 1));
        static Profile Down(Profile p, double db) => p with { ExtraPreampDb = Math.Min(0, p.ExtraPreampDb) - Math.Round(db, 1) };
    }
}

public enum BlindChoice { First, Second, NoDifference }

/// <summary>
/// A blind preference test: every round, two profiles hide behind "1" and "2" in random order. At the end, how often
/// each was preferred and how likely that would be by pure chance. Pure logic: the window does the switching.
/// </summary>
public sealed class BlindTest
{
    private readonly Random _random;
    private bool _firstIsA;

    public BlindTest(int rounds, int? seed = null)
    {
        Rounds = rounds;
        _random = seed is { } s ? new Random(s) : new Random();
        Shuffle();
    }

    public int Rounds { get; }
    public int Round { get; private set; }
    public bool Finished => Round >= Rounds;
    public int PreferredA { get; private set; }
    public int PreferredB { get; private set; }
    public int NoDifference { get; private set; }

    /// <summary>Whether the profile behind this number is A.</summary>
    public bool IsA(bool first) => first == _firstIsA;

    public void Choose(BlindChoice choice)
    {
        if (Finished) return;
        if (choice == BlindChoice.NoDifference) NoDifference++;
        else if (IsA(choice == BlindChoice.First)) PreferredA++;
        else PreferredB++;
        Round++;
        Shuffle();
    }

    private void Shuffle() => _firstIsA = _random.Next(2) == 0;

    /// <summary>
    /// Chance of a result at least this one-sided if both sounded the same (two-sided binomial test; "no difference"
    /// answers do not count). 1 when nothing was preferred.
    /// </summary>
    public double ChanceProbability => TwoSidedBinomial(Math.Max(PreferredA, PreferredB), PreferredA + PreferredB);

    /// <summary>Clear when chance alone would do it less than once in twenty tests.</summary>
    public bool IsClear => ChanceProbability < 0.05;

    public static double TwoSidedBinomial(int most, int n)
    {
        if (n == 0) return 1;
        double tail = 0, c = Math.Pow(0.5, n); // P(k = 0)
        for (int k = 0; k <= n; k++)
        {
            if (k >= most) tail += c;
            c = c * (n - k) / (k + 1);
        }
        return Math.Min(1, 2 * tail);
    }
}
