namespace LamekEQ.Core.Dsp;

/// <summary>
/// Sound-exposure maths for the hearing-protection meter, after the WHO/ITU-T H.870 "safe listening" guidance:
/// 80 dB(A) for 40 hours a week is 100 % of the weekly dose, with a 3 dB exchange rate (+3 dB halves the time).
/// </summary>
public static class HearingDose
{
    public const double ReferenceDbA = 80;
    public const double WeeklyHours = 40;

    /// <summary>Fraction of the weekly dose taken by <paramref name="seconds"/> at <paramref name="levelDbA"/>.</summary>
    public static double Fraction(double levelDbA, double seconds) =>
        seconds / (WeeklyHours * 3600) * Math.Pow(10, (levelDbA - ReferenceDbA) / 10);

    /// <summary>Hours in a week: a level allowed for longer than this is safe without limit.</summary>
    public const double HoursInWeek = 168;

    /// <summary>
    /// How long a level can be heard before it uses the whole weekly dose, at most a whole week (quiet levels would
    /// otherwise give more hours than a TimeSpan holds: below about 12 dB(A) it overflowed, during silences).
    /// </summary>
    public static TimeSpan AllowedPerWeek(double levelDbA)
    {
        double hours = WeeklyHours / Math.Pow(10, (levelDbA - ReferenceDbA) / 10);
        return TimeSpan.FromHours(double.IsFinite(hours) ? Math.Clamp(hours, 0, HoursInWeek) : HoursInWeek);
    }

    /// <summary>A-weighting in dB (IEC 61672), 0 dB at 1 kHz.</summary>
    public static double AWeightingDb(double f)
    {
        double f2 = f * f;
        double ra = 12194.0 * 12194.0 * f2 * f2
                    / ((f2 + 20.6 * 20.6) * Math.Sqrt((f2 + 107.7 * 107.7) * (f2 + 737.9 * 737.9)) * (f2 + 12194.0 * 12194.0));
        return 20 * Math.Log10(ra) + 2.0;
    }

    /// <summary>
    /// Estimated sound pressure level at the ear: the A-weighted digital level (a full-scale sine reads 0 dBFS),
    /// the Windows volume and what the headphones produce for a full-scale sine at 100 % volume.
    /// </summary>
    public static double EstimateDbA(double levelDbFsA, double windowsVolumeDb, double fullScaleSpl) =>
        fullScaleSpl + levelDbFsA + windowsVolumeDb;

    /// <summary>A-weighted level (dBFS) from per-band levels in dBFS.</summary>
    public static double WeightedLevel(IReadOnlyList<(double Lo, double Hi)> bands, IReadOnlyList<double> levelsDb)
    {
        double power = 0;
        for (int i = 0; i < bands.Count; i++)
        {
            double centre = Math.Sqrt(bands[i].Lo * bands[i].Hi);
            power += Math.Pow(10, (levelsDb[i] + AWeightingDb(centre)) / 10);
        }
        return 10 * Math.Log10(Math.Max(power, 1e-15));
    }
}

/// <summary>Daily exposure history (local dates), kept for the last weeks.</summary>
public sealed record HearingHistory
{
    /// <summary>"yyyy-MM-dd" → fraction of the weekly dose taken that day, and seconds of listening.</summary>
    public Dictionary<string, HearingDay> Days { get; init; } = [];
    /// <summary>Last day a weekly-limit warning was shown, so it is shown once a day at most.</summary>
    public string? WarnedOn { get; init; }

    public double WeekFraction(DateOnly today) =>
        Enumerable.Range(0, 7).Sum(i => Days.GetValueOrDefault(today.AddDays(-i).ToString("yyyy-MM-dd"))?.Dose ?? 0);
}

public sealed record HearingDay(double Dose, double Seconds);
