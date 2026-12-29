using System;
using System.Collections.Generic;
using System.Linq;

namespace WheresMyItem.Core;

/// <param name="Level">The level needed to equip it.</param>
/// <param name="Jobs">The names and abbreviations of the jobs that can use it.</param>
public sealed record ItemEntry(uint Id, string Name, string Type = "", int Level = 0, IReadOnlyList<string>? Jobs = null);

/// <param name="describe">Reads an item's description. Called for every item by the first search that needs one.</param>
public sealed class ItemIndex(IEnumerable<ItemEntry> items, Func<uint, string>? describe = null)
{
    private readonly ItemEntry[] items = [.. items.Where(item => !string.IsNullOrWhiteSpace(item.Name))];

    /// <summary>The same items by the name a window shows.</summary>
    public ItemNames Names => names ??= new(items);

    private ItemNames? names;
    private HashSet<string>? jobs;
    private Dictionary<uint, string>? descriptions;

    /// <summary>The items every term fits, or null when no term says anything yet and nothing is being searched.</summary>
    public ItemMatches? Find(string text)
    {
        SearchTerm[] terms = [.. SearchTerm.Parse(text)];
        if (terms.Length == 0) return null;

        Func<ItemEntry, bool>[] tests = [.. terms.Select(TestFor)];
        return new ItemMatches(
            string.Join(' ', terms.Where(term => term.Kind == TermKind.Name).Select(term => term.Value)),
            items.Where(item => tests.All(test => test(item))).ToDictionary(item => item.Id, item => item.Name));
    }

    private Func<ItemEntry, bool> TestFor(SearchTerm term) => term.Kind switch
    {
        TermKind.Type => item => Has(item.Type, term.Value),
        TermKind.Job => JobTest(term.Value),
        TermKind.Level => LevelRange.Parse(term.Value) is { } range ? item => range.Contains(item.Level) : _ => false,
        TermKind.Description => item => Has(item.Name, term.Value) || Has(DescriptionOf(item.Id), term.Value),
        _ => item => Has(item.Name, term.Value),
    };

    /// <summary>A job's full name or abbreviation means that job alone: 騎士 is also part of 龍騎士 and 暗黑騎士.</summary>
    private Func<ItemEntry, bool> JobTest(string value)
    {
        jobs ??= items.SelectMany(item => item.Jobs ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> wanted = jobs.Contains(value)
            ? new([value], StringComparer.OrdinalIgnoreCase)
            : [.. jobs.Where(job => Has(job, value))];
        return item => item.Jobs?.Any(wanted.Contains) == true;
    }

    private string DescriptionOf(uint itemId)
    {
        descriptions ??= items.ToDictionary(item => item.Id, item => describe?.Invoke(item.Id) ?? string.Empty);
        return descriptions[itemId];
    }

    private static bool Has(string text, string part) => text.Contains(part, StringComparison.OrdinalIgnoreCase);
}

/// <param name="text">The part of the search that names the item, empty when only tags were given.</param>
public sealed class ItemMatches(string text, IReadOnlyDictionary<uint, string> names)
{
    public string Text => text;

    public bool Contains(uint itemId) => names.ContainsKey(itemId);

    public string NameOf(uint itemId) => names[itemId];

    /// <summary>The same search narrowed to one of its items.</summary>
    public ItemMatches Only(uint itemId) => new(text, new Dictionary<uint, string> { [itemId] = names[itemId] });
}
