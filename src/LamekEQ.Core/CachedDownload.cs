using System.Security.Cryptography;
using System.Text;
using LamekEQ.Core.Dsp;

namespace LamekEQ.Core;

/// <summary>Text downloads kept on disk, so measurements open instantly and work offline once seen.</summary>
public static class CachedDownload
{
    /// <summary>
    /// <paramref name="preferCache"/>: use the cached copy when there is one (for data that never changes, like a
    /// published measurement); otherwise download and fall back to the cache only when offline.
    /// </summary>
    public static async Task<string> GetStringAsync(HttpClient http, string url, string cacheDirectory, bool preferCache, CancellationToken ct = default)
    {
        var file = Path.Combine(cacheDirectory, "downloads", Hash(url) + ".txt");
        if (preferCache && File.Exists(file)) return await File.ReadAllTextAsync(file, ct);
        try
        {
            var text = await http.GetStringAsync(url, ct);
            AtomicFile.WriteAllText(file, text);
            return text;
        }
        catch (HttpRequestException) when (File.Exists(file))
        {
            return await File.ReadAllTextAsync(file, ct);
        }
    }

    private static string Hash(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)))[..24].ToLowerInvariant();
}
