using System.Net;
using System.Text;
using System.Text.Json;
using LamekEQ.SiteBuilder;

// Builds the GitHub Pages site into _site/: a home page, the quick start and the user guide in every language, the docs/media images,
// a language-picking root page, sitemap and robots. Texts live in site/i18n/<lang>.json (the quick start's in site/i18n/start/); layout and style here and in
// site/assets. Usage: dotnet run --project tools/SiteBuilder [repoRoot] [outputDir]
var root = Path.GetFullPath(args.Length > 0 ? args[0] : Directory.GetCurrentDirectory());
var output = Path.GetFullPath(args.Length > 1 ? args[1] : Path.Combine(root, "_site"));
const string Repo = "hernanrodeblas-tech/lamek-eq";
const string SiteUrl = "https://hernanrodeblas-tech.github.io/lamek-eq/";
const string Download = $"https://github.com/{Repo}/releases/latest/download/LamekEQ-Setup.exe";
const string DownloadZip = $"https://github.com/{Repo}/releases/latest/download/LamekEQ-win-x64.zip";

(string Code, string Guide, string Technical)[] languages =
[
    ("es", "guia.md", "tecnico.md"), ("en", "guide.md", "technical.md"), ("fr", "guide.fr.md", "technical.fr.md"),
    ("de", "guide.de.md", "technical.de.md"), ("it", "guide.it.md", "technical.it.md"), ("pt", "guide.pt.md", "technical.pt.md"),
];

if (Directory.Exists(output)) Directory.Delete(output, recursive: true);
Directory.CreateDirectory(output);
CopyDirectory(Path.Combine(root, "site", "assets"), Path.Combine(output, "assets"));
CopyDirectory(Path.Combine(root, "docs", "media"), Path.Combine(output, "media"));

var texts = languages.ToDictionary(l => l.Code, l => JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "site", "i18n", l.Code + ".json"))).RootElement);
var starts = languages.ToDictionary(l => l.Code, l => JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "site", "i18n", "start", l.Code + ".json"))).RootElement);
var glyph = File.ReadAllText(Path.Combine(root, "site", "assets", "glyph-inline.svg"));

foreach (var (code, guideFile, technicalFile) in languages)
{
    var t = texts[code];
    var dir = Directory.CreateDirectory(Path.Combine(output, code)).FullName;
    File.WriteAllText(Path.Combine(dir, "index.html"), Page(code, t, "", t.S("title"), t.S("description"), Home(code, t)));
    File.WriteAllText(Path.Combine(dir, "quickstart.html"), Page(code, t, "quickstart.html", starts[code].S("title"), starts[code].S("description"), QuickStart(code, t, starts[code])));

    // The guide, with its own contents list. Links between guides and back to the README point into the site.
    var headings = new List<Markdown.Heading>();
    var md = File.ReadAllText(Path.Combine(root, "docs", guideFile));
    var body = Markdown.ToHtml(md, url => GuideUrl(url), headings);
    var toc = new StringBuilder($"<nav class=\"toc\" aria-label=\"{H(t.S("guide.toc"))}\"><p>{H(t.S("guide.toc"))}</p><ol>");
    foreach (var h in headings.Where(h => h.Level == 2)) toc.Append($"<li><a href=\"#{h.Id}\">{H(h.Text)}</a></li>");
    toc.Append("</ol></nav>");
    File.WriteAllText(Path.Combine(dir, "guide.html"), Page(code, t, "guide.html", $"{t.S("guide.title")} · Lamek EQ", t.S("guide.description"),
        $"<div class=\"guide\">{toc}<article class=\"prose\">{body}</article></div>"));

    // The technical reference: the same layout and its own contents list.
    var techHeadings = new List<Markdown.Heading>();
    var techBody = Markdown.ToHtml(File.ReadAllText(Path.Combine(root, "docs", technicalFile)), url => GuideUrl(url), techHeadings);
    var techToc = new StringBuilder($"<nav class=\"toc\" aria-label=\"{H(t.S("guide.toc"))}\"><p>{H(t.S("guide.toc"))}</p><ol>");
    foreach (var h in techHeadings.Where(h => h.Level == 2)) techToc.Append($"<li><a href=\"#{h.Id}\">{H(h.Text)}</a></li>");
    techToc.Append("</ol></nav>");
    File.WriteAllText(Path.Combine(dir, "technical.html"), Page(code, t, "technical.html", $"{t.S("technical.title")} · Lamek EQ", t.S("technical.description"),
        $"<div class=\"guide\">{techToc}<article class=\"prose\">{techBody}</article></div>"));
}

File.WriteAllText(Path.Combine(output, "index.html"), RootPage());
File.WriteAllText(Path.Combine(output, "404.html"), RootPage());
File.WriteAllText(Path.Combine(output, "robots.txt"), $"User-agent: *\nAllow: /\nSitemap: {SiteUrl}sitemap.xml\n");
File.WriteAllText(Path.Combine(output, "sitemap.xml"), Sitemap());
File.WriteAllText(Path.Combine(output, ".nojekyll"), "");
Console.WriteLine($"Site written to {output}");
return;

// ───────────── Pages ─────────────

string Page(string code, JsonElement t, string file, string title, string description, string main)
{
    var alternates = string.Concat(languages.Select(l => $"<link rel=\"alternate\" hreflang=\"{l.Code}\" href=\"{SiteUrl}{l.Code}/{file}\">"));
    var options = string.Concat(languages.Select(l =>
        $"<option value=\"../{l.Code}/{file}\"{(l.Code == code ? " selected" : "")}>{H(texts[l.Code].S("langName"))}</option>"));
    var media = code == "es" ? "es" : "en";
    var app = JsonSerializer.Serialize(new Dictionary<string, object>
    {
        ["@context"] = "https://schema.org", ["@type"] = "SoftwareApplication", ["name"] = "Lamek EQ",
        ["operatingSystem"] = "Windows 10, Windows 11", ["applicationCategory"] = "MultimediaApplication",
        ["description"] = t.S("description"), ["url"] = $"{SiteUrl}{code}/", ["downloadUrl"] = Download,
        ["license"] = "https://opensource.org/licenses/MIT", ["inLanguage"] = code,
        ["offers"] = new Dictionary<string, object> { ["@type"] = "Offer", ["price"] = "0", ["priceCurrency"] = "EUR" },
    });
    return $$"""
<!doctype html>
<html lang="{{code}}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{{H(title)}}</title>
<meta name="description" content="{{H(description)}}">
<link rel="canonical" href="{{SiteUrl}}{{code}}/{{file}}">
{{alternates}}<link rel="alternate" hreflang="x-default" href="{{SiteUrl}}en/{{file}}">
<link rel="icon" href="../assets/glyph.svg" type="image/svg+xml">
<link rel="stylesheet" href="../assets/style.css">
<meta property="og:type" content="website">
<meta property="og:title" content="{{H(title)}}">
<meta property="og:description" content="{{H(description)}}">
<meta property="og:image" content="{{SiteUrl}}media/{{media}}/main-dark.png">
<meta name="twitter:card" content="summary_large_image">
<script type="application/ld+json">{{app}}</script>
</head>
<body>
<header class="top">
  <a class="brand" href="./" aria-label="Lamek EQ">{{glyph}}<span>Lamek <b>EQ</b></span></a>
  <nav class="links">
    <a href="./#features">{{H(t.S("nav.features"))}}</a>
    <a href="./#install">{{H(t.S("nav.install"))}}</a>
    <a href="quickstart.html">{{H(starts[code].S("nav"))}}</a>
    <a href="guide.html">{{H(t.S("nav.guide"))}}</a>
    <a href="technical.html">{{H(t.S("nav.technical"))}}</a>
    <a href="./#deps">{{H(t.S("nav.deps"))}}</a>
    <a href="https://github.com/{{Repo}}">GitHub</a>
  </nav>
  <label class="lang"><span class="sr">{{H(t.S("nav.language"))}}</span>
    <select onchange="location.href=this.value">{{options}}</select></label>
</header>
<main>
{{main}}
</main>
<footer class="foot">
  <p><span class="motto">{{H(t.S("tagline"))}}</span></p>
  <p>{{t.S("footer")}}</p>
</footer>
</body>
</html>
""";
}

string Home(string code, JsonElement t)
{
    var media = code == "es" ? "es" : "en";
    var sb = new StringBuilder();
    sb.Append($$"""
<section class="hero">
  <div class="hero-text">
    <div class="mark">{{glyph}}</div>
    <h1>Lamek <b>EQ</b></h1>
    <p class="motto">{{H(t.S("tagline"))}}</p>
    <p class="lead">{{H(t.S("lead"))}}</p>
    <p class="cta"><a class="btn primary" href="{{Download}}">{{H(t.S("download"))}}</a>
       <a class="btn" href="quickstart.html">{{H(starts[code].S("nav"))}}</a></p>
    <p class="note">{{H(t.S("downloadNote"))}} · <a href="{{DownloadZip}}">{{H(t.S("downloadZip"))}}</a> · <a href="https://github.com/{{Repo}}">{{H(t.S("viewSource"))}}</a></p>
  </div>
  {{Picture($"media/{media}/main", t.S("heroAlt"), "shot")}}
</section>
<div class="stats">
""");
    foreach (var s in t.GetProperty("stats").EnumerateArray())
        sb.Append($"<div><strong>{H(s.S("value"))}</strong><span>{H(s.S("label"))}</span></div>");
    sb.Append("</div>\n");

    // The video, once tools\capture-media.ps1 has recorded it for this language (English otherwise).
    var videoLang = File.Exists(Path.Combine(output, "media", media, "video", "tour.mp4")) ? media
                  : File.Exists(Path.Combine(output, "media", "en", "video", "tour.mp4")) ? "en" : null;
    if (videoLang is not null)
        sb.Append($"""
<section id="video" class="video">
  <h2>{H(t.S("video.title"))}</h2>
  <video controls muted playsinline preload="metadata" poster="../media/{videoLang}/video/tour.jpg">
    <source src="../media/{videoLang}/video/tour.mp4" type="video/mp4">
  </video>
  <p class="note">{H(t.S("video.caption"))}</p>
</section>

""");

    sb.Append($$"""
<section id="features">
  <h2>{{H(t.S("features.title"))}}</h2>
""");
    var items = t.GetProperty("features").GetProperty("items").EnumerateArray().ToList();
    string Media(JsonElement f) => f.TryGetProperty("media", out var mm) && mm.GetString() is { } m
        ? m.EndsWith(".gif") ? $"<img src=\"../media/{media}/{m}\" alt=\"{H(f.S("title"))}\" loading=\"lazy\">"
                             : Picture($"media/{media}/{m}", f.S("title"), "", lazy: true)
        : "";
    // Star features: big, text and picture side by side, alternating.
    int n = 0;
    foreach (var f in items.Where(f => f.TryGetProperty("star", out var s) && s.GetBoolean()))
        sb.Append($"<article class=\"star{(n++ % 2 == 1 ? " flip" : "")}\"><div class=\"star-text\"><span class=\"num\">0{n}</span>" +
                  $"<h3>{H(f.S("title"))}</h3><p>{f.S("text")}</p></div><div class=\"star-media\">{Media(f)}</div></article>\n");
    // The rest: a mosaic of tiles of different sizes.
    sb.Append($"<h2 class=\"more\">{H(t.S("features.moreTitle"))}</h2>\n<div class=\"bento\">\n");
    foreach (var f in items.Where(f => !(f.TryGetProperty("star", out var s) && s.GetBoolean())))
    {
        var span = f.TryGetProperty("span", out var sp) ? sp.GetString() : "";
        sb.Append($"<article class=\"tile {span}\"><div class=\"tile-text\"><h3>{H(f.S("title"))}</h3><p>{f.S("text")}</p></div>" +
                  $"<div class=\"tile-media\">{Media(f)}</div></article>\n");
    }
    sb.Append($$"""
</div>
</section>
<section id="legend" class="legend">
  <div class="legend-mark">{{glyph}}</div>
  <div><h2>{{H(t.S("legend.title"))}}</h2>
  <p>{{t.S("legend.text")}}</p></div>
</section>
<section id="install">
  <h2>{{H(t.S("install.title"))}}</h2>
  <p>{{t.S("install.intro")}}</p>
  <ol class="steps">
""");
    foreach (var s in t.GetProperty("install").GetProperty("steps").EnumerateArray())
        sb.Append($"<li><h3>{H(s.S("title"))}</h3><p>{s.S("text")}</p></li>\n");
    sb.Append($"</ol>\n<p class=\"next\">{H(starts[code].S("homeText"))} <a href=\"quickstart.html\">{H(starts[code].S("homeLink"))} →</a></p>\n<h3>{H(t.S("install.optionalTitle"))}</h3>\n<ul class=\"plain\">");
    foreach (var o in t.GetProperty("install").GetProperty("optional").EnumerateArray()) sb.Append($"<li>{o.GetString()}</li>");
    sb.Append($"</ul>\n<h3>{H(t.S("install.uninstallTitle"))}</h3>\n<p>{t.S("install.uninstall")}</p>\n</section>\n");

    sb.Append($"<section id=\"deps\">\n<h2>{H(t.S("deps.title"))}</h2>\n<p>{t.S("deps.intro")}</p>\n<div class=\"table\"><table>\n<thead><tr>");
    foreach (var c in t.GetProperty("deps").GetProperty("columns").EnumerateArray()) sb.Append($"<th>{H(c.GetString()!)}</th>");
    sb.Append("</tr></thead><tbody>\n");
    var kinds = t.GetProperty("deps").GetProperty("kinds");
    foreach (var d in t.GetProperty("deps").GetProperty("items").EnumerateArray())
        sb.Append($"<tr><td><a href=\"{H(d.S("url"))}\">{H(d.S("name"))}</a></td><td>{d.S("role")}</td>" +
                  $"<td><span class=\"tag {d.S("kind")}\">{H(kinds.S(d.S("kind")))}</span></td><td>{H(d.S("license"))}</td></tr>\n");
    sb.Append("</tbody></table></div>\n</section>\n");

    sb.Append($"""
<section id="guide" class="band">
  <h2>{H(t.S("guide.title"))}</h2>
  <p>{t.S("guide.text")}</p>
  <p><a class="btn" href="guide.html">{H(t.S("guide.open"))}</a></p>
</section>
<section id="technical" class="band">
  <h2>{H(t.S("technical.title"))}</h2>
  <p>{t.S("technical.text")}</p>
  <p><a class="btn" href="technical.html">{H(t.S("technical.open"))}</a></p>
</section>
<section id="faq">
  <h2>{H(t.S("faq.title"))}</h2>
""");
    foreach (var q in t.GetProperty("faq").GetProperty("items").EnumerateArray())
        sb.Append($"<details><summary>{H(q.S("q"))}</summary><p>{q.S("a")}</p></details>\n");
    sb.Append("</section>\n");
    return sb.ToString();
}

/// <summary>The quick start: five steps with a picture each, what to do for each use, and the first things to look at if nothing changes.</summary>
string QuickStart(string code, JsonElement t, JsonElement q)
{
    var media = code == "es" ? "es" : "en";
    // The installer has its picture in every language; the app's are in Spanish and English.
    string Media(JsonElement s) => s.S("media") switch
    {
        "installer" => $"<img src=\"../media/installer/{code}.png\" alt=\"{H(s.S("title"))}\"{Size($"media/installer/{code}.png")}>",
        var m when m.EndsWith(".gif") => $"<img src=\"../media/{media}/{m}\" alt=\"{H(s.S("title"))}\" loading=\"lazy\">",
        var m => Picture($"media/{media}/{m}", s.S("title"), "", lazy: true),
    };
    var sb = new StringBuilder($"""
<section class="qs-head">
  <h1>{H(q.S("title"))}</h1>
  <p class="lead">{H(q.S("lead"))}</p>
  <p class="cta"><a class="btn primary" href="{Download}">{H(t.S("download"))}</a></p>
  <p class="note">{H(t.S("downloadNote"))}</p>
</section>
<section>
<ol class="qs">

""");
    foreach (var s in q.GetProperty("steps").EnumerateArray())
        sb.Append($"<li><div class=\"qs-text\"><h2>{H(s.S("title"))}</h2><p>{s.S("text")}</p></div><div class=\"qs-media\">{Media(s)}</div></li>\n");
    sb.Append($"</ol>\n</section>\n<section id=\"tasks\">\n<h2>{H(q.S("tasksTitle"))}</h2>\n<p>{H(q.S("tasksText"))}</p>\n<div class=\"tasks\">\n");
    foreach (var k in q.GetProperty("tasks").EnumerateArray())
        sb.Append($"<article><h3>{H(k.S("title"))}</h3><p>{k.S("text")}</p><a href=\"guide.html{k.S("link")}\" aria-label=\"{H(q.S("more"))}: {H(k.S("title"))}\">{H(q.S("more"))} →</a></article>\n");
    sb.Append($"</div>\n</section>\n<section id=\"help\">\n<h2>{H(q.S("helpTitle"))}</h2>\n<dl class=\"help\">\n");
    foreach (var h in q.GetProperty("help").EnumerateArray())
        sb.Append($"<div><dt>{H(h.S("q"))}</dt><dd>{h.S("a")}</dd></div>\n");
    sb.Append($"</dl>\n<p><a class=\"btn\" href=\"guide.html{q.S("helpLink")}\">{H(q.S("helpMore"))}</a></p>\n</section>\n");
    return sb.ToString();
}

/// <summary>A screenshot in the visitor's light or dark version (docs/media has both).</summary>
string Picture(string basePath, string alt, string cls, bool lazy = false)
{
    return $"<picture class=\"{cls}\"><source srcset=\"../{basePath}-dark.png\" media=\"(prefers-color-scheme: dark)\">" +
           $"<img src=\"../{basePath}-light.png\" alt=\"{H(alt)}\"{Size(basePath + "-light.png")}{(lazy ? " loading=\"lazy\"" : "")}></picture>";
}

/// <summary>Width and height from the PNG header: the browser keeps the space while it loads, so jumps to a section land right.</summary>
string Size(string path)
{
    var file = Path.Combine(output, path.Replace('/', Path.DirectorySeparatorChar));
    if (!File.Exists(file)) return "";
    var head = new byte[24];
    using (var f = File.OpenRead(file)) f.ReadExactly(head);
    int w = (head[16] << 24) | (head[17] << 16) | (head[18] << 8) | head[19], h = (head[20] << 24) | (head[21] << 16) | (head[22] << 8) | head[23];
    return $" width=\"{w}\" height=\"{h}\"";
}

string RootPage()
{
    var links = string.Concat(languages.Select(l => $"<li><a href=\"{l.Code}/\">{H(texts[l.Code].S("langName"))}</a></li>"));
    var codes = string.Join(",", languages.Select(l => $"\"{l.Code}\""));
    return $$"""
<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Lamek EQ</title>
<meta name="description" content="{{H(texts["en"].S("description"))}}">
<link rel="icon" href="assets/glyph.svg" type="image/svg+xml">
<link rel="stylesheet" href="assets/style.css">
<script>
(function () {
  var have = [{{codes}}], base = location.pathname.replace(/[^/]*$/, "");
  var want = (navigator.languages || [navigator.language || "en"]).map(function (l) { return l.slice(0, 2).toLowerCase(); });
  for (var i = 0; i < want.length; i++) if (have.indexOf(want[i]) >= 0) { location.replace(base + want[i] + "/"); return; }
  location.replace(base + "en/");
})();
</script>
</head>
<body class="chooser">
<main><div class="mark">{{glyph}}</div><h1>Lamek <b>EQ</b></h1><ul class="langs">{{links}}</ul></main>
</body>
</html>
""";
}

string Sitemap()
{
    var sb = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\" xmlns:xhtml=\"http://www.w3.org/1999/xhtml\">\n");
    foreach (var file in new[] { "", "quickstart.html", "guide.html", "technical.html" })
        foreach (var (code, _, _) in languages)
        {
            sb.Append($"<url><loc>{SiteUrl}{code}/{file}</loc>");
            foreach (var (other, _, _) in languages) sb.Append($"<xhtml:link rel=\"alternate\" hreflang=\"{other}\" href=\"{SiteUrl}{other}/{file}\"/>");
            sb.Append("</url>\n");
        }
    return sb.Append("</urlset>\n").ToString();
}

// ───────────── Helpers ─────────────

/// <summary>Where a link written in a guide goes on the site.</summary>
static string GuideUrl(string url)
{
    if (url.StartsWith("http") || url.StartsWith('#') || url.StartsWith("mailto:")) return url;
    string[] guides = ["guia.md", "guide.md", "guide.fr.md", "guide.de.md", "guide.it.md", "guide.pt.md"];
    string[] codes = ["es", "en", "fr", "de", "it", "pt"];
    var (path, anchor) = url.IndexOf('#') is var i and >= 0 ? (url[..i], url[i..]) : (url, "");
    int g = Array.IndexOf(guides, path);
    if (g >= 0) return $"../{codes[g]}/guide.html{anchor}";
    string[] technical = ["tecnico.md", "technical.md", "technical.fr.md", "technical.de.md", "technical.it.md", "technical.pt.md"];
    int k = Array.IndexOf(technical, path);
    if (k >= 0) return $"../{codes[k]}/technical.html{anchor}";
    if (path is "../README.md" or "../README.en.md") return "./" + anchor;
    if (path.StartsWith("media/")) return "../" + path;
    return $"https://github.com/{Repo}/blob/main/{Path.GetFullPath(Path.Combine("/r/docs", path)).Replace('\\', '/').Split("/r/")[^1]}{anchor}";
}

static string H(string s) => WebUtility.HtmlEncode(s).Replace("&#39;", "'");

static void CopyDirectory(string from, string to)
{
    foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
    {
        var target = Path.Combine(to, Path.GetRelativePath(from, file));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(file, target, overwrite: true);
    }
}

static class JsonText
{
    /// <summary>A string by dotted path ("install.title").</summary>
    public static string S(this JsonElement e, string path)
    {
        foreach (var part in path.Split('.')) e = e.GetProperty(part);
        return e.GetString() ?? "";
    }
}
