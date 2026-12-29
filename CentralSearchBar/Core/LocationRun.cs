using System.Collections.Generic;

namespace CentralSearchBar.Core;

public readonly record struct RunSpot(int Line, float X);

public readonly record struct PlacedLocation(RunSpot Label, RunSpot Amount);

/// <summary>Lays an item's locations out in one run of text that wraps between locations.</summary>
public static class LocationRun
{
    /// <param name="labelGap">The space between a location's label and its amount.</param>
    /// <param name="gap">The space between two locations on the same line.</param>
    public static IReadOnlyList<PlacedLocation> Place(
        IReadOnlyList<(float Label, float Amount)> widths, float labelGap, float gap, float lineWidth)
    {
        var placed = new PlacedLocation[widths.Count];
        var line = 0;
        var x = 0f;
        for (var i = 0; i < placed.Length; i++)
        {
            var (labelWidth, amountWidth) = widths[i];
            var width = labelWidth + labelGap + amountWidth;
            if (i > 0) x += gap;
            if (x > 0 && x + width > lineWidth)
            {
                line++;
                x = 0;
            }

            var label = new RunSpot(line, x);
            x += labelWidth + labelGap;

            // Only a location wider than a whole line is broken, before its amount.
            if (width > lineWidth)
            {
                line++;
                x = 0;
            }

            placed[i] = new(label, new(line, x));
            x += amountWidth;
        }

        return placed;
    }
}
