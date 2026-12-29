using System;
using System.Collections.Generic;

namespace WheresMyItem.Core;

public enum TermKind
{
    Name,
    Type,
    Job,
    Level,
    Description,
}

/// <summary>
/// One of the space-separated parts of a search. The tags are InventorySearchBar's defaults and the $ is VanillaPlus',
/// each also in the full-width form a Chinese input method types.
/// </summary>
public readonly record struct SearchTerm(TermKind Kind, string Value)
{
    /// <summary>The terms that say something. A tag still without its value is left out, so typing one hides nothing.</summary>
    public static IEnumerable<SearchTerm> Parse(string text)
    {
        foreach (var part in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var term = ParseOne(part);
            if (term.Value.Length > 0) yield return term;
        }
    }

    private static SearchTerm ParseOne(string part)
    {
        if (part[0] is '$' or '＄') return new(TermKind.Description, part[1..]);

        // Many item names hold a colon themselves, so only a known tag before it counts.
        var colon = part.IndexOfAny([':', '：']);
        if (colon < 0 || KindOf(part[..colon]) is not { } kind) return new(TermKind.Name, part);

        var value = part[(colon + 1)..];
        return new(kind, kind == TermKind.Level && LevelRange.IsOnlyOperator(value) ? string.Empty : value);
    }

    private static TermKind? KindOf(string tag) => tag.ToLowerInvariant() switch
    {
        "name" or "n" => TermKind.Name,
        "type" or "t" => TermKind.Type,
        "job" or "j" => TermKind.Job,
        "level" or "l" => TermKind.Level,
        _ => null,
    };
}
