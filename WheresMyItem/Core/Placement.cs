using System;
using System.Numerics;

namespace WheresMyItem.Core;

/// <summary>A point of the game's screen as fractions of its size, so it survives a change of resolution or scale.</summary>
public readonly record struct ScreenPoint(float X, float Y);

/// <summary>A rectangle in pixels, measured from the top left corner of the game's screen.</summary>
public readonly record struct Frame(Vector2 Position, Vector2 Size)
{
    public Vector2 End => Position + Size;

    public Vector2 Centre => Position + Size / 2;

    public bool Contains(Vector2 point) =>
        point.X >= Position.X && point.X < End.X && point.Y >= Position.Y && point.Y < End.Y;
}

/// <summary>Where the player put the box and the list.</summary>
public sealed class SearchPlacement
{
    /// <summary>The middle of the box's bottom edge, or null for the default place.</summary>
    public ScreenPoint? Box { get; set; }

    /// <summary>
    /// The middle of the edge the list grows from, or null while the list follows the box. That edge is the bottom one
    /// in the lower half of the screen and the top one in the upper half.
    /// </summary>
    public ScreenPoint? List { get; set; }

    /// <summary>Whether the box sits beside the window used last, once there has been one.</summary>
    public bool AttachesToWindows { get; set; }

    /// <summary>Where it sits there, or null for wherever there is room.</summary>
    public WindowSpot? BesideWindow { get; set; }

    public void Reset()
    {
        Box = List = null;
        BesideWindow = null;
    }
}

/// <summary>The room for the list, whose height is only known once it is filled.</summary>
/// <param name="Left">The list's left side.</param>
/// <param name="Edge">The height of the edge that stays put while the list grows.</param>
public readonly record struct ListRoom(float Left, float Edge, bool GrowsUp, float MaxHeight)
{
    public Frame Fit(Vector2 size) => new(new(Left, GrowsUp ? Edge - size.Y : Edge), size);
}

/// <summary>Turns places into rectangles on the screen and back. All sizes are in pixels.</summary>
public static class Placement
{
    private const float MaxListShareOfScreen = 0.4f;

    /// <summary>The whole box, always on the screen.</summary>
    /// <param name="defaultBottom">How far above the bottom of the screen the box sits by default.</param>
    public static Frame PlaceBox(ScreenPoint? place, Vector2 size, Vector2 screen, float defaultBottom)
    {
        var bottom = place is { } point ? ToPixels(point, screen) : new(screen.X / 2, screen.Y - defaultBottom);
        return KeepOnScreen(new(new(bottom.X - size.X / 2, bottom.Y - size.Y), size), screen);
    }

    /// <param name="gap">The space between the box and a list that follows it.</param>
    /// <param name="minHeight">The height that must stay on the screen, enough for one row.</param>
    public static ListRoom PlaceList(
        ScreenPoint? place, Frame box, float width, float gap, float minHeight, Vector2 screen)
    {
        float left, edge;
        bool growsUp;
        if (place is { } point)
        {
            var anchor = ToPixels(point, screen);
            left = anchor.X - width / 2;
            edge = anchor.Y;
            growsUp = IsInLowerHalf(edge, screen);
        }
        else
        {
            left = box.Centre.X - width / 2;
            growsUp = IsInLowerHalf(box.Centre.Y, screen);
            edge = growsUp ? box.Position.Y - gap : box.End.Y + gap;
        }

        edge = growsUp
                   ? Math.Min(Math.Max(edge, minHeight), screen.Y)
                   : Math.Max(Math.Min(edge, screen.Y - minHeight), 0);
        var room = growsUp ? edge : screen.Y - edge;
        return new(ClampStart(left, width, screen.X), edge, growsUp, MaxListHeight(room, screen));
    }

    public static float MaxListHeight(float room, Vector2 screen) => Math.Min(room, screen.Y * MaxListShareOfScreen);

    /// <summary>
    /// A bar in line with the box, in the first free spot of: below it, above it, below the list, above the list.
    /// </summary>
    public static Frame PlaceToolbar(Frame box, Frame list, Vector2 size, float gap, Vector2 screen)
    {
        ReadOnlySpan<float> tops = [box.End.Y + gap, box.Position.Y - gap - size.Y, list.End.Y + gap, list.Position.Y - gap - size.Y];
        var left = box.Centre.X - size.X / 2;
        foreach (var top in tops)
        {
            var spot = new Frame(new(left, top), size);
            if (top >= 0 && spot.End.Y <= screen.Y && !Overlap(spot, box) && !Overlap(spot, list)) return KeepOnScreen(spot, screen);
        }

        return KeepOnScreen(new(new(left, tops[0]), size), screen);
    }

    /// <summary>The place that puts the box where the frame is, or as near as the screen allows.</summary>
    public static ScreenPoint BoxPlaceOf(Frame box, Vector2 screen)
    {
        box = KeepOnScreen(box, screen);
        return ToFractions(new(box.Centre.X, box.End.Y), screen);
    }

    /// <summary>
    /// The place that puts a list where the frame is, or as near as the screen allows, held by the edge it grows from there.
    /// </summary>
    public static ScreenPoint ListPlaceOf(Frame list, Vector2 screen)
    {
        list = KeepOnScreen(list, screen);
        var edge = IsInLowerHalf(list.Centre.Y, screen) ? list.End.Y : list.Position.Y;
        return ToFractions(new(list.Centre.X, edge), screen);
    }

    /// <summary>The place that keeps a list where its room is, held by the same edge.</summary>
    public static ScreenPoint ListPlaceOf(ListRoom room, float width, Vector2 screen) =>
        ToFractions(new(room.Left + width / 2, room.Edge), screen);

    private static bool IsInLowerHalf(float y, Vector2 screen) => y > screen.Y / 2;

    private static bool Overlap(Frame a, Frame b) =>
        a.Position.X < b.End.X && b.Position.X < a.End.X && a.Position.Y < b.End.Y && b.Position.Y < a.End.Y;

    public static Frame KeepOnScreen(Frame frame, Vector2 screen) => frame with
    {
        Position = new(ClampStart(frame.Position.X, frame.Size.X, screen.X),
                       ClampStart(frame.Position.Y, frame.Size.Y, screen.Y)),
    };

    private static float ClampStart(float start, float size, float screen) => Math.Max(Math.Min(start, screen - size), 0);

    private static Vector2 ToPixels(ScreenPoint point, Vector2 screen) => new Vector2(point.X, point.Y) * screen;

    private static ScreenPoint ToFractions(Vector2 pixels, Vector2 screen) => new(pixels.X / screen.X, pixels.Y / screen.Y);
}
