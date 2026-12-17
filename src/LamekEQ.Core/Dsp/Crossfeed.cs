using System.Globalization;
using System.Numerics;

namespace LamekEQ.Core.Dsp;

/// <summary>
/// Crossfeed for headphones: each ear also hears the other channel, low-passed and slightly late, the way it would
/// from a pair of speakers. Built in the mid/side domain so that centred sounds keep their exact timbre:
/// with a cross path X = g / (1 + s/ωc) (a first-order low-pass, whose group delay of about 0.2 ms acts as the
/// interaural delay), L' = L + X·R and R' = R + X·L normalised by the mid gain 1 + X leave the mid untouched and
/// filter the side by (1 − X) / (1 + X): a first-order low shelf that narrows the stereo image only in the bass.
/// </summary>
public static class Crossfeed
{
    public const double CornerHz = 700;

    /// <summary>Cross-path level at low frequencies, from −12 dB (strength 0) to −4.5 dB (strength 1, the classic bs2b default).</summary>
    public static double FeedDb(double strength) => -12 + 7.5 * Math.Clamp(strength, 0, 1);

    /// <summary>First-order side filter coefficients (b0, b1, a1; a0 = 1) for a sample rate, by the bilinear transform prewarped at the corner.</summary>
    public static (double B0, double B1, double A1) SideFilter(double strength, double sampleRate)
    {
        double g = Math.Pow(10, FeedDb(strength) / 20);
        double wc = 2 * Math.PI * CornerHz;
        double k = wc / Math.Tan(wc / (2 * sampleRate));
        double zero = wc * (1 - g), pole = wc * (1 + g);
        double norm = pole + k;
        return ((zero + k) / norm, (zero - k) / norm, (pole - k) / norm);
    }

    /// <summary>Side gain at frequency f (linear), as Equalizer APO applies it.</summary>
    public static double SideGain(double strength, double f, double sampleRate)
    {
        var (b0, b1, a1) = SideFilter(strength, sampleRate);
        var z1 = Complex.Exp(new Complex(0, -2 * Math.PI * f / sampleRate));
        return ((b0 + b1 * z1) / (1 + a1 * z1)).Magnitude;
    }

    /// <summary>Equalizer APO line for the side filter at a sample rate.</summary>
    public static string ApoLine(double strength, double sampleRate)
    {
        var (b0, b1, a1) = SideFilter(strength, sampleRate);
        return string.Create(CultureInfo.InvariantCulture, $"Filter: ON IIR Order 1 Coefficients {b0:R} {b1:R} 1 {a1:R}");
    }

    /// <summary>Sample rates that get their own exact coefficients; any other rate uses the 48 kHz ones.</summary>
    public static readonly int[] SampleRates = [32000, 44100, 48000, 88200, 96000, 176400, 192000, 352800, 384000];
}
