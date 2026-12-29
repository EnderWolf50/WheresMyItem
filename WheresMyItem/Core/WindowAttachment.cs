using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace WheresMyItem.Core;

/// <summary>Where the box sits beside a window, at scale 1. By default above the window, in line with its left side.</summary>
/// <param name="Below">Measured from the window's bottom edge instead of its top one.</param>
/// <param name="FromRight">Measured from the window's right side, to the box's own right side.</param>
/// <param name="Shift">How far the box is moved to the right.</param>
/// <param name="Gap">The space between that edge and the box, negative when the box is over the edge.</param>
public readonly record struct WindowSpot(bool Below, bool FromRight, float Shift, float Gap)
{
    public static readonly WindowSpot Default = new(Below: false, FromRight: false, Shift: 0, Gap: 4);
}

/// <summary>Places the box and the list beside one of the game's windows. All sizes are in pixels.</summary>
public static class WindowAttachment
{
    /// <summary>The box at its spot, or at the same distance from the opposite edge when only that is on the screen.</summary>
    public static Frame PlaceBox(WindowSpot spot, Frame window, Vector2 size, float scale, Vector2 screen)
    {
        var shift = spot.Shift * scale;
        var gap = spot.Gap * scale;
        var left = spot.FromRight ? window.End.X - size.X + shift : window.Position.X + shift;
        var above = window.Position.Y - gap - size.Y;
        var below = window.End.Y + gap;
        var (wanted, other) = spot.Below ? (below, above) : (above, below);
        var top = !IsOnScreen(wanted) && IsOnScreen(other) ? other : wanted;
        return Placement.KeepOnScreen(new(new(left, top), size), screen);

        bool IsOnScreen(float y) => y >= 0 && y + size.Y <= screen.Y;
    }

    /// <summary>The spot that puts the box where the frame is, measured from the nearest edges of the window.</summary>
    public static WindowSpot SpotOf(Frame box, Frame window, float scale, Vector2 screen)
    {
        box = Placement.KeepOnScreen(box, screen);
        var isBelow = box.Centre.Y > window.Centre.Y;
        var isFromRight = box.Centre.X > window.Centre.X;
        var shift = isFromRight ? box.End.X - window.End.X : box.Position.X - window.Position.X;
        var gap = isBelow ? box.Position.Y - window.End.Y : window.Position.Y - box.End.Y;
        return new(isBelow, isFromRight, shift / scale, gap / scale);
    }

    /// <summary>
    /// The room for a list next to the box, in the first place that covers no window: away from the window, right of it,
    /// left of it. When every place covers some window, the first that leaves at least this window free. Null when none does.
    /// </summary>
    /// <param name="enoughHeight">The least height worth taking.</param>
    public static ListRoom? PlaceList(
        Frame box, Frame window, IEnumerable<Frame> windows, float width, float gap, float enoughHeight, Vector2 screen)
    {
        var isAbove = box.Centre.Y < window.Centre.Y;
        var right = Math.Max(box.End.X, window.End.X) + gap;
        var left = Math.Min(box.Position.X, window.Position.X) - gap - width;
        ListRoom[] rooms =
        [
            .. new[]
            {
                isAbove ? Up(box.Centre.X - width / 2, box.Position.Y - gap) : Down(box.Centre.X - width / 2, box.End.Y + gap),
                Beside(right),
                Beside(left),
            }.Where(room => room.MaxHeight >= enoughHeight && room.Left >= 0 && room.Left + width <= screen.X),
        ];

        return FirstClearOf(windows) ?? FirstClearOf([window]);

        // Beside the window the list starts level with the box and grows along the window.
        ListRoom Beside(float x) => isAbove ? Down(x, box.Position.Y) : Up(x, box.End.Y);

        ListRoom Up(float x, float edge) => new(x, edge, true, Placement.MaxListHeight(edge, screen));

        ListRoom Down(float x, float edge) => new(x, edge, false, Placement.MaxListHeight(screen.Y - edge, screen));

        ListRoom? FirstClearOf(IEnumerable<Frame> frames)
        {
            foreach (var room in rooms)
                if (!frames.Any(frame => Placement.Overlap(room.Fit(new(width, room.MaxHeight)), frame))) return room;

            return null;
        }
    }
}
