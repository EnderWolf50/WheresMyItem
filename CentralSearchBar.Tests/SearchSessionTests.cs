using System;
using CentralSearchBar.Core;
using Xunit;

namespace CentralSearchBar.Tests;

public class SearchSessionTests
{
    private readonly SearchSession session;
    private uint ownedRubies = 1;
    private int snapshots;
    private string? conflict;

    public SearchSessionTests()
    {
        session = new(new([(5187, "紅寶石"), (7, "火之碎晶")]), TakeSnapshot, () => conflict);
    }

    private StorageSnapshot TakeSnapshot()
    {
        snapshots++;
        return new([new(5187, ownedRubies, new(StorageKind.Bag, 1))], SnapshotOrigin.AllaganToolsNotLoaded);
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
