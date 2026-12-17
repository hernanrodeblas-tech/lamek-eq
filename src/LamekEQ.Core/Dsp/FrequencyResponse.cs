using System.Globalization;

namespace LamekEQ.Core.Dsp;

/// <summary>A magnitude response: ascending frequencies (Hz) with levels (dB).</summary>
public sealed record FrequencyResponse(double[] Hz, double[] Db)
{
    /// <summary>
    /// Parses REW / squig.link text exports: "*" comment lines and headers are skipped, and each data line
    /// holds frequency and level (and optionally phase), separated by spaces, tabs, commas or semicolons.
    /// </summary>
    public static FrequencyResponse Parse(string text)
    {
        var points = new SortedDictionary<double, double>();
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] is '*' or '#') continue;
            // Tab- or semicolon-separated exports from a comma-decimal locale ("28,28\t-3,5"): the comma is
            // a decimal mark there. Otherwise the comma separates columns ("28.28,-3.5").
            bool commaIsDecimal = line.Contains('\t') || line.Contains(';');
            var parts = commaIsDecimal
                ? line.Replace(',', '.').Split([' ', '\t', ';'], StringSplitOptions.RemoveEmptyEntries)
                : line.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) continue;
            if (!double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ||
                !double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var db))
                continue;
            if (f > 0 && double.IsFinite(db)) points[f] = db;
        }
        if (points.Count < 10) throw new InvalidDataException("Not a frequency response: too few data points.");
        return new FrequencyResponse([.. points.Keys], [.. points.Values]);
    }

    /// <summary>Level at <paramref name="f"/>, linearly interpolated over log-frequency and held at the ends.</summary>
    public double At(double f)
    {
        if (f <= Hz[0]) return Db[0];
        if (f >= Hz[^1]) return Db[^1];
        int hi = Array.BinarySearch(Hz, f);
        if (hi >= 0) return Db[hi];
        hi = ~hi;
        int lo = hi - 1;
        double t = Math.Log(f / Hz[lo]) / Math.Log(Hz[hi] / Hz[lo]);
        return Db[lo] + t * (Db[hi] - Db[lo]);
    }

    public double[] Sample(IReadOnlyList<double> freqs) => freqs.Select(At).ToArray();

    /// <summary>Copy shifted so its mean level over <paramref name="loHz"/>–<paramref name="hiHz"/> is 0 dB.</summary>
    public FrequencyResponse Normalized(double loHz = 300, double hiHz = 3000)
    {
        var band = ResponseCalculator.LogFrequencies(24).Where(f => f >= loHz && f <= hiHz).ToArray();
        double mean = band.Average(At);
        return new FrequencyResponse(Hz, Db.Select(d => d - mean).ToArray());
    }

    /// <summary>
    /// Average of measurements by different people or rigs: each is first normalized in the midrange,
    /// so a louder measurement does not dominate.
    /// </summary>
    public static FrequencyResponse AverageNormalized(IReadOnlyList<FrequencyResponse> responses) =>
        Average(responses.Select(r => r.Normalized()).ToList());

    /// <summary>Parses one numeric column of a CSV with a header row (e.g. AutoEQ's "frequency,raw,…,target").</summary>
    public static FrequencyResponse FromCsvColumn(string csv, string column)
    {
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var header = lines[0].Split(',');
        int fi = Array.IndexOf(header, "frequency"), ci = Array.IndexOf(header, column);
        if (fi < 0 || ci < 0) throw new InvalidDataException($"CSV has no \"frequency\" and \"{column}\" columns.");
        var points = new SortedDictionary<double, double>();
        foreach (var line in lines.Skip(1))
        {
            var p = line.Split(',');
            if (p.Length <= Math.Max(fi, ci)) continue;
            if (double.TryParse(p[fi], NumberStyles.Float, CultureInfo.InvariantCulture, out var f) &&
                double.TryParse(p[ci], NumberStyles.Float, CultureInfo.InvariantCulture, out var db) && f > 0 && double.IsFinite(db))
                points[f] = db;
        }
        if (points.Count < 10) throw new InvalidDataException("Not a frequency response: too few data points.");
        return new FrequencyResponse([.. points.Keys], [.. points.Values]);
    }

    /// <summary>Per-frequency average of several responses in dB (e.g. left and right channels).</summary>
    public static FrequencyResponse Average(IReadOnlyList<FrequencyResponse> responses)
    {
        if (responses.Count == 1) return responses[0];
        var grid = responses.SelectMany(r => r.Hz).Distinct().Order().ToArray();
        return new FrequencyResponse(grid, grid.Select(f => responses.Average(r => r.At(f))).ToArray());
    }
}
