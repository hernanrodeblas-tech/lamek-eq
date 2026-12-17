using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using LamekEQ.Core.Dsp;

namespace LamekEQ.Core.AutoEq;

/// <summary>One headphone result in the AutoEQ index.</summary>
public sealed record AutoEqEntry(string Name, string Source, string? Rig, string Path)
{
    public string Description => Rig is null ? Source : $"{Source} · {Rig}";
}

/// <summary>Parsed contents of a "… ParametricEQ.txt" file.</summary>
public sealed record ParametricEq(double PreampDb, IReadOnlyList<EqFilter> Filters);

/// <summary>
/// Reads the public AutoEQ database (https://github.com/jaakkopasanen/AutoEq, MIT licence):
/// results/INDEX.md lists every headphone, and each result folder has a "&lt;name&gt; ParametricEQ.txt"
/// in Equalizer APO syntax.
/// </summary>
public sealed partial class AutoEqClient(HttpClient http, string cacheDirectory)
{
    public const string DefaultBaseUrl = "https://raw.githubusercontent.com/jaakkopasanen/AutoEq/master/results/";
    public static readonly TimeSpan IndexMaxAge = TimeSpan.FromDays(7);

    /// <summary>Measurement sources ordered by AutoEQ's own preference (best first).</summary>
    private static readonly string[] PreferredSources = ["oratory1990", "crinacle", "Rtings", "Innerfidelity", "Headphone.com Legacy"];

    public string BaseUrl { get; init; } = DefaultBaseUrl;

    private IReadOnlyList<AutoEqEntry>? _index;

    [GeneratedRegex(@"^\s*-\s*\[(?<name>.*?)\]\(\./(?<path>.+)\)\s+by\s+(?<source>.+?)(?:\s+on\s+(?<rig>.+))?\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex IndexLine();

    [GeneratedRegex(@"^\s*Preamp\s*:\s*(?<db>[-+0-9.eE]+)\s*dB", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PreampLine();

    public static IReadOnlyList<AutoEqEntry> ParseIndex(string markdown)
    {
        var list = new List<AutoEqEntry>();
        foreach (var raw in markdown.Split('\n'))
        {
            var m = IndexLine().Match(raw.TrimEnd('\r'));
            if (!m.Success) continue;
            var path = Uri.UnescapeDataString(m.Groups["path"].Value);
            var rig = m.Groups["rig"].Success ? m.Groups["rig"].Value.Trim() : null;
            list.Add(new AutoEqEntry(m.Groups["name"].Value.Trim(), m.Groups["source"].Value.Trim(), rig, path));
        }
        return list;
    }

    public static ParametricEq ParseParametricEq(string text)
    {
        double preamp = 0;
        var filters = new List<EqFilter>();
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            var p = PreampLine().Match(line);
            if (p.Success)
            {
                preamp = double.Parse(p.Groups["db"].Value, CultureInfo.InvariantCulture);
                continue;
            }
            if (EqFilter.TryParse(line, out var f)) filters.Add(f!);
        }
        return new ParametricEq(preamp, filters);
    }

    /// <summary>Case- and accent-insensitive search; every word must match. Best sources first.</summary>
    public static IReadOnlyList<AutoEqEntry> Search(IReadOnlyList<AutoEqEntry> index, string query, int max = 50)
    {
        var words = TextSearch.Words(query);
        if (words.Length == 0) return [];
        return index
            .Select(e => (e, key: TextSearch.Normalize(e.Name)))
            .Where(x => TextSearch.Matches(x.key, words))
            .OrderByDescending(x => x.key.StartsWith(words[0], StringComparison.Ordinal))
            .ThenBy(x => SourceRank(x.e.Source))
            .ThenBy(x => x.e.Name.Length)
            .ThenBy(x => x.e.Name, StringComparer.OrdinalIgnoreCase)
            .Take(max)
            .Select(x => x.e)
            .ToList();
    }

    private static int SourceRank(string source)
    {
        int i = Array.FindIndex(PreferredSources, s => s.Equals(source, StringComparison.OrdinalIgnoreCase));
        return i < 0 ? PreferredSources.Length : i;
    }

    public static string ParametricEqUrl(string baseUrl, string path)
    {
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var encoded = string.Join('/', segments.Select(Uri.EscapeDataString));
        return $"{baseUrl}{encoded}/{Uri.EscapeDataString(segments[^1] + " ParametricEQ.txt")}";
    }

    /// <summary>Gets the index, from a cache younger than <see cref="IndexMaxAge"/> when possible.</summary>
    public async Task<IReadOnlyList<AutoEqEntry>> GetIndexAsync(bool forceRefresh = false, CancellationToken ct = default)
    {
        if (_index is not null && !forceRefresh) return _index;
        var cacheFile = Path.Combine(cacheDirectory, "autoeq-index.md");
        string? text = null;
        if (!forceRefresh && File.Exists(cacheFile) && DateTime.UtcNow - File.GetLastWriteTimeUtc(cacheFile) < IndexMaxAge)
            text = await File.ReadAllTextAsync(cacheFile, ct);
        if (text is null)
        {
            try
            {
                text = await http.GetStringAsync(BaseUrl + "INDEX.md", ct);
                AtomicFile.WriteAllText(cacheFile, text);
            }
            catch (HttpRequestException) when (File.Exists(cacheFile))
            {
                text = await File.ReadAllTextAsync(cacheFile, ct); // offline: stale cache is better than nothing
            }
        }
        return _index = ParseIndex(text);
    }

    public async Task<ParametricEq> GetParametricEqAsync(AutoEqEntry entry, CancellationToken ct = default)
    {
        var safeName = string.Concat(entry.Path.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        var cacheFile = Path.Combine(cacheDirectory, "eq", safeName + ".txt");
        string text;
        try
        {
            text = await http.GetStringAsync(ParametricEqUrl(BaseUrl, entry.Path), ct);
            AtomicFile.WriteAllText(cacheFile, text);
        }
        catch (HttpRequestException) when (File.Exists(cacheFile))
        {
            text = await File.ReadAllTextAsync(cacheFile, ct);
        }
        var eq = ParseParametricEq(text);
        if (eq.Filters.Count == 0)
            throw new InvalidDataException($"The AutoEQ result for \"{entry.Name}\" has no parametric filters.");
        return eq;
    }

    public static string CsvUrl(string baseUrl, string path)
    {
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var encoded = string.Join('/', segments.Select(Uri.EscapeDataString));
        return $"{baseUrl}{encoded}/{Uri.EscapeDataString(segments[^1] + ".csv")}";
    }

    /// <summary>The measurement ("raw") and target AutoEQ used for a result, from its CSV.</summary>
    public async Task<(FrequencyResponse Measurement, FrequencyResponse Target)> GetMeasurementAsync(string path, CancellationToken ct = default)
    {
        var csv = await CachedDownload.GetStringAsync(http, CsvUrl(BaseUrl, path), cacheDirectory, preferCache: true, ct);
        return (FrequencyResponse.FromCsvColumn(csv, "raw"), FrequencyResponse.FromCsvColumn(csv, "target"));
    }
}
