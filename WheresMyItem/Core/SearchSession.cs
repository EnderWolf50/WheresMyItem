using System;
using System.Collections.Generic;
using System.Linq;

namespace WheresMyItem.Core;

/// <summary>The one owner of what is being searched and what was found. The box and the highlighter read it.</summary>
public sealed class SearchSession(ItemIndex index, Func<StorageSnapshot> takeSnapshot, Func<string?> findConflict)
{
    private static readonly TimeSpan SnapshotLifetime = TimeSpan.FromSeconds(1);

    private string searchedText = string.Empty;
    private TimeSpan snapshotTakenAt;

    public bool IsOpen { get; private set; }

    /// <summary>The text in the box. Closing keeps it, and opening searches it again.</summary>
    public string Text { get; private set; } = string.Empty;

    /// <summary>Null while nothing is being searched: closed, or the text is blank.</summary>
    public ItemMatches? Matches { get; private set; }

    /// <summary>The one result the player wants marked, or null for all of them.</summary>
    public uint? PickedItem { get; private set; }

    /// <summary>What the game's windows mark: the picked item, or every match.</summary>
    public ItemMatches? Marked { get; private set; }

    /// <summary>The retainers known to hold nothing that is marked.</summary>
    public IReadOnlySet<ulong> RetainersWithout { get; private set; } = new HashSet<ulong>();

    public StorageSnapshot? Snapshot { get; private set; }

    public IReadOnlyList<ItemHit> Results { get; private set; } = [];

    /// <summary>Set when another loaded plugin also colours the bags.</summary>
    public string? ConflictNotice { get; private set; }

    public void Open()
    {
        if (IsOpen) return;

        IsOpen = true;
        ConflictNotice = findConflict();
    }

    public void Close()
    {
        IsOpen = false;
        searchedText = string.Empty;
        EndSearch();
    }

    /// <summary>Marks only this result, or all of them again when it is the picked one.</summary>
    public void Pick(uint itemId)
    {
        PickedItem = PickedItem == itemId ? null : itemId;
        Mark();
    }

    /// <summary>Takes the text in the box. It is searched on the next <see cref="Update"/>.</summary>
    public void Enter(string text) => Text = text;

    public void Update(TimeSpan now)
    {
        if (!IsOpen) return;

        var textChanged = Text != searchedText;
        if (textChanged)
        {
            searchedText = Text;
            Matches = index.Find(Text);
            PickedItem = null;
        }

        if (Matches is null)
        {
            EndSearch();
            return;
        }

        var stale = textChanged;
        if (Snapshot is null || now - snapshotTakenAt >= SnapshotLifetime)
        {
            Snapshot = takeSnapshot();
            snapshotTakenAt = now;
            stale = true;
        }

        if (!stale) return;

        Results = SearchResults.Build(Matches, Snapshot);
        Mark();
    }

    private void Mark()
    {
        // The last one may be gone by now, and with it the row that would take the pick back.
        if (Results.All(hit => hit.ItemId != PickedItem)) PickedItem = null;

        Marked = PickedItem is { } itemId ? Matches?.Only(itemId) : Matches;
        RetainersWithout = Marked is null || Snapshot is null
                               ? new HashSet<ulong>()
                               : SearchResults.RetainersWithout(Marked, Snapshot);
    }

    private void EndSearch()
    {
        Matches = null;
        Snapshot = null;
        Results = [];
        Mark();
    }
}
