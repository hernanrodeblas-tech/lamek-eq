using System.Text.Json;

namespace LamekEQ.Core.Updates;

/// <summary>A published version, as GitHub's "latest release" describes it.</summary>
/// <param name="SetupSha256">Hex SHA-256 of the installer that GitHub computed when it was uploaded, if given.</param>
public sealed record ReleaseInfo(Version Version, string Tag, string PageUrl, string? SetupUrl, long SetupSize, string? SetupSha256);

/// <summary>
/// Finding out whether a newer Lamek EQ is out: one request to GitHub's public API for the latest release of the
/// project's repository. Nothing about the user is sent (only the app's name and version, as the user agent).
/// </summary>
public static class ReleaseCheck
{
    public const string Repo = "hernanrodeblas-tech/lamek-eq";
    public const string LatestApiUrl = "https://api.github.com/repos/" + Repo + "/releases/latest";
    public const string ReleasesPage = "https://github.com/" + Repo + "/releases";
    public const string SetupAsset = "LamekEQ-Setup.exe";

    /// <summary>Downloads are only taken from the project's own releases, whatever the answer says.</summary>
    private const string DownloadPrefix = "https://github.com/" + Repo + "/releases/download/";

    /// <summary>"v1.2.3" → 1.2.3; null for anything else (pre-release suffixes included: those are not offered).</summary>
    public static Version? ParseTag(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return null;
        var t = tag.Trim().TrimStart('v', 'V');
        return Version.TryParse(t, out var v) && v.Major >= 0 ? Normalize(v) : null;
    }

    /// <summary>1.2 and 1.2.0.0 are the same version.</summary>
    public static Version Normalize(Version v) => new(v.Major, Math.Max(0, v.Minor), Math.Max(0, v.Build), Math.Max(0, v.Revision));

    public static bool IsNewer(ReleaseInfo release, Version current) => release.Version > Normalize(current);

    /// <summary>Reads GitHub's answer; null if it is not a usable, final release.</summary>
    public static ReleaseInfo? Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            if (Bool(root, "draft") || Bool(root, "prerelease")) return null;
            var tag = Str(root, "tag_name");
            if (ParseTag(tag) is not { } version) return null;
            var page = Str(root, "html_url") is { } p && p.StartsWith("https://github.com/" + Repo + "/", StringComparison.OrdinalIgnoreCase)
                ? p : ReleasesPage;

            string? url = null, sha = null;
            long size = 0;
            if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
                foreach (var a in assets.EnumerateArray())
                {
                    if (!string.Equals(Str(a, "name"), SetupAsset, StringComparison.OrdinalIgnoreCase)) continue;
                    var u = Str(a, "browser_download_url");
                    if (u is null || !u.StartsWith(DownloadPrefix, StringComparison.OrdinalIgnoreCase)) continue;
                    url = u;
                    size = a.TryGetProperty("size", out var s) && s.TryGetInt64(out var n) ? n : 0;
                    sha = ParseDigest(Str(a, "digest"));
                    break;
                }
            return new ReleaseInfo(version, tag!, page, url, size, sha);
        }
        catch (JsonException) { return null; }
    }

    /// <summary>"sha256:ab12…" (64 hex digits) → "ab12…" in lower case; null otherwise.</summary>
    public static string? ParseDigest(string? digest)
    {
        if (digest is null || !digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) return null;
        var hex = digest[7..].Trim().ToLowerInvariant();
        return hex.Length == 64 && hex.All(Uri.IsHexDigit) ? hex : null;
    }

    private static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static bool Bool(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;
}
