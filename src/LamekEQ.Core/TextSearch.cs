using System.Globalization;
using System.Text;

namespace LamekEQ.Core;

/// <summary>Accent-, case- and spacing-insensitive word matching shared by the headphone searches.</summary>
public static class TextSearch
{
    /// <summary>Lower-case, accents removed, punctuation turned into single spaces.</summary>
    public static string Normalize(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var c in s.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ');
        }
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    public static string[] Words(string query) => Normalize(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>
    /// Every word must appear in <paramref name="normalizedKey"/>, either as typed or with the key's spaces removed
    /// ("hd600" finds "HD 600", "wh1000xm4" finds "WH-1000XM4").
    /// </summary>
    public static bool Matches(string normalizedKey, IReadOnlyList<string> words)
    {
        string? compact = null;
        foreach (var w in words)
        {
            if (normalizedKey.Contains(w, StringComparison.Ordinal)) continue;
            compact ??= normalizedKey.Replace(" ", "");
            if (!compact.Contains(w, StringComparison.Ordinal)) return false;
        }
        return true;
    }
}
