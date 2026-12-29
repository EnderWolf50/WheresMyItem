using System;
using System.Collections.Generic;
using System.Linq;

namespace WheresMyItem.Core;

public readonly record struct LocationAmount(StorageLocation Location, ulong Quantity);

public sealed record ItemHit(uint ItemId, string Name, ulong Total, IReadOnlyList<LocationAmount> Locations);

public static class SearchResults
{
    public static IReadOnlyList<ItemHit> Build(ItemMatches matches, StorageSnapshot snapshot) =>
    [
        .. snapshot.Items
                   .Where(item => matches.Contains(item.ItemId))
                   .GroupBy(item => item.ItemId)
                   .Select(stored => new ItemHit(stored.Key, matches.NameOf(stored.Key), Sum(stored), ByLocation(stored)))
                   .OrderByDescending(hit => hit.Name.StartsWith(matches.Text, StringComparison.OrdinalIgnoreCase))
                   .ThenBy(hit => hit.Name.Length)
                   .ThenBy(hit => hit.ItemId),
    ];

    /// <summary>
    /// The retainers whose record holds none of the items. One without a record is not among them, and without Allagan
    /// Tools none is, since only the open retainer is known then.
    /// </summary>
    public static IReadOnlySet<ulong> RetainersWithout(ItemMatches matches, StorageSnapshot snapshot)
    {
        if (snapshot.Origin != SnapshotOrigin.AllaganTools) return new HashSet<ulong>();

        var stored = snapshot.Items.Where(item => item.Location.IsRetainer).ToLookup(item => item.Location.OwnerId);
        return stored.Where(items => !items.Any(item => matches.Contains(item.ItemId))).Select(items => items.Key).ToHashSet();
    }

    private static IReadOnlyList<LocationAmount> ByLocation(IEnumerable<StoredItem> stored) =>
    [
        .. stored.GroupBy(item => item.Location)
                 .Select(items => new LocationAmount(items.Key, Sum(items)))
                 .OrderBy(line => line.Location.Kind)
                 .ThenBy(line => line.Location.Page)
                 .ThenBy(line => line.Location.OwnerId),
    ];

    private static ulong Sum(IEnumerable<StoredItem> items) =>
        items.Aggregate(0UL, (total, item) => total + item.Quantity);
}
