using System.Collections.Generic;
using System.Linq;

namespace WheresMyItem.Core;

/// <summary>The windows the search marks items in that are on screen, in the order they were opened.</summary>
public sealed class ShownWindows
{
    private List<(string Name, Frame Frame)> shown = [];

    public bool Any => shown.Count > 0;

    /// <summary>The window opened last, or null while none is on screen.</summary>
    public Frame? Latest => Any ? shown[^1].Frame : null;

    public IEnumerable<Frame> Frames => shown.Select(window => window.Frame);

    public void Update(IReadOnlyList<(string Name, Frame Frame)> now)
    {
        var known = shown.Select(window => window.Name).ToList();
        shown = [.. now.OrderBy(window => known.IndexOf(window.Name) is var at && at < 0 ? known.Count : at)];
    }
}
