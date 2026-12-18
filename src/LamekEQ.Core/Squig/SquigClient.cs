using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.RegularExpressions;
using LamekEQ.Core.Dsp;

namespace LamekEQ.Core.Squig;

/// <summary>One measurement database of a squig.link reviewer (a reviewer may have IEM, headphone… databases).</summary>
public sealed record SquigDatabase(string Username, string SiteName, string Type, string Url);

/// <summary>A measured model (or one variant of it: ear tips, filter, insert depth…).</summary>
public sealed record SquigEntry(string Brand, string Model, string Variant, string File, SquigDatabase Database)
{
    public string Name => string.IsNullOrWhiteSpace(Variant) ? $"{Brand} {Model}" : $"{Brand} {Model} {Variant}";
    public string Description => $"{Database.SiteName} · {Database.Type}";
}

/// <summary>A target curve for the fit, and which kinds of database it suits.</summary>
public sealed record SquigTarget(string Name, string Url, string[] Types);

/// <summary>
/// Reads the reviewer databases of the squig.link network (https://squig.link): the site list, each
/// database's phone_book.json, and the L/R measurement files. Measurements belong to their reviewers and are
/// only downloaded at run time, never redistributed. Reviewers who opted out of cross-site search (the list
/// squig.link itself publishes) are left out.
/// </summary>
public sealed partial class SquigClient(HttpClient http, string cacheDirectory)
{
    public const string SitesUrl = "https://squig.link/squigsites.json";
    public const string SitesScriptUrl = "https://squig.link/squigsites.js";
    public static readonly TimeSpan IndexMaxAge = TimeSpan.FromDays(7);

    /// <summary>squig.link's own opt-out list at the time of writing; the live list is read when reachable.</summary>
    private static readonly string[] FallbackOptedOut =
        ["64audio", "bloomaudio", "cammyfi", "crinacle", "eliseaudio", "hbb", "headphonezone", "joycesreview", "kr0mka", "graph", "vsg"];

    /// <summary>Database types whose measurements are comparable to the targets below.</summary>
    public static readonly string[] SupportedTypes = ["IEMs", "Earbuds", "5128", "Headphones"];

    public static IReadOnlyList<SquigTarget> Targets { get; } =
    [
        new("Harman IE 2019", "https://squig.link/data/Harman%20IE%202019%20Target.txt", ["IEMs", "Earbuds"]),
        new("Super 22", "https://squig.link/data/Super%2022%20Target.txt", ["IEMs", "Earbuds"]),
        new("Super 21", "https://squig.link/data/Super%2021%20Target.txt", ["IEMs", "Earbuds"]),
        new("Crinacle Neutral 2023", "https://squig.link/data/Crinacle%20Neutral%202023%20Target.txt", ["IEMs", "Earbuds"]),
        new("Precogvision", "https://squig.link/data/Precogvision%20Target.txt", ["IEMs", "Earbuds"]),
        new("RikudouGoku", "https://squig.link/data/RikudouGoku%20Target.txt", ["IEMs", "Earbuds"]),
        new("Banbeucmas", "https://squig.link/data/Banbeucmas%20Target.txt", ["IEMs", "Earbuds"]),
        new("Diffuse Field (B&K 5128)", "https://squig.link/data/%E2%88%86%205128DF%20Target.txt", ["5128"]),
        new("Diffuse Field −10 dB tilt (B&K 5128)", "https://squig.link/data/%E2%88%86%205128DF%20-%2010dB%20Tilt%20Target.txt", ["5128"]),
        new("Harman MoA 2025 (B&K 5128)", "https://squig.link/data/%E2%88%86%20Harman%20MoA%202025%20Target.txt", ["5128"]),
        new("JM-1 −10 dB tilt (B&K 5128)", "https://squig.link/data/%E2%88%86%20JM-1%20-%2010dB%20Tilt%20Target.txt", ["5128"]),
        new("Harman 2015 (over-ear)", "https://squig.link/headphones/data/Harman%202015%20Target.txt", ["Headphones"]),
        new("KEMAR DF 10 dB tilt (over-ear)", "https://squig.link/headphones/data/KEMAR%20DF%20%28KB006x%29%2010dB%20Tilt%20Target.txt", ["Headphones"]),
        new("Super OE (over-ear)", "https://squig.link/headphones/data/Super%20OE%20Target.txt", ["Headphones"]),
        new("Sennheiser HD 600 (over-ear)", "https://squig.link/headphones/data/Sennheiser%20HD%20600%20Target.txt", ["Headphones"]),
    ];

    public static SquigTarget DefaultTarget(string databaseType) =>
        Targets.FirstOrDefault(t => t.Types.Contains(databaseType)) ?? Targets[0];

    private IReadOnlyList<SquigEntry>? _index;

    // ───────────── Parsing (pure, unit-tested) ─────────────

    public static IReadOnlyList<SquigDatabase> ParseSites(string json, ISet<string> optedOut)
    {
        var list = new List<SquigDatabase>();
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        foreach (var site in doc.RootElement.EnumerateArray())
        {
            var username = Str(site, "username");
            if (username is null || optedOut.Contains(username)) continue;
            var name = Str(site, "name") ?? username;
            string? baseUrl = Str(site, "urlType") switch
            {
                "root" => "https://squig.link",
                "altDomain" => Str(site, "altDomain")?.TrimEnd('/'),
                "subdomain" => $"https://{username}.squig.link",
                _ => $"https://squig.link/lab/{username}",
            };
            if (baseUrl is null || !site.TryGetProperty("dbs", out var dbs)) continue;
            foreach (var db in dbs.EnumerateArray())
            {
                var type = Str(db, "type") ?? "";
                if (!SupportedTypes.Contains(type)) continue;
                var folder = Str(db, "folder") ?? "/";
                if (!folder.StartsWith('/')) folder = "/" + folder;
                if (!folder.EndsWith('/')) folder += "/";
                list.Add(new SquigDatabase(username, name, type, baseUrl + folder));
            }
        }
        return list;
    }

    [GeneratedRegex(@"optedOut\s*=\s*\[(?<list>[^\]]*)\]")]
    private static partial Regex OptedOutPattern();

    [GeneratedRegex(@"['""](?<name>[^'""]+)['""]")]
    private static partial Regex QuotedPattern();

    /// <summary>Reads the <c>optedOut = [...]</c> array from squig.link's own script.</summary>
    public static HashSet<string> ParseOptedOut(string script)
    {
        var m = OptedOutPattern().Match(script);
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (m.Success)
            foreach (Match q in QuotedPattern().Matches(m.Groups["list"].Value)) set.Add(q.Groups["name"].Value);
        return set;
    }

    public static IReadOnlyList<SquigEntry> ParsePhoneBook(string json, SquigDatabase db)
    {
        var list = new List<SquigEntry>();
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        foreach (var brand in doc.RootElement.EnumerateArray())
        {
            var brandName = Str(brand, "name") ?? "";
            if (brandName.StartsWith('_') || !brand.TryGetProperty("phones", out var phones)) continue; // "_EQ" sandboxes
            foreach (var phone in phones.EnumerateArray())
            {
                var model = Str(phone, "name");
                if (model is null || !phone.TryGetProperty("file", out var file)) continue;
                if (file.ValueKind == JsonValueKind.String)
                {
                    list.Add(new SquigEntry(brandName, model, "", file.GetString()!, db));
                    continue;
                }
                if (file.ValueKind != JsonValueKind.Array) continue;
                var files = file.EnumerateArray().Where(f => f.ValueKind == JsonValueKind.String).Select(f => f.GetString()!).ToArray();
                var suffixes = phone.TryGetProperty("suffix", out var s) && s.ValueKind == JsonValueKind.Array
                    ? s.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.String ? x.GetString()! : "").ToArray()
                    : [];
                for (int i = 0; i < files.Length; i++)
                {
                    var variant = i < suffixes.Length ? suffixes[i].Trim() : "";
                    // Unlabelled variants: tell them apart by what their file name adds to the model's name.
                    if (variant.Length == 0 && files.Length > 1 && i > 0) variant = VariantFromFile(files[i], files[0], brandName, model);
                    list.Add(new SquigEntry(brandName, model, variant, files[i], db));
                }
            }
        }
        return list;
    }

    private static string VariantFromFile(string file, string firstFile, string brand, string model)
    {
        foreach (var prefix in new[] { firstFile, $"{brand} {model}", model })
            if (file.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && file.Length > prefix.Length)
                return file[prefix.Length..].Trim(' ', '-', '_', '(', ')');
        return file;
    }

    private static string? Str(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    public static IReadOnlyList<SquigEntry> Search(IReadOnlyList<SquigEntry> index, string query, int max = 60)
    {
        var words = TextSearch.Words(query);
        if (words.Length == 0) return [];
        return index
            .Select(e => (e, key: TextSearch.Normalize(e.Name)))
            .Where(x => TextSearch.Matches(x.key, words))
            .OrderByDescending(x => x.key.StartsWith(words[0], StringComparison.Ordinal))
            .ThenBy(x => string.IsNullOrEmpty(x.e.Variant) ? 0 : 1)
            .ThenBy(x => x.e.Name.Length)
            .ThenBy(x => x.e.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.e.Database.SiteName, StringComparer.OrdinalIgnoreCase)
            .Take(max)
            .Select(x => x.e)
            .ToList();
    }

    /// <summary>
    /// Other measurements of the same model (and variant) in databases of the same kind, at most one per
    /// reviewer database — what "average with other measurements" combines.
    /// </summary>
    public static IReadOnlyList<SquigEntry> FindSameModel(IReadOnlyList<SquigEntry> index, SquigEntry entry)
    {
        var key = TextSearch.Normalize(entry.Name).Replace(" ", "");
        return index
            .Where(e => e.Database.Type == entry.Database.Type
                        && e.Database.Url != entry.Database.Url
                        && TextSearch.Normalize(e.Name).Replace(" ", "") == key)
            .GroupBy(e => e.Database.Url)
            .Select(g => g.First())
            .ToList();
    }

    /// <summary>Normalized average of several measurements (each one the average of its L and R channels).</summary>
    public async Task<FrequencyResponse> GetAverageMeasurementAsync(IReadOnlyList<SquigEntry> entries, CancellationToken ct = default)
    {
        var all = await Task.WhenAll(entries.Select(e => GetMeasurementAsync(e, ct)));
        return all.Length == 1 ? all[0] : FrequencyResponse.AverageNormalized(all);
    }

    public static SquigEntry FromRef(Profiles.SquigMeasurementRef r) =>
        new("", Path.GetFileName(r.File), "", r.File, new SquigDatabase("", r.SiteName, r.DatabaseType, r.DatabaseUrl));

    public static Profiles.SquigMeasurementRef ToRef(SquigEntry e) =>
        new(e.Database.SiteName, e.Database.Type, e.Database.Url, e.File);

    public static string MeasurementUrl(SquigEntry e, string channel) =>
        $"{e.Database.Url}data/{Uri.EscapeDataString($"{e.File} {channel}.txt")}";

    // ───────────── Network ─────────────

    private sealed record CachedIndex(DateTime FetchedUtc, List<CachedEntry> Entries);
    private sealed record CachedEntry(string B, string M, string V, string F, int D);
    private sealed record CachedFile(List<SquigDatabase> Databases, CachedIndex Index);

    /// <summary>
    /// All models of all databases, from a cache younger than <see cref="IndexMaxAge"/> when possible.
    /// Building it downloads ~150 small phone books; databases that fail are skipped.
    /// </summary>
    public async Task<IReadOnlyList<SquigEntry>> GetIndexAsync(IProgress<(int Done, int Total)>? progress = null,
        bool forceRefresh = false, CancellationToken ct = default)
    {
        if (_index is not null && !forceRefresh) return _index;
        var cacheFile = Path.Combine(cacheDirectory, "squig-index.json");
        if (!forceRefresh && TryLoadCache(cacheFile, out var cached) && DateTime.UtcNow - cached.FetchedUtc < IndexMaxAge)
            return _index = cached.Entries;

        try
        {
            var built = await BuildIndexAsync(progress, ct);
            Save(cacheFile, built);
            return _index = built;
        }
        catch (HttpRequestException) when (TryLoadCache(cacheFile, out var stale))
        {
            return _index = stale.Entries; // offline: a stale index is better than none
        }
    }

    private async Task<List<SquigEntry>> BuildIndexAsync(IProgress<(int, int)>? progress, CancellationToken ct)
    {
        HashSet<string> optedOut;
        try { optedOut = ParseOptedOut(await http.GetStringAsync(SitesScriptUrl, ct)); }
        catch (HttpRequestException) { optedOut = []; }
        if (optedOut.Count == 0) optedOut = new HashSet<string>(FallbackOptedOut, StringComparer.OrdinalIgnoreCase);

        var databases = ParseSites(await http.GetStringAsync(SitesUrl, ct), optedOut);
        var results = new ConcurrentBag<(int Order, IReadOnlyList<SquigEntry> Entries)>();
        int done = 0;
        progress?.Report((0, databases.Count));
        await Parallel.ForEachAsync(databases.Select((db, i) => (db, i)),
            new ParallelOptions { MaxDegreeOfParallelism = 12, CancellationToken = ct },
            async (item, token) =>
            {
                try
                {
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                    timeout.CancelAfter(TimeSpan.FromSeconds(15));
                    var json = await http.GetStringAsync(item.db.Url + "data/phone_book.json", timeout.Token);
                    results.Add((item.i, ParsePhoneBook(json, item.db)));
                }
                catch (Exception e) when (e is HttpRequestException or JsonException or TaskCanceledException or InvalidOperationException)
                {
                    // One reviewer's site being down must not break the search.
                }
                progress?.Report((Interlocked.Increment(ref done), databases.Count));
            });
        ct.ThrowIfCancellationRequested();
        return results.OrderBy(r => r.Order).SelectMany(r => r.Entries).ToList();
    }

    private static bool TryLoadCache(string file, out (DateTime FetchedUtc, List<SquigEntry> Entries) index)
    {
        index = default;
        try
        {
            if (!File.Exists(file)) return false;
            var c = JsonSerializer.Deserialize<CachedFile>(File.ReadAllText(file));
            if (c is null) return false;
            index = (c.Index.FetchedUtc, c.Index.Entries.Select(e => new SquigEntry(e.B, e.M, e.V, e.F, c.Databases[e.D])).ToList());
            return true;
        }
        catch (Exception e) when (e is JsonException or IOException or ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private static void Save(string file, List<SquigEntry> entries)
    {
        var dbs = entries.Select(e => e.Database).Distinct().ToList();
        var ids = dbs.Select((d, i) => (d, i)).ToDictionary(x => x.d, x => x.i);
        var c = new CachedFile(dbs, new CachedIndex(DateTime.UtcNow,
            entries.Select(e => new CachedEntry(e.Brand, e.Model, e.Variant, e.File, ids[e.Database])).ToList()));
        AtomicFile.WriteAllText(file, JsonSerializer.Serialize(c));
    }

    /// <summary>Average of the left and right channel measurements (either one alone if the other is missing).</summary>
    public async Task<FrequencyResponse> GetMeasurementAsync(SquigEntry entry, CancellationToken ct = default)
    {
        var (left, right) = await GetChannelsAsync(entry, ct);
        return left is not null && right is not null ? FrequencyResponse.Average([left, right]) : (left ?? right)!;
    }

    /// <summary>The left and right channel measurements; either may be null when the reviewer published only one.</summary>
    public async Task<(FrequencyResponse? Left, FrequencyResponse? Right)> GetChannelsAsync(SquigEntry entry, CancellationToken ct = default)
    {
        async Task<FrequencyResponse?> One(string ch)
        {
            try { return FrequencyResponse.Parse(await CachedDownload.GetStringAsync(http, MeasurementUrl(entry, ch), cacheDirectory, preferCache: true, ct)); }
            catch (Exception e) when (e is HttpRequestException or InvalidDataException) { return null; }
        }
        var left = await One("L");
        var right = await One("R");
        if (left is null && right is null)
            throw new InvalidDataException($"No measurement files found for \"{entry.Name}\" on {entry.Database.SiteName}.");
        return (left, right);
    }

    /// <summary>Target curves are reference data that does not change: downloaded once, then read from disk.</summary>
    public async Task<FrequencyResponse> GetTargetAsync(SquigTarget target, CancellationToken ct = default) =>
        FrequencyResponse.Parse(await CachedDownload.GetStringAsync(http, target.Url, cacheDirectory, preferCache: true, ct));
}
