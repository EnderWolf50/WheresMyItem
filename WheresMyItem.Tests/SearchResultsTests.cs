using System.Collections.Generic;
using System.Linq;
using WheresMyItem.Core;
using Xunit;

namespace WheresMyItem.Tests;

public class SearchResultsTests
{
    private const ulong RetainerA = 100, RetainerB = 200;

    private static readonly ItemIndex Index = new(
    [
        new(5187, "紅寶石"),
        new(5146, "紅寶石原石"),
        new(8298, "紅寶石戒指"),
        new(100, "大紅寶石"),
        new(7, "火之碎晶"),
    ]);

    private static IReadOnlyList<ItemHit> Search(string text, params StoredItem[] items) =>
        SearchResults.Build(Index.Find(text)!, new(items, SnapshotOrigin.AllaganTools));

    [Fact]
    public void ListsOnlyOwnedItemsThatMatch()
    {
        var hits = Search("紅寶石", new StoredItem(5187, 1, new(StorageKind.Bag, 1)), new StoredItem(7, 1, new(StorageKind.Crystals)));

        Assert.Equal([5187u], hits.Select(hit => hit.ItemId));
        Assert.Equal("紅寶石", hits[0].Name);
    }

    [Fact]
    public void SumsTheStacksOfOneLocationIntoOneLine()
    {
        var hit = Assert.Single(Search("紅寶石",
            new StoredItem(5187, 99, new(StorageKind.Bag, 1)),
            new StoredItem(5187, 20, new(StorageKind.Bag, 2)),
            new StoredItem(5187, 3, new(StorageKind.Bag, 1))));

        Assert.Equal(122UL, hit.Total);
        Assert.Equal([new(new(StorageKind.Bag, 1), 102), new(new(StorageKind.Bag, 2), 20)], hit.Locations);
    }

    [Fact]
    public void TotalsPastAnUnsignedIntDoNotWrap() =>
        Assert.Equal(8_589_934_590UL, Assert.Single(Search("紅寶石",
            new StoredItem(5187, uint.MaxValue, new(StorageKind.Bag, 1)),
            new StoredItem(5187, uint.MaxValue, new(StorageKind.Bag, 1)))).Total);

    [Fact]
    public void OrdersLocationsByStorageThenPageAndKeepsRetainersApart()
    {
        StorageLocation[] expected =
        [
            new(StorageKind.Bag, 1),
            new(StorageKind.Bag, 4),
            new(StorageKind.ArmouryRings),
            new(StorageKind.Saddlebag, 2),
            new(StorageKind.RetainerBag, null, RetainerA),
            new(StorageKind.RetainerBag, null, RetainerB),
            new(StorageKind.RetainerMarket, null, RetainerA),
            new(StorageKind.CompanyChest, 3),
        ];

        var hit = Assert.Single(Search("紅寶石", [.. expected.Reverse().Select(location => new StoredItem(5187, 1, location))]));

        Assert.Equal(expected, hit.Locations.Select(line => line.Location));
    }

    [Fact]
    public void PutsNamesThatStartWithTheTextFirstThenShorterThenLowerId()
    {
        var hits = Search("紅寶石", [.. new uint[] { 100, 8298, 5146, 5187 }.Select(id => new StoredItem(id, 1, new(StorageKind.Bag, 1)))]);

        Assert.Equal([5187u, 5146u, 8298u, 100u], hits.Select(hit => hit.ItemId));
    }
}
