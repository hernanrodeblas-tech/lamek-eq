namespace LamekEQ.Core.Lab;

/// <summary>How well someone placed hidden sounds with one head: the mean error, and how often front and back were swapped.</summary>
public sealed record LocalizationScore(double MeanErrorDeg, int FrontBackSwaps, int Rounds);

/// <summary>
/// "Where does it come from?": the sound plays from hidden directions and the listener points at them. Everybody's ears
/// differ, so the head model that suits someone is the one they make fewer mistakes with. Pure logic.
/// </summary>
public sealed class LocalizationGame
{
    private readonly List<double> _directions;
    private readonly List<(double True, double Guess)> _answers = [];

    /// <summary>One round in each sector of the circle, in random order, a little off the sector's centre.</summary>
    public LocalizationGame(int rounds = 8, int? seed = null)
    {
        var rng = seed is { } s ? new Random(s) : new Random();
        double sector = 360.0 / rounds;
        _directions = Enumerable.Range(0, rounds).OrderBy(_ => rng.Next())
            .Select(i => Normalize(i * sector + (rng.NextDouble() - 0.5) * sector * 0.7)).ToList();
    }

    public int Rounds => _directions.Count;
    public int Round => _answers.Count;
    public bool Finished => Round >= Rounds;
    public double CurrentDirection => _directions[Math.Min(Round, Rounds - 1)];

    /// <summary>Records a guess and returns its error in degrees (0–180).</summary>
    public double Guess(double azimuth)
    {
        if (Finished) return 0;
        double truth = CurrentDirection;
        _answers.Add((truth, Normalize(azimuth)));
        return ErrorDeg(truth, azimuth);
    }

    /// <summary>
    /// A front/back swap counts with its mirrored error: it is a mistake of its own kind (reported apart), and its full
    /// angle would drown everything else.
    /// </summary>
    public LocalizationScore Score
    {
        get
        {
            if (_answers.Count == 0) return new(0, 0, 0);
            int swaps = _answers.Count(a => IsSwap(a.True, a.Guess));
            double mean = _answers.Average(a => IsSwap(a.True, a.Guess) ? ErrorDeg(a.True, 180 - a.Guess) : ErrorDeg(a.True, a.Guess));
            return new(mean, swaps, _answers.Count);
        }
    }

    /// <summary>Lower is better: the mean error plus a penalty for the share of swaps.</summary>
    public static double Penalty(LocalizationScore s) => s.MeanErrorDeg + (s.Rounds == 0 ? 0 : 60.0 * s.FrontBackSwaps / s.Rounds);

    /// <summary>Guessed in the wrong half (front or back), but about right once mirrored: closer than before, and within 60°.</summary>
    public static bool IsSwap(double truth, double guess)
    {
        double direct = ErrorDeg(truth, guess), mirrored = ErrorDeg(truth, 180 - guess);
        bool sameHalf = Math.Cos(truth * Math.PI / 180) * Math.Cos(guess * Math.PI / 180) > 0;
        return !sameHalf && direct - mirrored > 20 && mirrored <= 60;
    }

    public static double ErrorDeg(double a, double b) => Math.Abs(Normalize(a - b));

    /// <summary>Into −180…180 (0 front, 90 right).</summary>
    public static double Normalize(double deg)
    {
        double d = deg % 360;
        return d > 180 ? d - 360 : d <= -180 ? d + 360 : d;
    }
}
