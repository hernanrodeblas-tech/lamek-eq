using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace LamekEQ.App.Services;

/// <summary>One section of the user guide ("## 7. Bass"), with its own sub-headings ("### Vibration").</summary>
public sealed record HelpTopic(int Number, string Title, IReadOnlyList<string> Lines)
{
    public string Display => Number > 0 ? $"{Number}. {Title}" : Title;
    public string PlainText { get; } = string.Join('\n', Lines);
}

/// <summary>
/// The in-app help: the user guide (docs/guia.md in Spanish, docs/guide.md in English, embedded in the program) split
/// into topics and shown as formatted text. One source for the website and the app, so they never disagree. The
/// guide's Markdown is simple and rendered by a small converter: headings, paragraphs, nested bullet and numbered
/// lists, tables, quotes, code, **bold**, *italic*, `code` and links. HTML (pictures, image tables) is left out.
/// </summary>
public static partial class HelpContent
{
    /// <summary>Card → guide section, and optionally a sub-heading to scroll to (its position among the "###").</summary>
    private static readonly Dictionary<string, (int Section, int SubHeading)> ForCard = new()
    {
        ["Mode"] = (5, -1), ["EqGraph"] = (4, -1), ["Measurement"] = (4, -1), ["Headphones"] = (3, -1),
        ["Bass"] = (7, -1), ["Exciter"] = (7, -1), ["Haptic"] = (7, 1),
        ["ParametricEq"] = (6, -1), ["Surround"] = (8, -1), ["Loudness"] = (9, -1), ["Level"] = (9, -1),
        ["Balance"] = (10, -1), ["Dialogue"] = (11, -1), ["Microphone"] = (11, -1),
        ["Analyzer"] = (12, -1), ["Hearing"] = (12, -1), ["AutoSwitch"] = (13, -1), ["Hotkeys"] = (13, -1),
        ["Mixer"] = (13, -1), ["Lab"] = (3, 0),
    };

    /// <summary>The guide in the interface language (English where it has not been translated yet).</summary>
    public static (IReadOnlyList<HelpTopic> Topics, bool IsFallback) Load(string language)
    {
        // One embedded guide per language (LamekEQ.Help.<code>.md); English when there is none for it.
        var assembly = Assembly.GetExecutingAssembly();
        var stream = assembly.GetManifestResourceStream($"LamekEQ.Help.{language}.md");
        bool fallback = stream is null;
        stream ??= assembly.GetManifestResourceStream("LamekEQ.Help.en.md");
        if (stream is null) return ([], false);
        using (stream)
        using (var reader = new StreamReader(stream, Encoding.UTF8))
            return (Split(reader.ReadToEnd()), fallback);
    }

    public static (int Section, int SubHeading) TopicFor(string? cardId) =>
        cardId is not null && ForCard.TryGetValue(cardId, out var t) ? t : (0, -1);

    /// <summary>"## N. Title" starts a topic; the text before the first one becomes topic 0 (its "# " title).</summary>
    public static List<HelpTopic> Split(string markdown)
    {
        var topics = new List<HelpTopic>();
        var lines = new List<string>();
        int number = 0;
        string title = "";
        foreach (var raw in markdown.Replace("\r\n", "\n").Split('\n'))
        {
            if (raw.StartsWith("## "))
            {
                if (lines.Any(l => l.Trim().Length > 0)) topics.Add(new HelpTopic(number, title, lines));
                var m = SectionTitle().Match(raw);
                number = m.Success ? int.Parse(m.Groups[1].Value) : topics.Count + 1;
                title = m.Success ? m.Groups[2].Value.Trim() : raw[3..].Trim();
                lines = [];
            }
            else if (raw.StartsWith("# ") && topics.Count == 0 && number == 0) title = raw[2..].Trim();
            else lines.Add(raw);
        }
        if (lines.Any(l => l.Trim().Length > 0)) topics.Add(new HelpTopic(number, title, lines));
        return topics;
    }

    [GeneratedRegex(@"^##\s+(\d+)\.\s*(.*)$")] private static partial Regex SectionTitle();
    [GeneratedRegex(@"^(\s*)([-*]|\d+\.)\s+(.*)$")] private static partial Regex ListItem();
    [GeneratedRegex(@"\*\*(.+?)\*\*|`([^`]+)`|\[([^\]]+)\]\(([^)]+)\)|(?<![\w*])\*([^*\s][^*]*?)\*(?![\w*])|!\[[^\]]*\]\([^)]*\)")] private static partial Regex Inline();

    /// <summary>A topic as a FlowDocument; <paramref name="anchors"/> gets its sub-headings, in order, to scroll to.</summary>
    public static FlowDocument Render(HelpTopic topic, Palette p, List<Paragraph> anchors)
    {
        var text = new SolidColorBrush(p.Text);
        var sub = new SolidColorBrush(p.SubText);
        var accent = new SolidColorBrush(p.Accent);
        var doc = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"), FontSize = 13.5, Foreground = text, PagePadding = new Thickness(0),
            ColumnWidth = 10000, LineHeight = 20, TextAlignment = TextAlignment.Left,
        };
        doc.Blocks.Add(new Paragraph(new Run(topic.Display)) { FontSize = 22, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10) });

        var paragraph = new StringBuilder();
        var lists = new Stack<(int Indent, List List)>();
        Paragraph? lastItem = null;
        List<string[]>? table = null;
        bool inHtml = false, inCode = false;
        var code = new StringBuilder();

        void FlushParagraph()
        {
            if (paragraph.Length == 0) return;
            var para = new Paragraph { Margin = new Thickness(0, 0, 0, 10) };
            AddInline(para.Inlines, paragraph.ToString().Trim(), accent);
            doc.Blocks.Add(para);
            paragraph.Clear();
        }
        void FlushLists()
        {
            while (lists.Count > 1) lists.Pop();
            if (lists.Count == 1) doc.Blocks.Add(lists.Pop().List);
            lastItem = null;
        }
        void FlushTable()
        {
            if (table is null) return;
            doc.Blocks.Add(RenderTable(table, p, accent));
            table = null;
        }
        void FlushAll() { FlushParagraph(); FlushLists(); FlushTable(); }

        foreach (var raw in WithoutWebNavigation(topic.Lines))
        {
            var line = raw.TrimEnd();
            var trimmed = line.TrimStart();
            if (inCode)
            {
                if (trimmed.StartsWith("```"))
                {
                    doc.Blocks.Add(new Paragraph(new Run(code.ToString().TrimEnd('\n')))
                    {
                        FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 12.5,
                        Background = new SolidColorBrush(p.Inset), Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 0, 0, 10),
                    });
                    code.Clear();
                    inCode = false;
                }
                else code.Append(line).Append('\n');
                continue;
            }
            // HTML blocks (pictures, image tables) are for the website only.
            if (inHtml) { if (Regex.IsMatch(trimmed, "</(table|picture|p|div)>")) inHtml = false; continue; }
            if (trimmed.StartsWith('<'))
            {
                if (Regex.IsMatch(trimmed, "^<(table|picture|p|div)\\b") && !Regex.IsMatch(trimmed, "</(table|picture|p|div)>")) inHtml = true;
                continue;
            }
            if (trimmed.StartsWith("```")) { FlushAll(); inCode = true; continue; }
            if (trimmed is "---") { FlushAll(); continue; }  // a rule between sections of the web page
            if (trimmed.Length == 0) { FlushParagraph(); FlushTable(); continue; }
            if (trimmed.StartsWith("### "))
            {
                FlushAll();
                var h = new Paragraph(new Run(trimmed[4..])) { FontSize = 16.5, FontWeight = FontWeights.SemiBold, Foreground = accent, Margin = new Thickness(0, 12, 0, 6) };
                doc.Blocks.Add(h);
                anchors.Add(h);
                continue;
            }
            if (trimmed.StartsWith('|'))
            {
                FlushParagraph(); FlushLists();
                var cells = trimmed.Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                if (cells.All(c => Regex.IsMatch(c, "^:?-{2,}:?$"))) continue; // header separator
                (table ??= []).Add(cells);
                continue;
            }
            if (trimmed.StartsWith("> "))
            {
                FlushAll();
                var q = new Paragraph { FontStyle = FontStyles.Italic, Foreground = sub, Margin = new Thickness(12, 0, 0, 10) };
                AddInline(q.Inlines, trimmed[2..], accent);
                doc.Blocks.Add(q);
                continue;
            }
            var item = ListItem().Match(line);
            if (item.Success)
            {
                FlushParagraph(); FlushTable();
                int indent = item.Groups[1].Value.Length;
                bool numbered = char.IsDigit(item.Groups[2].Value[0]);
                while (lists.Count > 0 && lists.Peek().Indent > indent) lists.Pop();
                if (lists.Count > 0 && lists.Peek().Indent < indent && lists.Peek().List.ListItems.LastListItem is null)
                    indent = lists.Peek().Indent; // indented item with no parent item: same level
                if (lists.Count == 0 || lists.Peek().Indent < indent)
                {
                    var list = new List
                    {
                        MarkerStyle = numbered ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc,
                        Margin = new Thickness(0, 0, 0, lists.Count == 0 ? 10 : 2), Padding = new Thickness(22, 0, 0, 0),
                    };
                    if (lists.Count > 0) lists.Peek().List.ListItems.LastListItem.Blocks.Add(list);
                    lists.Push((indent, list));
                }
                lastItem = new Paragraph { Margin = new Thickness(0, 0, 0, 3) };
                AddInline(lastItem.Inlines, item.Groups[3].Value, accent);
                lists.Peek().List.ListItems.Add(new ListItem(lastItem));
                continue;
            }
            if (lastItem is not null && line.StartsWith(' '))
            {
                // Continuation of a list item's text (wrapped line).
                lastItem.Inlines.Add(new Run(" "));
                AddInline(lastItem.Inlines, trimmed, accent);
                continue;
            }
            FlushLists(); FlushTable();
            paragraph.Append(trimmed).Append(' ');
        }
        FlushAll();
        return doc;
    }

    /// <summary>
    /// Drops what only makes sense on the website: the "← Back to the README · other languages" line and the table of
    /// contents (items that are just a link to a #heading, and the bold "Contents" line above them). The help window
    /// has its own topic list.
    /// </summary>
    private static IEnumerable<string> WithoutWebNavigation(IReadOnlyList<string> lines)
    {
        static bool IsTocItem(string l) => Regex.IsMatch(l.Trim(), @"^(\d+\.|[-*])\s+\[[^\]]+\]\(#[^)]*\)\s*$");
        for (int i = 0; i < lines.Count; i++)
        {
            var t = lines[i].Trim();
            if (t.StartsWith("[←")) continue;
            if (IsTocItem(lines[i])) continue;
            if (Regex.IsMatch(t, @"^\*\*[^*]+\*\*$"))
            {
                int next = i + 1;
                while (next < lines.Count && lines[next].Trim().Length == 0) next++;
                if (next < lines.Count && IsTocItem(lines[next])) continue;
            }
            yield return lines[i];
        }
    }

    private static Table RenderTable(List<string[]> rows, Palette p, Brush accent)
    {
        int columns = rows.Max(r => r.Length);
        var t = new Table { CellSpacing = 0, Margin = new Thickness(0, 0, 0, 12), BorderBrush = new SolidColorBrush(p.Stroke), BorderThickness = new Thickness(1) };
        for (int c = 0; c < columns; c++) t.Columns.Add(new TableColumn());
        var group = new TableRowGroup();
        for (int r = 0; r < rows.Count; r++)
        {
            var row = new TableRow { Background = r == 0 ? new SolidColorBrush(p.Inset) : null };
            for (int c = 0; c < columns; c++)
            {
                var para = new Paragraph { Margin = new Thickness(0), FontWeight = r == 0 ? FontWeights.SemiBold : FontWeights.Normal };
                AddInline(para.Inlines, c < rows[r].Length ? rows[r][c] : "", accent);
                row.Cells.Add(new TableCell(para) { Padding = new Thickness(8, 4, 8, 4), BorderBrush = new SolidColorBrush(p.Stroke), BorderThickness = new Thickness(0, 0, 0, 1) });
            }
            group.Rows.Add(row);
        }
        t.RowGroups.Add(group);
        return t;
    }

    /// <summary>
    /// The technical reference is not embedded (it is long and technical): a guide's link to it ("tecnico.md",
    /// "technical.fr.md#…") opens its page on the website instead. Null for any other link.
    /// </summary>
    private static string? TechnicalReferenceUrl(string url)
    {
        var (path, anchor) = url.IndexOf('#') is var i and >= 0 ? (url[..i], url[i..]) : (url, "");
        var code = path switch
        {
            "tecnico.md" => "es",
            "technical.md" => "en",
            _ when path.StartsWith("technical.", StringComparison.Ordinal) && path.EndsWith(".md", StringComparison.Ordinal) && path.Length == "technical.xx.md".Length => path[10..12],
            _ => null,
        };
        return code is null ? null : $"{ViewModels.MainViewModel.WebsiteUrl}{code}/technical.html{anchor}";
    }

    /// <summary>**bold**, *italic*, `code` and [links](https://…) inside a line; images are dropped.</summary>
    private static void AddInline(InlineCollection target, string s, Brush accent)
    {
        int at = 0;
        foreach (Match m in Inline().Matches(s))
        {
            if (m.Index > at) target.Add(new Run(s[at..m.Index]));
            if (m.Groups[1].Success)
            {
                var bold = new Bold();
                AddInline(bold.Inlines, m.Groups[1].Value, accent);
                target.Add(bold);
            }
            else if (m.Groups[2].Success) target.Add(new Run(m.Groups[2].Value) { FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 12.5 });
            else if (m.Groups[3].Success)
            {
                var url = TechnicalReferenceUrl(m.Groups[4].Value) ?? m.Groups[4].Value;
                if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    var link = new Hyperlink(new Run(m.Groups[3].Value)) { NavigateUri = new Uri(url), Foreground = accent };
                    link.RequestNavigate += (_, e) => Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
                    target.Add(link);
                }
                else target.Add(new Run(m.Groups[3].Value)); // links inside the docs folder: just the text
            }
            else if (m.Groups[5].Success) target.Add(new Italic(new Run(m.Groups[5].Value)));
            at = m.Index + m.Length;
        }
        if (at < s.Length) target.Add(new Run(s[at..]));
    }
}
