using System;
using System.Linq;
using WheresMyItem.Core;
using Xunit;

namespace WheresMyItem.Tests;

public class SearchSessionTests
{
    private readonly SearchSession session;
    private uint ownedRubies = 1;
    private int snapshots;
    private StorageSnapshot? snapshot;
    private string? conflict;

    public SearchSessionTests()
    {
        session = new(new([new(5187, "紅寶石"), new(7, "火之碎晶")]), TakeSnapshot, () => conflict);
    }

    private StorageSnapshot TakeSnapshot()
    {
        snapshots++;
        return snapshot ?? new([new(5187, ownedRubies, new(StorageKind.Bag, 1))], SnapshotOrigin.AllaganToolsNotLoaded);
    }

    private void SearchAt(double seconds, string text)
    {
        session.Enter(text);
        session.Update(TimeSpan.FromSeconds(seconds));
    }

    [Fact]
    public void SearchingListsWhatTheSnapshotHolds()
    {
        session.Open();
        SearchAt(10, "寶");

        Assert.True(session.Matches!.Contains(5187));
        Assert.Equal(1UL, Assert.Single(session.Results).Total);
        Assert.Equal(SnapshotOrigin.AllaganToolsNotLoaded, session.Snapshot!.Origin);
    }

    [Fact]
    public void ABlankTextTakesNoSnapshotAndEndsTheSearch()
    {
        session.Open();
        SearchAt(10, " ");
        Assert.Equal(0, snapshots);

        SearchAt(11, "寶");
        SearchAt(12, "");

        Assert.True(session.IsOpen);
        Assert.Null(session.Matches);
        Assert.Null(session.Snapshot);
        Assert.Empty(session.Results);
    }

    [Fact]
    public void TheSnapshotIsRefreshedOnceASecond()
    {
        session.Open();
        SearchAt(10, "寶");
        ownedRubies = 5;

        SearchAt(10.9, "寶");
        Assert.Equal(1UL, Assert.Single(session.Results).Total);

        SearchAt(11, "寶");
        Assert.Equal(5UL, Assert.Single(session.Results).Total);
        Assert.Equal(2, snapshots);
    }

    [Fact]
    public void ChangingTheTextSearchesAtOnceInTheSameSnapshot()
    {
        session.Open();
        SearchAt(10, "寶");
        SearchAt(10.1, "碎");

        Assert.True(session.Matches!.Contains(7));
        Assert.Empty(session.Results);
        Assert.Equal(1, snapshots);
    }

    [Fact]
    public void ANewSearchTakesAFreshSnapshot()
    {
        session.Open();
        SearchAt(10, "寶");
        SearchAt(10.1, "");
        SearchAt(10.2, "寶");

        Assert.Equal(2, snapshots);
    }

    [Fact]
    public void ClosingEndsTheSearchButKeepsTheText()
    {
        session.Open();
        SearchAt(10, "寶");

        session.Close();
        session.Update(TimeSpan.FromSeconds(11));

        Assert.False(session.IsOpen);
        Assert.Equal("寶", session.Text);
        Assert.Null(session.Matches);
        Assert.Empty(session.Results);
        Assert.Equal(1, snapshots);
    }

    [Fact]
    public void OpeningSearchesTheKeptTextAgainInAFreshSnapshot()
    {
        session.Open();
        SearchAt(10, "寶");
        session.Close();
        ownedRubies = 5;

        session.Open();
        session.Update(TimeSpan.FromSeconds(10.1));

        Assert.Equal(5UL, Assert.Single(session.Results).Total);
    }

    [Fact]
    public void ATextThePlayerBlankedStaysBlank()
    {
        session.Open();
        SearchAt(10, "寶");
        SearchAt(11, "");
        session.Close();

        session.Open();
        session.Update(TimeSpan.FromSeconds(12));

        Assert.Equal("", session.Text);
        Assert.Null(session.Matches);
    }

    private static StorageSnapshot Retainers(SnapshotOrigin origin) => new(
        [
            new(5187, 1, new(StorageKind.RetainerBag, null, 1)), new(7, 1, new(StorageKind.RetainerCrystals, null, 2)),
            new(99, 1, new(StorageKind.RetainerBag, null, 3)), new(99, 1, new(StorageKind.Bag, 1)),
        ], origin);

    [Fact]
    public void PickingAResultMarksItAloneUntilItIsPickedAgain()
    {
        snapshot = Retainers(SnapshotOrigin.AllaganTools);
        session.Open();
        SearchAt(10, "l:<1");
        Assert.Equal([3UL], session.RetainersWithout);

        session.Pick(5187);
        Assert.True(session.Marked!.Contains(5187));
        Assert.False(session.Marked.Contains(7));
        Assert.Equal(2, session.Results.Count);
        Assert.Equal([2UL, 3UL], session.RetainersWithout.Order());

        session.Update(TimeSpan.FromSeconds(12));
        Assert.Equal(5187u, session.PickedItem);

        session.Pick(5187);
        Assert.Same(session.Matches, session.Marked);
        Assert.Equal([3UL], session.RetainersWithout);
    }

    [Fact]
    public void ThePickEndsWithTheTextTheItemOrTheSearch()
    {
        session.Open();
        SearchAt(10, "寶");
        session.Pick(5187);
        SearchAt(10.1, "寶石");
        Assert.Null(session.PickedItem);

        session.Pick(5187);
        snapshot = new([], SnapshotOrigin.AllaganTools);
        SearchAt(12, "寶石");
        Assert.Null(session.PickedItem);
        Assert.Same(session.Matches, session.Marked);

        snapshot = null;
        SearchAt(14, "寶石");
        session.Pick(5187);
        session.Close();
        Assert.Null(session.PickedItem);
        Assert.Null(session.Marked);
    }

    [Fact]
    public void WithoutAllaganToolsNoRetainerIsKnownToHoldNothing()
    {
        snapshot = Retainers(SnapshotOrigin.AllaganToolsNotLoaded);
        session.Open();
        SearchAt(10, "寶");

        Assert.Empty(session.RetainersWithout);
    }

    [Fact]
    public void AClosedSessionDoesNotSearch()
    {
        SearchAt(10, "寶");

        Assert.Null(session.Matches);
        Assert.Equal(0, snapshots);
    }

    [Fact]
    public void ConflictsAreCheckedEachTimeTheSearchOpens()
    {
        session.Open();
        Assert.Null(session.ConflictNotice);

        conflict = "衝突";
        session.Open();
        Assert.Null(session.ConflictNotice);

        session.Close();
        session.Open();
        Assert.Equal("衝突", session.ConflictNotice);
    }
}
