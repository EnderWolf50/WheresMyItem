using System;
using System.Collections.Generic;
using System.Linq;

namespace WheresMyItem.Core;

/// <param name="IsLoaded">The game has loaded the window's nodes, so that its size means something.</param>
public readonly record struct OpenWindow(string Name, Frame Frame, bool IsLoaded);

/// <summary>
/// Holds a window back until it has kept its place for a moment: one that is just opening can be on screen before the
/// game has put it where it belongs. After that it is followed at once.
/// </summary>
public sealed class WindowSettling
{
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(50);

    private Dictionary<string, Entry> entries = [];

    /// <summary>Whether a window is being held back.</summary>
    public bool IsAnyOpening => entries.Values.Any(entry => !entry.IsSettled);

    /// <summary>Whether the last <see cref="Update"/> found a window that was not there before.</summary>
    public bool HasOpened { get; private set; }

    /// <summary>The windows the last <see cref="Update"/> found in their place for the first time since they opened.</summary>
    public IReadOnlyList<string> JustSettled { get; private set; } = [];

    /// <summary>The windows that are in their place.</summary>
    public (string Name, Frame Frame)[] Update(IEnumerable<OpenWindow> windows, TimeSpan now)
    {
        var known = entries;
        entries = windows.ToDictionary(window => window.Name, window => Next(window, now));
        HasOpened = entries.Keys.Any(name => !known.ContainsKey(name));
        JustSettled = [.. entries.Where(entry => entry.Value.IsSettled && !known.GetValueOrDefault(entry.Key).IsSettled).Select(entry => entry.Key)];
        return [.. entries.Where(entry => entry.Value.IsSettled).Select(entry => (entry.Key, entry.Value.Frame))];
    }

    private Entry Next(OpenWindow window, TimeSpan now)
    {
        var isKnown = entries.TryGetValue(window.Name, out var entry);
        if (isKnown && entry.IsSettled) return entry with { Frame = window.Frame };

        var isInPlace = window.IsLoaded && window.Frame.Size is { X: > 0, Y: > 0 };
        if (!isKnown || !isInPlace || entry.Frame != window.Frame) return new(window.Frame, now, false);

        return entry with { IsSettled = now - entry.Since >= Moment };
    }

    private readonly record struct Entry(Frame Frame, TimeSpan Since, bool IsSettled);
}
