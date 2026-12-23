using LamekEQ.Core.Profiles;

namespace LamekEQ.Core.Lab;

public enum TasteAxis { Bass, Treble, Voice }

/// <summary>
/// Finds the tone a listener likes: every round plays two versions that differ in one thing only (bass, treble or
/// voices) behind "1" and "2", and the answer moves the estimate. Pure logic: the window does the switching.
///
/// Each axis keeps how likely every value is to be the favourite (0.5 dB grid). People prefer whichever version is closer
/// to theirs, the more clearly the bigger the difference; a few answers are slips. So one wrong answer does not decide
/// anything, and someone who hears no difference ends near zero, which is the honest result.
/// </summary>
public sealed class TasteTest
{
    public const int RoundsPerAxis = 4;
    private static readonly TasteAxis[] Order = [TasteAxis.Bass, TasteAxis.Treble, TasteAxis.Voice];
    private const double Slope = 0.06, Slip = 0.05;

    private readonly Random _random;
    private readonly Dictionary<TasteAxis, double[]> _belief = [];
    private readonly List<BlindChoice> _answers = [];
    private bool _firstIsHigh;

    public TasteTest(int? seed = null)
    {
        _random = seed is { } s ? new Random(s) : new Random();
        foreach (var axis in Order)
        {
            var (min, max) = TasteSettings.Range(axis);
            double spread = axis == TasteAxis.Bass ? 5 : 3.5; // tastes differ most in the bass
            _belief[axis] = Normalized(Enumerable.Range(0, (int)((max - min) * 2) + 1).Select(i => Math.Exp(-Square((min + i / 2.0) / spread) / 2)).ToArray());
        }
        Next();
    }

    public int Rounds => Order.Length * RoundsPerAxis;
    public int Round => _answers.Count;
    public bool Finished => Round >= Rounds;
    public TasteAxis Axis => Order[Math.Min(Round, Rounds - 1) % Order.Length];
    /// <summary>The two values compared in this round, on <see cref="Axis"/>.</summary>
    public double Low { get; private set; }
    public double High { get; private set; }

    /// <summary>What to play for "1" or "2": the estimate so far, with this round's axis at one of the two values.</summary>
    public TasteSettings Version(bool first) => With(Estimate(), Axis, first == _firstIsHigh ? High : Low);

    public void Choose(BlindChoice choice)
    {
        if (Finished) return;
        var belief = _belief[Axis];
        double min = TasteSettings.Range(Axis).Min;
        for (int i = 0; i < belief.Length; i++)
        {
            double high = PrefersHigh(min + i / 2.0, Low, High);
            belief[i] *= choice == BlindChoice.NoDifference ? 4 * high * (1 - high) + Slip
                : (choice == BlindChoice.First) == _firstIsHigh ? high : 1 - high;
        }
        _belief[Axis] = Normalized(belief);
        _answers.Add(choice);
        if (!Finished) Next();
    }

    private void Next()
    {
        var (mean, spread) = Belief(Axis);
        var (min, max) = TasteSettings.Range(Axis);
        // Wide at first, closer as it narrows down, never so close that nobody could tell them apart.
        double step = Math.Clamp(spread, 2, 5);
        Low = Math.Max(min, Math.Round((mean - step) * 2) / 2);
        High = Math.Min(max, Math.Round((mean + step) * 2) / 2);
        _firstIsHigh = _random.Next(2) == 0;
    }

    private static double PrefersHigh(double favourite, double low, double high) =>
        Slip / 2 + (1 - Slip) / (1 + Math.Exp(-Slope * (Square(low - favourite) - Square(high - favourite))));

    private (double Mean, double Spread) Belief(TasteAxis axis)
    {
        var b = _belief[axis];
        double min = TasteSettings.Range(axis).Min;
        double mean = b.Select((p, i) => p * (min + i / 2.0)).Sum();
        return (mean, Math.Sqrt(b.Select((p, i) => p * Square(min + i / 2.0 - mean)).Sum()));
    }

    /// <summary>The favourite so far, unrounded.</summary>
    private TasteSettings Estimate() => new()
    {
        BassDb = Belief(TasteAxis.Bass).Mean, TrebleDb = Belief(TasteAxis.Treble).Mean, VoiceDb = Belief(TasteAxis.Voice).Mean,
    };

    /// <summary>The result, in half decibels; less than 1 dB counts as "leave it as it is".</summary>
    public TasteSettings Result(DateTime taken)
    {
        static double Tidy(double v) => Math.Abs(v) < 1 ? 0 : Math.Round(v * 2) / 2;
        var e = Estimate();
        return new TasteSettings { BassDb = Tidy(e.BassDb), VoiceDb = Tidy(e.VoiceDb), TrebleDb = Tidy(e.TrebleDb), Tuned = taken };
    }

    /// <summary>Half the rounds or more without hearing a difference: the result will be small, and that is worth saying.</summary>
    public bool MostlyNoDifference => _answers.Count(a => a == BlindChoice.NoDifference) >= Rounds / 2;

    private static TasteSettings With(TasteSettings t, TasteAxis axis, double value) => axis switch
    {
        TasteAxis.Bass => t with { BassDb = value },
        TasteAxis.Treble => t with { TrebleDb = value },
        _ => t with { VoiceDb = value },
    };

    private static double Square(double x) => x * x;
    private static double[] Normalized(double[] p) { double sum = p.Sum(); return p.Select(x => x / sum).ToArray(); }
}
