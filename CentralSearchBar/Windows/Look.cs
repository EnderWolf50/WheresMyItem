using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace CentralSearchBar.Windows;

/// <summary>What the search bar and the result list share. Sizes are at scale 1.</summary>
internal static class Look
{
    public const float PaddingX = 10;
    public const float PaddingY = 8;

    public static readonly uint BarBackground = Colour(0x161616, 0.96f);
    public static readonly uint BarBorder = Colour(0xA8925A);
    public static readonly uint ListBackground = Colour(0x161616, 0.93f);
    public static readonly uint ListBorder = Colour(0x555555);
    public static readonly uint Rule = Colour(0x444444);
    public static readonly uint Gold = Colour(0xF0DCA0);
    public static readonly uint Grey = Colour(0xBBBBBB);
    public static readonly uint DarkGrey = Colour(0x999999);
    public static readonly uint White = Colour(0xFFFFFF);
    public static readonly uint LinkUnderline = Colour(0x998A5C);
    public static readonly uint LinkHover = Colour(0xC8B668, 0.33f);

    private const float Rounding = 6;

    public static void Panel(Vector2 min, Vector2 max, uint background, uint border)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var draw = ImGui.GetWindowDrawList();
        draw.AddRectFilled(min, max, background, Rounding * scale);
        draw.AddRect(min, max, border, Rounding * scale, ImDrawFlags.None, scale);
    }

    public static void Text(string text, Vector2 position, float size, uint colour, float wrapWidth = 0) =>
        ImGui.GetWindowDrawList().AddText(ImGui.GetFont(), size, position, colour, text, wrapWidth);

    public static void Icon(FontAwesomeIcon icon, Vector2 position, float size, uint colour)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        Text(icon.ToIconString(), position, size, colour);
    }

    public static float IconWidth(FontAwesomeIcon icon, float size)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        return ImGui.CalcTextSize(icon.ToIconString()).X * size / ImGui.GetFontSize();
    }

    private static uint Colour(uint rgb, float alpha = 1) =>
        ImGui.ColorConvertFloat4ToU32(new((rgb >> 16) / 255f, (rgb >> 8 & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha));
}
