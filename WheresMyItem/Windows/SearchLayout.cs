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

    /// <summary>The same, beside the window opened last when the player wants that and one is open.</summary>
    public static SearchLayout Of(SearchPlacement placement, ShownWindows windows)
    {
        if (!placement.AttachesToWindows || windows.Latest is not { } window) return Of(placement);

        var scale = ImGuiHelpers.GlobalScale;
        var (width, gap) = (Width * scale, ListGap * scale);
        var box = WindowAttachment.PlaceBox(
            placement.Spot ?? WindowSpot.Default, window, new Vector2(Width, BoxHeight) * scale, scale, Screen);
        var beside = placement.List is null
                         ? WindowAttachment.PlaceList(box, window, windows.Frames, width, gap, EnoughListHeight * scale, Screen)
                         : null;
        return new(box,
                   beside ?? Placement.PlaceList(placement.List, box, width, gap, ResultList.MinHeight * scale, Screen),
                   window);
    }
}
