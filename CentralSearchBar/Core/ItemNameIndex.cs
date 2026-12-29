using System;
using System.Collections.Generic;
using System.Linq;

namespace CentralSearchBar.Core;

public sealed class ItemNameIndex(IEnumerable<(uint Id, string Name)> items)
{
    private readonly (uint Id, string Name)[] items = [.. items.Where(item => !string.IsNullOrWhiteSpace(item.Name))];

    /// <summary>The items whose name contains the text, or null when the text is blank and nothing is being searched.</summary>
    public ItemMatches? Find(string text)
    {
        var trimmed = text.Trim();
        if (trimmed.Length == 0) return null;

        return new ItemMatches(
            trimmed,
            items.Where(item => item.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase))
                 .ToDictionary(item => item.Id, item => item.Name));
    }
}

public sealed class ItemMatches(string text, IReadOnlyDictionary<uint, string> names)
{
    public string Text => text;

    public bool Contains(uint itemId) => names.ContainsKey(itemId);

    public string NameOf(uint itemId) => names[itemId];
}
