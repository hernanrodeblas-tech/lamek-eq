using System.Numerics;

namespace LamekEQ.Core.Dsp;

/// <summary>
/// The vibration range of the Lamek EQ DSP plugin (designHapticBand in lamekeq_dsp.c), as an analogue response:
/// a few 2nd-order band-pass bells from low to high, one on the peak, weighted 1 at the peak and 0.2 at the edges and
/// normalised to unity at the peak. Used to draw the card's curve; keep it in step with the C code.
/// </summary>
public static class HapticBand
{
    /// <summary>Weight of the bells at the range's edges, relative to the peak (HAP_EDGE).</summary>
    public const double EdgeWeight = 0.2;
    /// <summary>At full strength the band is added at 4 times its level (HAP_MAX_GAIN): about +14 dB at the peak.</summary>
    public const double MaxGain = 4.0;

    private sealed record Bell(double Centre, double Q, double Weight);

    private static List<Bell> Design(double lo, double pk, double hi)
    {
        var centres = new List<double>();
        int left = (int)Math.Round(2 * Math.Log2(pk / lo), MidpointRounding.AwayFromZero);
        int right = (int)Math.Round(2 * Math.Log2(hi / pk), MidpointRounding.AwayFromZero);
        if (pk / lo > 1.05 && left < 1) left = 1;
        if (hi / pk > 1.05 && right < 1) right = 1;
        if (pk / lo <= 1.05) left = 0;
        if (hi / pk <= 1.05) right = 0;
        left = Math.Min(left, 4);
        right = Math.Min(right, 4);
        for (int i = 0; i < left; i++) centres.Add(lo * Math.Pow(pk / lo, (double)i / left));
        centres.Add(pk);
        for (int j = 1; j <= right; j++) centres.Add(pk * Math.Pow(hi / pk, (double)j / right));

        var bells = new List<Bell>();
        for (int k = 0; k < centres.Count; k++)
        {
            double u = Math.Log(centres[k] / pk), span = u < 0 ? Math.Log(pk / lo) : Math.Log(hi / pk);
            double d = span > 0 ? Math.Abs(u) / span : 0;
            double weight = 1 - (1 - EdgeWeight) * d;
            double q = 2.0;
            if (centres.Count > 1)
            {
                double gap = double.MaxValue;
                if (k > 0) gap = Math.Log2(centres[k] / centres[k - 1]);
                if (k < centres.Count - 1) gap = Math.Min(gap, Math.Log2(centres[k + 1] / centres[k]));
                q = Math.Clamp(1 / (2 * Math.Sinh(Math.Log(2) / 2 * gap)), 1.4, 4.0);
            }
            bells.Add(new Bell(centres[k], q, weight));
        }
        return bells;
    }

    private static Complex Sum(IEnumerable<Bell> bells, double f)
    {
        var sum = Complex.Zero;
        foreach (var b in bells)
        {
            double x = f / b.Centre;
            var jb = new Complex(0, x / b.Q);
            sum += b.Weight * jb / (1 - x * x + jb);
        }
        return sum;
    }

    /// <summary>Gain (dB) the vibration gives a tone at <paramref name="f"/>: 1 + strength × band, as the plugin adds it.</summary>
    public static double GainDb(double f, double low, double peak, double high, double amount)
    {
        var bells = Design(low, peak, high);
        var norm = 1 / Sum(bells, peak).Magnitude;
        var total = 1 + MaxGain * Math.Clamp(amount, 0, 1) * norm * Sum(bells, f);
        return 20 * Math.Log10(total.Magnitude);
    }
}
