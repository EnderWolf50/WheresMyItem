using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace WheresMyItem.Core;

/// <summary>Where the player put the box beside a window, at scale 1.</summary>
/// <param name="Gap">The space between that side of the window and the box, negative when the box is over it.</param>
/// <param name="Down">How far the box's top is below the window's.</param>
public readonly record struct WindowSpot(bool OnRight, float Gap, float Down);

/// <summary>
/// Places the box beside one of the game's windows, level with its top, and the list in line with the box. All sizes are
/// in pixels.
/// </summary>
/// <param name="gap">The space between the window, the box and the list.</param>
/// <param name="enoughHeight">The least height worth taking for a list.</param>
/// <param name="hasList">Whether the list follows the box.</param>
public sealed class WindowAttachment(Vector2 boxSize, float gap, float enoughHeight, bool hasList, float scale, Vector2 screen)
{
    public Frame PlaceBox(WindowSpot? spot, Frame window, IReadOnlyCollection<Frame> windows) =>
        spot is { } chosen ? PlaceAt(chosen, window) : FindRoom(window, windows);

    /// <summary>The spot that puts the box where the frame is.</summary>
    public WindowSpot SpotOf(Frame box, Frame window)
    {
        box = Placement.KeepOnScreen(box, screen);
        var isOnRight = box.Centre.X > window.Centre.X;
        var distance = isOnRight ? box.Position.X - window.End.X : window.Position.X - box.End.X;
        return new(isOnRight, distance / scale, (box.Position.Y - window.Position.Y) / scale);
    }

    /// <summary>The room under the box, or over it when the screen ends too soon.</summary>
    public ListRoom PlaceList(Frame box)
    {
        var top = box.End.Y + gap;
        var under = Placement.MaxListHeight(screen.Y - top, screen);
        if (under >= enoughHeight) return new(box.Position.X, top, false, under);

        var bottom = box.Position.Y - gap;
        return new(box.Position.X, bottom, true, Placement.MaxListHeight(bottom, screen));
    }

    /// <summary>The player's spot, or the same one on the other side when only that is on the screen.</summary>
    private Frame PlaceAt(WindowSpot spot, Frame window)
    {
        var wanted = Beside(window, spot.OnRight, spot.Gap * scale, spot.Down * scale);
        var other = Beside(window, !spot.OnRight, spot.Gap * scale, spot.Down * scale);
        return Placement.KeepOnScreen(!IsAcross(wanted) && IsAcross(other) ? other : wanted, screen);
    }

    /// <summary>
    /// Right beside the window, on the side where the box and a full list cover the least of the windows, the left one if
    /// both are as good. A side that is not wholly on the screen is only taken when neither is.
    /// </summary>
    private Frame FindRoom(Frame window, IReadOnlyCollection<Frame> windows)
    {
        Frame[] sides = [Beside(window, false, gap, 0), Beside(window, true, gap, 0)];
        Frame[] whole = [.. sides.Where(IsAcross)];
        return (whole.Length > 0 ? whole : sides)
               .Select(box => Placement.KeepOnScreen(box, screen))
               .MinBy(box => windows.Sum(other => SharedArea(TakenBy(box), other)));
    }

    private static float SharedArea(Frame a, Frame b)
    {
        var size = Vector2.Min(a.End, b.End) - Vector2.Max(a.Position, b.Position);
        return Math.Max(size.X, 0) * Math.Max(size.Y, 0);
    }

    /// <summary>The box together with the longest list it can have.</summary>
    private Frame TakenBy(Frame box)
    {
        if (!hasList) return box;

        var room = PlaceList(box);
        var list = room.Fit(new(boxSize.X, room.MaxHeight));
        var start = Vector2.Min(box.Position, list.Position);
        return new(start, Vector2.Max(box.End, list.End) - start);
    }

    private Frame Beside(Frame window, bool onRight, float distance, float down) => new(
        new(onRight ? window.End.X + distance : window.Position.X - distance - boxSize.X, window.Position.Y + down), boxSize);

    /// <summary>Whether the box is on the screen from side to side, but for what turning a spot into pixels rounds off.</summary>
    private bool IsAcross(Frame box) => box.Position.X >= -0.5f && box.End.X <= screen.X + 0.5f;
}
