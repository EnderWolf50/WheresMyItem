using System;
using System.Collections.Generic;

namespace CentralSearchBar.Core;

/// <summary>The one owner of what is being searched and what was found. The box and the highlighter read it.</summary>
public sealed class SearchSession(ItemNameIndex index, Func<StorageSnapshot> takeSnapshot, Func<string?> findConflict)
{
    private static readonly TimeSpan SnapshotLifetime = TimeSpan.FromSeconds(1);

    private string searchedText = string.Empty;
    private TimeSpan snapshotTakenAt;

    public bool IsOpen { get; private set; }

    /// <summary>The text in the box. Closing keeps it, and opening searches it again.</summary>
    public string Text { get; private set; } = string.Empty;

    /// <summary>Null while nothing is being searched: closed, or the text is blank.</summary>
    public ItemMatches? Matches { get; private set; }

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

        if (stale) Results = SearchResults.Build(Matches, Snapshot);
    }

    private void EndSearch()
    {
        Matches = null;
        Snapshot = null;
        Results = [];
    }
}
