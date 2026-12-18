using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace LamekEQ.SiteBuilder;

/// <summary>
/// Markdown to HTML for the subset the guides use: headings (with GitHub-style ids, so the guides' own contents links
/// keep working), paragraphs, nested bullet and numbered lists, pipe tables, rules, raw HTML blocks (the image tables),
/// and inline bold, italics, code and links. Not a general Markdown engine on purpose: no packages to depend on.
/// </summary>
public static partial class Markdown
{
    public sealed record Heading(int Level, string Text, string Id);

    public static string ToHtml(string markdown, Func<string, string> rewriteUrl, List<Heading>? headings = null)
    {
        var lines = markdown.Replace("\r\n", "\n").Split('\n');
        var html = new StringBuilder();
        int i = 0;
        while (i < lines.Length)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line)) { i++; continue; }

            if (HeadingLine().Match(line) is { Success: true } h)
            {
                int level = h.Groups[1].Length;
                var text = h.Groups[2].Value.Trim();
                var id = Slug(text);
                headings?.Add(new Heading(level, StripInline(text), id));
                html.Append($"<h{level} id=\"{id}\">{Inline(text, rewriteUrl)}</h{level}>\n");
                i++;
                continue;
            }
            if (line.Trim() is "---" or "***") { html.Append("<hr>\n"); i++; continue; }

            if (line.TrimStart().StartsWith("```"))
            {
                // Fenced code block (the technical reference quotes config files): verbatim, escaped, up to the closing fence.
                var code = new StringBuilder();
                i++;
                while (i < lines.Length && !lines[i].TrimStart().StartsWith("```")) code.Append(lines[i++]).Append('\n');
                i++;
                html.Append($"<pre><code>{System.Net.WebUtility.HtmlEncode(code.ToString().TrimEnd('\n'))}</code></pre>\n");
                continue;
            }

            if (line.TrimStart().StartsWith('<'))
            {
                // Raw HTML block: up to the next blank line. Only its URLs are rewritten.
                var block = new StringBuilder();
                while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i])) block.Append(lines[i++]).Append('\n');
                html.Append(HtmlUrl().Replace(block.ToString(), m => $"{m.Groups[1].Value}=\"{rewriteUrl(m.Groups[2].Value)}\""));
                continue;
            }

            if (line.TrimStart().StartsWith('|'))
            {
                var rows = new List<string>();
                while (i < lines.Length && lines[i].TrimStart().StartsWith('|')) rows.Add(lines[i++].Trim());
                html.Append(Table(rows, rewriteUrl));
                continue;
            }

            if (ListItem().IsMatch(line))
            {
                var block = new List<string>();
                while (i < lines.Length && (ListItem().IsMatch(lines[i]) || (lines[i].StartsWith("  ") && !string.IsNullOrWhiteSpace(lines[i]))
                       || (string.IsNullOrWhiteSpace(lines[i]) && i + 1 < lines.Length && (lines[i + 1].StartsWith("  ") || ListItem().IsMatch(lines[i + 1])))))
                    block.Add(lines[i++]);
                html.Append(List(block, rewriteUrl));
                continue;
            }

            var para = new List<string>();
            while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]) && !HeadingLine().IsMatch(lines[i])
                   && !ListItem().IsMatch(lines[i]) && !lines[i].TrimStart().StartsWith('|') && !lines[i].TrimStart().StartsWith('<'))
                para.Add(lines[i++].Trim());
            html.Append($"<p>{Inline(string.Join(' ', para), rewriteUrl)}</p>\n");
        }
        return html.ToString();
    }

    /// <summary>A list and everything nested in it: items at the block's own indent, deeper lines belong to the item.</summary>
    private static string List(List<string> block, Func<string, string> rewriteUrl)
    {
        int indent = block[0].Length - block[0].TrimStart().Length;
        bool ordered = char.IsDigit(block[0].TrimStart()[0]);
        var sb = new StringBuilder(ordered ? "<ol>\n" : "<ul>\n");
        int start = 0;
        for (int k = 1; k <= block.Count; k++)
        {
            bool newItem = k == block.Count || (ListItem().IsMatch(block[k]) && block[k].Length - block[k].TrimStart().Length == indent);
            if (!newItem) continue;
            var item = block.GetRange(start, k - start);
            var first = ListItem().Match(item[0]).Groups[2].Value;
            // Continuation lines of the item's text, then any nested block (a deeper list or paragraphs).
            var text = new List<string> { first };
            int j = 1;
            while (j < item.Count && !string.IsNullOrWhiteSpace(item[j]) && !ListItem().IsMatch(item[j])) text.Add(item[j++].Trim());
            sb.Append("<li>").Append(Inline(string.Join(' ', text), rewriteUrl));
            var rest = item.Skip(j).ToList();
            if (rest.Any(l => !string.IsNullOrWhiteSpace(l)))
            {
                int cut = rest.Where(l => !string.IsNullOrWhiteSpace(l)).Min(l => l.Length - l.TrimStart().Length);
                var inner = string.Join('\n', rest.Select(l => l.Length >= cut ? l[cut..] : l.TrimStart()));
                sb.Append('\n').Append(ToHtml(inner, rewriteUrl));
            }
            sb.Append("</li>\n");
            start = k;
        }
        return sb.Append(ordered ? "</ol>\n" : "</ul>\n").ToString();
    }

    private static string Table(List<string> rows, Func<string, string> rewriteUrl)
    {
        static string[] Cells(string row) => row.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();
        var sb = new StringBuilder("<div class=\"table\"><table>\n<thead><tr>");
        foreach (var c in Cells(rows[0])) sb.Append($"<th>{Inline(c, rewriteUrl)}</th>");
        sb.Append("</tr></thead>\n<tbody>\n");
        foreach (var row in rows.Skip(2))
        {
            sb.Append("<tr>");
            foreach (var c in Cells(row)) sb.Append($"<td>{Inline(c, rewriteUrl)}</td>");
            sb.Append("</tr>\n");
        }
        return sb.Append("</tbody></table></div>\n").ToString();
    }

    /// <summary>Inline markup: code first (its content stays literal), then links, bold and italics.</summary>
    public static string Inline(string text, Func<string, string> rewriteUrl)
    {
        var codes = new List<string>();
        text = CodeSpan().Replace(text, m => { codes.Add(WebUtility.HtmlEncode(m.Groups[1].Value)); return $"\u0001{codes.Count - 1}\u0002"; });
        text = Escape(text);
        text = Link().Replace(text, m => $"<a href=\"{rewriteUrl(WebUtility.HtmlDecode(m.Groups[2].Value))}\">{m.Groups[1].Value}</a>");
        text = Bold().Replace(text, "<strong>$1</strong>");
        text = Italic().Replace(text, "<em>$1</em>");
        return Placeholder().Replace(text, m => $"<code>{codes[int.Parse(m.Groups[1].Value)]}</code>");
    }

    /// <summary>HTML-escapes text but keeps the few inline tags the guides write by hand.</summary>
    private static string Escape(string text) =>
        AllowedTag().Replace(WebUtility.HtmlEncode(text).Replace("&#39;", "'").Replace("&quot;", "\""), m => WebUtility.HtmlDecode(m.Value));

    private static string StripInline(string text) => WebUtility.HtmlDecode(Regex.Replace(Inline(text, u => u), "<[^>]+>", ""));

    /// <summary>GitHub's heading ids: lower case, punctuation dropped (letters of any script kept), spaces to hyphens.</summary>
    public static string Slug(string heading)
    {
        var plain = StripInline(heading).ToLowerInvariant();
        var sb = new StringBuilder();
        foreach (var ch in plain)
        {
            if (char.IsLetterOrDigit(ch) || ch is '-' or '_') sb.Append(ch);
            else if (ch == ' ') sb.Append('-');
        }
        return sb.ToString();
    }

    [GeneratedRegex(@"^(#{1,4})\s+(.*)$")] private static partial Regex HeadingLine();
    [GeneratedRegex(@"^\s*(-|\*|\d+\.)\s+(.*)$")] private static partial Regex ListItem();
    [GeneratedRegex(@"`([^`]+)`")] private static partial Regex CodeSpan();
    [GeneratedRegex(@"\[([^\]]+)\]\(([^)\s]+)\)")] private static partial Regex Link();
    [GeneratedRegex(@"\*\*(.+?)\*\*")] private static partial Regex Bold();
    [GeneratedRegex(@"(?<![\w*])\*(?!\s)(.+?)(?<!\s)\*(?![\w*])")] private static partial Regex Italic();
    [GeneratedRegex("\u0001(\\d+)\u0002")] private static partial Regex Placeholder();
    [GeneratedRegex(@"(src|href|srcset)=""([^""]+)""")] private static partial Regex HtmlUrl();
    [GeneratedRegex(@"&lt;/?(?:br|sub|sup|kbd|b|i)\s*/?&gt;")] private static partial Regex AllowedTag();
}
