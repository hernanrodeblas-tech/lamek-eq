using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace LamekEQ.Core.Dsp;

/// <summary>Filter shapes that both AutoEQ and Equalizer APO understand.</summary>
public enum FilterType
{
    /// <summary>Peaking (bell) filter.</summary>
    Peak,
    /// <summary>Low shelf with adjustable Q.</summary>
    LowShelf,
    /// <summary>High shelf with adjustable Q.</summary>
    HighShelf,
}

/// <summary>
/// One second-order parametric filter. Coefficients follow the RBJ "Audio EQ Cookbook",
/// which is what Equalizer APO uses for PK / LSC / HSC with a Q value.
/// </summary>
public sealed record EqFilter(FilterType Type, double FrequencyHz, double GainDb, double Q, bool Enabled = true)
{
    private static readonly Regex LinePattern = new(
        @"^\s*Filter(?:\s+\d+)?\s*:\s*(?<on>ON|OFF)\s+(?<type>PK|PEQ|LSC|HSC)\s+Fc\s+(?<fc>[-+0-9.eE]+)\s*Hz\s+Gain\s+(?<gain>[-+0-9.eE]+)\s*dB\s+Q\s+(?<q>[-+0-9.eE]+)\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Equalizer APO type code.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string ApoCode => Type switch
    {
        FilterType.Peak => "PK",
        FilterType.LowShelf => "LSC",
        FilterType.HighShelf => "HSC",
        _ => throw new InvalidOperationException(),
    };

    /// <summary>Renders the filter as an Equalizer APO config line.</summary>
    public string ToApoLine() => string.Create(CultureInfo.InvariantCulture,
        $"Filter: {(Enabled ? "ON" : "OFF")} {ApoCode} Fc {FrequencyHz:0.##} Hz Gain {GainDb:0.##} dB Q {Q:0.###}");

    /// <summary>Parses an Equalizer APO / AutoEQ "Filter n: ON PK Fc ... Hz Gain ... dB Q ..." line.</summary>
    public static bool TryParse(string line, out EqFilter? filter)
    {
        filter = null;
        var m = LinePattern.Match(line);
        if (!m.Success) return false;
        var type = m.Groups["type"].Value.ToUpperInvariant() switch
        {
            "LSC" => FilterType.LowShelf,
            "HSC" => FilterType.HighShelf,
            _ => FilterType.Peak,
        };
        var inv = CultureInfo.InvariantCulture;
        if (!double.TryParse(m.Groups["fc"].Value, NumberStyles.Float, inv, out var fc) ||
            !double.TryParse(m.Groups["gain"].Value, NumberStyles.Float, inv, out var gain) ||
            !double.TryParse(m.Groups["q"].Value, NumberStyles.Float, inv, out var q) ||
            fc <= 0 || q <= 0)
            return false;
        filter = new EqFilter(type, fc, gain, q, m.Groups["on"].Value.Equals("ON", StringComparison.OrdinalIgnoreCase));
        return true;
    }

    /// <summary>Normalised biquad coefficients (a0 = 1) at the given sample rate.</summary>
    public (double b0, double b1, double b2, double a1, double a2) Coefficients(double sampleRate)
    {
        double a = Math.Pow(10, GainDb / 40.0);
        double w0 = 2 * Math.PI * Math.Min(FrequencyHz, sampleRate * 0.499) / sampleRate;
        double cos = Math.Cos(w0);
        double alpha = Math.Sin(w0) / (2 * Q);
        double sqA2Alpha = 2 * Math.Sqrt(a) * alpha;
        double b0, b1, b2, a0, a1, a2;
        switch (Type)
        {
            case FilterType.LowShelf:
                b0 = a * ((a + 1) - (a - 1) * cos + sqA2Alpha);
                b1 = 2 * a * ((a - 1) - (a + 1) * cos);
                b2 = a * ((a + 1) - (a - 1) * cos - sqA2Alpha);
                a0 = (a + 1) + (a - 1) * cos + sqA2Alpha;
                a1 = -2 * ((a - 1) + (a + 1) * cos);
                a2 = (a + 1) + (a - 1) * cos - sqA2Alpha;
                break;
            case FilterType.HighShelf:
                b0 = a * ((a + 1) + (a - 1) * cos + sqA2Alpha);
                b1 = -2 * a * ((a - 1) + (a + 1) * cos);
                b2 = a * ((a + 1) + (a - 1) * cos - sqA2Alpha);
                a0 = (a + 1) - (a - 1) * cos + sqA2Alpha;
                a1 = 2 * ((a - 1) - (a + 1) * cos);
                a2 = (a + 1) - (a - 1) * cos - sqA2Alpha;
                break;
            default:
                b0 = 1 + alpha * a;
                b1 = -2 * cos;
                b2 = 1 - alpha * a;
                a0 = 1 + alpha / a;
                a1 = -2 * cos;
                a2 = 1 - alpha / a;
                break;
        }
        return (b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0);
    }

    /// <summary>Magnitude response in dB at each of <paramref name="freqs"/> (coefficients computed once).</summary>
    public double[] MagnitudeDb(IReadOnlyList<double> freqs, double sampleRate = 48000)
    {
        var r = new double[freqs.Count];
        if (!Enabled || GainDb == 0) return r;
        var (b0, b1, b2, a1, a2) = Coefficients(sampleRate);
        for (int i = 0; i < r.Length; i++)
        {
            double w = 2 * Math.PI * freqs[i] / sampleRate, c1 = Math.Cos(w), s1 = Math.Sin(w), c2 = Math.Cos(2 * w), s2 = Math.Sin(2 * w);
            double nr = b0 + b1 * c1 + b2 * c2, ni = -(b1 * s1 + b2 * s2);
            double dr = 1 + a1 * c1 + a2 * c2, di = -(a1 * s1 + a2 * s2);
            r[i] = 10 * Math.Log10(Math.Max((nr * nr + ni * ni) / (dr * dr + di * di), 1e-24));
        }
        return r;
    }

    /// <summary>Magnitude response in dB at frequency <paramref name="f"/>.</summary>
    public double MagnitudeDb(double f, double sampleRate = 48000)
    {
        if (!Enabled || GainDb == 0) return 0;
        var (b0, b1, b2, a1, a2) = Coefficients(sampleRate);
        var w = 2 * Math.PI * f / sampleRate;
        var z1 = Complex.FromPolarCoordinates(1, -w);
        var z2 = z1 * z1;
        var h = (b0 + b1 * z1 + b2 * z2) / (1 + a1 * z1 + a2 * z2);
        return 20 * Math.Log10(Math.Max(h.Magnitude, 1e-12));
    }
}
