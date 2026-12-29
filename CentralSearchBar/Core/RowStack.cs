using System;
using System.Collections.Generic;

namespace CentralSearchBar.Core;

/// <summary>Rows of different heights on top of each other, so a scrolled list can draw only the ones in view.</summary>
public sealed class RowStack
{
    private readonly float[] bottoms;

    public RowStack(IReadOnlyList<float> heights)
    {
        bottoms = new float[heights.Count];
        for (var i = 0; i < bottoms.Length; i++) bottoms[i] = TopOf(i) + heights[i];
    }

    public float Height => TopOf(bottoms.Length);

    public float TopOf(int row) => row == 0 ? 0 : bottoms[row - 1];

    /// <summary>The rows that touch the view, as a start index and an exclusive end.</summary>
    public (int Start, int End) InView(float scroll, float viewHeight)
    {
        var start = Array.BinarySearch(bottoms, scroll);
        start = start < 0 ? ~start : start + 1;

        var end = start;
        while (end < bottoms.Length && TopOf(end) < scroll + viewHeight) end++;
        return (start, end);
    }
}
