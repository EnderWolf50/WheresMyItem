using System;
using System.Collections.Generic;
using System.Linq;

namespace WheresMyItem.Core;

/// <summary>Finds items by the name a window shows, for windows that do not say which item a row is.</summary>
public sealed class ItemNames(IEnumerable<ItemEntry> items)
{
    private static readonly string[] Ellipses = ["…", "..."];

    private readonly Dictionary<string, uint[]> byName =
        items.GroupBy(item => item.Name.Trim()).ToDictionary(named => named.Key, named => named.Select(item => item.Id).ToArray());

    private readonly Dictionary<string, uint[]> cutOff = [];

    /// <summary>
    /// Every item the text can stand for: several when items share a name or the window cut it off, none when it is not a name.
    /// </summary>
    public IReadOnlyList<uint> Find(string text)
    {
        var name = Clean(text);
        if (byName.TryGetValue(name, out var ids)) return ids;

        var ellipsis = Ellipses.FirstOrDefault(name.EndsWith);
        var start = ellipsis is null ? string.Empty : name[..^ellipsis.Length].TrimEnd();
        if (start.Length == 0) return [];

        if (!cutOff.TryGetValue(start, out ids))
            cutOff[start] = ids = [.. byName.Where(item => item.Key.StartsWith(start, StringComparison.Ordinal)).SelectMany(item => item.Value)];
        return ids;
    }

    /// <summary>The items a row stands for: those of its first text that is a name.</summary>
    public IReadOnlyList<uint> FindIn(IEnumerable<string> texts) =>
        texts.Select(Find).FirstOrDefault(ids => ids.Count > 0) ?? [];

    /// <summary>Drops the client's own symbols, such as the high quality mark, and line breaks.</summary>
    private static string Clean(string text) =>
        string.Concat(text.Where(letter => !char.IsControl(letter) && letter is < '\uE000' or > '\uF8FF')).Trim();
}
