using System;
using System.Numerics;
using CentralSearchBar.Game;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace CentralSearchBar.Windows;

/// <summary>
/// How the search looks: the game's own textures, and flat panels for the moments before they have loaded.
/// Sizes are at scale 1.
/// </summary>
internal sealed class Look(UiTextures textures)
{
    public const float PanelPaddingX = 14;
    public const float PanelPaddingY = 12;
    public const float InputPadding = 10;
    public const float IconCell = 40;
    public const float RuleHeight = 4;
    public const float SmallTextShare = 0.82f;

    public static readonly uint White = Colour(0xFFFFFF);
    public static readonly uint Name = Colour(0xEEEEEE);
    public static readonly uint Place = Colour(0xC5C5C5);
    public static readonly uint Note = Colour(0xB5B5B5);
    public static readonly uint Button = Colour(0xBBBBBB);
    public static readonly uint LinkUnderline = Colour(0x998A5C);
    public static readonly uint LinkHover = Colour(0xC8B668, 0.33f);
    public static readonly uint Outline = Colour(0xC8B668);
    public static readonly uint OutlineText = Colour(0x161616);

    private const float IconSize = 36;
    private const float IconFrameSize = 44;
    private const float IconRounding = 4;
    private const float FocusMargin = 2;
    private const float FlatRounding = 6;

    private static readonly uint FlatBackground = Colour(0x161616, 0.93f);
    private static readonly uint FlatBorder = Colour(0x555555);
    private static readonly uint FlatFocus = Colour(0xA8925A);
    private static readonly uint Shadow = Colour(0x000000, 0.8f);

    private static readonly Part
        Tooltip = new("ToolTipS", new(64, 48), new(0, 0), new(64, 48), Cut: new(24, 22), Corner: 12),
        Input = new("TextInputA", new(144, 48), new(48, 0), new(96, 48), Cut: new(20, 20), Corner: 10),
        InputFocus = new("TextInputA", new(144, 48), new(0, 0), new(48, 48), Cut: new(20, 20), Corner: 10),
        IconFrame = new("IconA_Frame", new(852, 288), new(0, 0), new(96, 96), Cut: Vector2.Zero, Corner: 0),
        Line = new("WindowA_Line", new(64, 8), new(0, 0), new(64, 8), Cut: new(24, 0), Corner: 12);

    /// <summary>The size of places, amounts and notes, in pixels.</summary>
    public static float SmallText => ImGui.GetFontSize() * SmallTextShare;

    private static float Scale => ImGuiHelpers.GlobalScale;

    public void DrawPanel(Vector2 min, Vector2 max)
    {
        if (!TryDraw(Tooltip, min, max)) DrawFlat(min, max, FlatBorder);
    }

    public void DrawInput(Vector2 min, Vector2 max, bool isFocused)
    {
        if (!TryDraw(Input, min, max)) DrawFlat(min, max, isFocused ? FlatFocus : FlatBorder);
        if (!isFocused) return;

        // The glow lies around the field, outside its window.
        var margin = new Vector2(FocusMargin * Scale);
        var draw = ImGui.GetWindowDrawList();
        draw.PushClipRect(min - margin, max + margin, false);
        TryDraw(InputFocus, min - margin, max + margin);
        draw.PopClipRect();
    }

    /// <summary>Draws an item's icon in the middle of a cell of <see cref="IconCell"/>.</summary>
    public void DrawIcon(ImTextureID icon, Vector2 cell)
    {
        var centre = cell + new Vector2(IconCell / 2 * Scale);
        var half = new Vector2(IconSize / 2 * Scale);
        ImGui.GetWindowDrawList().AddImageRounded(
            icon, centre - half, centre + half, Vector2.Zero, Vector2.One, White, IconRounding * Scale);

        var halfFrame = new Vector2(IconFrameSize / 2 * Scale);
        TryDraw(IconFrame, centre - halfFrame, centre + halfFrame);
    }

    public void DrawRule(Vector2 position, float width)
    {
        var end = position + new Vector2(width, RuleHeight * Scale);
        if (TryDraw(Line, position, end)) return;

        ImGui.GetWindowDrawList().AddRectFilled(position + new Vector2(0, Scale), end - new Vector2(0, 2 * Scale), FlatBorder);
    }

    /// <summary>Text with a shadow, since the panel lets the game show through.</summary>
    public static void Text(string text, Vector2 position, float size, uint colour, float wrapWidth = 0)
    {
        var draw = ImGui.GetWindowDrawList();
        draw.AddText(ImGui.GetFont(), size, position + new Vector2(Scale), Shadow, text, wrapWidth);
        draw.AddText(ImGui.GetFont(), size, position, colour, text, wrapWidth);
    }

    public static void Glyph(FontAwesomeIcon icon, Vector2 position, float size, uint colour)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        Text(icon.ToIconString(), position, size, colour);
    }

    public static float GlyphWidth(FontAwesomeIcon icon, float size)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        return ImGui.CalcTextSize(icon.ToIconString()).X * size / ImGui.GetFontSize();
    }

    /// <summary>
    /// Draws a part of a texture with its corners unstretched. False, and nothing drawn, while it is not loaded.
    /// </summary>
    private bool TryDraw(Part part, Vector2 min, Vector2 max)
    {
        if (!textures.TryGet(part.Texture, out var texture)) return false;

        var corner = Vector2.Min(new(part.Corner * Scale), (max - min) / 2);
        if (part.Cut.X == 0) corner.X = 0;
        if (part.Cut.Y == 0) corner.Y = 0;

        ReadOnlySpan<float> x = [min.X, min.X + corner.X, max.X - corner.X, max.X],
                            y = [min.Y, min.Y + corner.Y, max.Y - corner.Y, max.Y],
                            u = [part.Min.X, part.Min.X + part.Cut.X, part.Max.X - part.Cut.X, part.Max.X],
                            v = [part.Min.Y, part.Min.Y + part.Cut.Y, part.Max.Y - part.Cut.Y, part.Max.Y];
        var draw = ImGui.GetWindowDrawList();
        for (var row = 0; row < 3; row++)
        for (var column = 0; column < 3; column++)
        {
            if (x[column] >= x[column + 1] || y[row] >= y[row + 1]) continue;

            draw.AddImage(texture, new(x[column], y[row]), new(x[column + 1], y[row + 1]),
                          new Vector2(u[column], v[row]) / part.TextureSize,
                          new Vector2(u[column + 1], v[row + 1]) / part.TextureSize);
        }

        return true;
    }

    private static void DrawFlat(Vector2 min, Vector2 max, uint border)
    {
        var draw = ImGui.GetWindowDrawList();
        draw.AddRectFilled(min, max, FlatBackground, FlatRounding * Scale);
        draw.AddRect(min, max, border, FlatRounding * Scale, ImDrawFlags.None, Scale);
    }

    private static uint Colour(uint rgb, float alpha = 1) =>
        ImGui.ColorConvertFloat4ToU32(new((rgb >> 16) / 255f, (rgb >> 8 & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha));

    /// <summary>A rectangle of a game texture, in the texture's own pixels.</summary>
    /// <param name="Cut">How far from each side the part is cut. Zero stretches it whole in that direction.</param>
    /// <param name="Corner">The size on screen of what is cut off.</param>
    private sealed record Part(string Texture, Vector2 TextureSize, Vector2 Min, Vector2 Max, Vector2 Cut, float Corner);
}
