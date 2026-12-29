using System.Numerics;
using CentralSearchBar.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace CentralSearchBar.Windows;

/// <summary>Where the box and the list go on the game's screen this frame.</summary>
internal readonly record struct SearchLayout(Frame Box, ListRoom List)
{
    // Sizes at scale 1.
    private const float BoxHeight = 28;
    private const float ListGap = 6;
    private const float DefaultBottom = 120;

    public const float Width = 340;

    public static Vector2 Screen => ImGui.GetMainViewport().Size;

    public static SearchLayout Of(SearchPlacement placement)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var box = Placement.PlaceBox(placement.Box, new Vector2(Width, BoxHeight) * scale, Screen, DefaultBottom * scale);
        return new(box, Placement.PlaceList(
                       placement.List, box, Width * scale, ListGap * scale, ResultList.MinHeight * scale, Screen));
    }
}
