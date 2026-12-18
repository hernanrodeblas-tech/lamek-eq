using LamekEQ.Core.Updates;

namespace LamekEQ.Core.Tests;

public class ReleaseCheckTests
{
    private const string Sha = "3f1a9c0e5b7d2468ace013579bdf2468ace013579bdf2468ace013579bdf2468";

    private static string Json(string tag, string assetUrl = "https://github.com/hernanrodeblas-tech/lamek-eq/releases/download/v1.2.0/LamekEQ-Setup.exe",
        bool prerelease = false, string digest = "sha256:" + Sha) => $$"""
        {
          "tag_name": "{{tag}}", "draft": false, "prerelease": {{(prerelease ? "true" : "false")}},
          "html_url": "https://github.com/hernanrodeblas-tech/lamek-eq/releases/tag/{{tag}}",
          "assets": [
            { "name": "LamekEQ-win-x64.zip", "size": 1, "browser_download_url": "https://github.com/hernanrodeblas-tech/lamek-eq/releases/download/{{tag}}/LamekEQ-win-x64.zip" },
            { "name": "LamekEQ-Setup.exe", "size": 50331648, "digest": "{{digest}}", "browser_download_url": "{{assetUrl}}" }
          ]
        }
        """;

    [Fact]
    public void Reads_the_installer_of_the_latest_release()
    {
        var r = ReleaseCheck.Parse(Json("v1.2.0"))!;
        Assert.Equal(new Version(1, 2, 0, 0), r.Version);
        Assert.EndsWith("/v1.2.0/LamekEQ-Setup.exe", r.SetupUrl);
        Assert.Equal(50331648, r.SetupSize);
        Assert.Equal(Sha, r.SetupSha256);
        Assert.EndsWith("/releases/tag/v1.2.0", r.PageUrl);
    }

    [Theory]
    [InlineData("1.0.0.0", true)]
    [InlineData("1.1.9", true)]
    [InlineData("1.2.0.0", false)]
    [InlineData("1.2", false)]
    [InlineData("1.3.0", false)]
    public void Newer_only_when_the_release_is_ahead(string current, bool newer) =>
        Assert.Equal(newer, ReleaseCheck.IsNewer(ReleaseCheck.Parse(Json("v1.2.0"))!, Version.Parse(current)));

    [Fact]
    public void Prereleases_and_odd_tags_are_not_offered()
    {
        Assert.Null(ReleaseCheck.Parse(Json("v1.2.0", prerelease: true)));
        Assert.Null(ReleaseCheck.Parse(Json("v1.2.0-beta")));
        Assert.Null(ReleaseCheck.Parse(Json("latest")));
        Assert.Null(ReleaseCheck.Parse("not json"));
        Assert.Null(ReleaseCheck.Parse("[]"));
    }

    [Fact]
    public void Installer_only_from_the_projects_own_releases()
    {
        var r = ReleaseCheck.Parse(Json("v1.2.0", assetUrl: "https://example.com/LamekEQ-Setup.exe"))!;
        Assert.Null(r.SetupUrl);
    }

    [Fact]
    public void Bad_digest_is_ignored()
    {
        Assert.Null(ReleaseCheck.Parse(Json("v1.2.0", digest: "sha1:abc"))!.SetupSha256);
        Assert.Null(ReleaseCheck.ParseDigest("sha256:xyz"));
        Assert.Equal(Sha, ReleaseCheck.ParseDigest("SHA256:" + Sha.ToUpperInvariant()));
    }
}

public class HesuviDetectionTests
{
    [Fact]
    public void Finds_an_active_HeSuVi_and_comments_it_out()
    {
        const string config = "Device: all\r\nInclude: HeSuVi\\hesuvi.txt\r\n# Include: other.txt\r\nInclude: C:\\x\\LamekEQ\\lamekeq.txt";
        Assert.True(LamekEQ.Core.Apo.ApoConfigWriter.IsActiveHesuviText(config));
        var off = LamekEQ.Core.Apo.ApoConfigWriter.WithoutHesuvi(config);
        Assert.False(LamekEQ.Core.Apo.ApoConfigWriter.IsActiveHesuviText(off));
        Assert.Contains("Include: C:\\x\\LamekEQ\\lamekeq.txt", off);
        Assert.Contains("# Lamek EQ (HeSuVi desactivado): Include: HeSuVi\\hesuvi.txt", off);
    }

    [Fact]
    public void A_commented_HeSuVi_is_not_active() =>
        Assert.False(LamekEQ.Core.Apo.ApoConfigWriter.IsActiveHesuviText("# Include: HeSuVi\\hesuvi.txt\n"));
}
