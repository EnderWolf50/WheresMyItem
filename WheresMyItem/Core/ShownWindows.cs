using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace WheresMyItem.Core;

/// <summary>The windows the search goes with that are on screen, the one used last at the end.</summary>
public sealed class ShownWindows
{
    private List<(string Name, Frame Frame)> shown = [];
    private Frame? held;
    private string? focused;
    private bool wasDown;

    public bool Any => shown.Count > 0;

    /// <summary>Whether the last <see cref="Update"/> found a window that was not there before.</summary>
    public bool HasOpened { get; private set; }

    /// <summary>
    /// The window opened, focused or clicked last. While none is on screen, the last one if it is being held, or null.
    /// </summary>
    public Frame? Current => Any ? shown[^1].Frame : held;

    public IEnumerable<Frame> Frames => shown.Select(window => window.Frame);

    /// <param name="focusedNow">The one of them the game has focused, or null for none.</param>
    /// <param name="hold">Another window is about to follow, so the place of the last one to close still counts.</param>
    public void Update(IReadOnlyList<(string Name, Frame Frame)> now, string? focusedNow, bool hold = false)
    {
        held = hold ? Current : null;
        var known = shown.Select(window => window.Name).ToList();
        HasOpened = now.Any(window => !known.Contains(window.Name));
        shown = [.. now.OrderBy(window => known.IndexOf(window.Name) is var at && at < 0 ? known.Count : at)];

        // Only a change counts, or a window that keeps the focus would hold back one opened or clicked since.
        if (focusedNow != focused && focusedNow is not null) Use(focusedNow);
        focused = focusedNow;
    }

    /// <summary>Takes a click in a window as using it. Where windows overlap, only the game knows which one got it.</summary>
    /// <param name="mouse">Where the pointer is on the game's screen, or null while it is over something else.</param>
    public void Point(bool leftDown, Vector2? mouse)
    {
        var isPressed = leftDown && !wasDown;
        wasDown = leftDown;
        if (!isPressed || mouse is not { } point) return;

        var hit = shown.Where(window => window.Frame.Contains(point)).ToArray();
        if (hit.Length == 1) Use(hit[0].Name);
    }

    private void Use(string name)
    {
        var at = shown.FindIndex(window => window.Name == name);
        if (at < 0) return;

        var window = shown[at];
        shown.RemoveAt(at);
        shown.Add(window);
    }
}
