using System.Numerics;
using WheresMyItem.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace WheresMyItem.Windows;

/// <summary>Where the box and the list go on the game's screen this frame.</summary>
/// <param name="Window">The game window the box is attached to, if any.</param>
internal readonly record struct SearchLayout(Frame Box, ListRoom List, Frame? Window = null)
{
    // Sizes at scale 1.
    private const float BoxHeight = 34;
    private const float ListGap = 6;
    private const float DefaultBottom = 120;
    private const float EnoughListHeight = 160; // three rows

    public const float Width = 340;

    public static Vector2 Screen => ImGui.GetMainViewport().Size;

    public static SearchLayout Of(SearchPlacement placement)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var box = Placement.PlaceBox(placement.Box, new Vector2(Width, BoxHeight) * scale, Screen, DefaultBottom * scale);
        return new(box, Placement.PlaceList(
                       placement.List, box, Width * scale, ListGap * scale, ResultList.MinHeight * scale, Screen));
    }

    /// <summary>The same, beside the window used last when the player wants that and there has been one.</summary>
    public static SearchLayout Of(SearchPlacement placement, ShownWindows windows)
    {
        var layout = Of(placement);
        if (!placement.AttachesToWindows || windows.Current is not { } window) return layout;

        var attachment = AttachmentFor(placement);
        var box = attachment.PlaceBox(placement.BesideWindow, window, [.. windows.Frames]);
        return new(box, placement.List is null ? attachment.PlaceList(box) : layout.List, window);
    }

    /// <summary>Remembers where the box was dropped, from the window it is attached to if there is one.</summary>
    public void Drop(Frame box, SearchPlacement placement)
    {
        if (Window is { } window) placement.BesideWindow = AttachmentFor(placement).SpotOf(box, window);
        else placement.Box = Placement.BoxPlaceOf(box, Screen);
    }

    private static WindowAttachment AttachmentFor(SearchPlacement placement)
    {
        var scale = ImGuiHelpers.GlobalScale;
        return new(new Vector2(Width, BoxHeight) * scale, ListGap * scale, EnoughListHeight * scale,
                   hasList: placement.List is null, scale, Screen);
    }
}
