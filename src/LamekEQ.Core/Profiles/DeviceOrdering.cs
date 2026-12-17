namespace LamekEQ.Core.Profiles;

/// <summary>The user's order of the outputs (endpoint GUIDs), kept across outputs that come and go or are hidden.</summary>
public static class DeviceOrdering
{
    /// <summary>
    /// The saved order after the user rearranged the outputs on screen. Outputs not on screen (unplugged, or hidden
    /// outside sort mode) keep their place; the ones on screen fill the remaining places in their new order. Outputs
    /// never placed before go after the saved ones.
    /// </summary>
    public static List<string> Merge(IReadOnlyList<string> saved, IReadOnlyList<string> shown)
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        var onScreen = new HashSet<string>(shown, comparer);
        var full = saved.Concat(shown).Distinct(comparer).ToList();
        var next = new Queue<string>(shown.Distinct(comparer));
        return full.Select(g => onScreen.Contains(g) ? next.Dequeue() : g).ToList();
    }
}
