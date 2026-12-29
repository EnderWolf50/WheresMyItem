using System;
using System.Numerics;
using WheresMyItem.Game;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace WheresMyItem.Windows;

/// <summary>
/// How the search looks: the game's own textures, and flat panels for the moments before they have loaded.
/// Sizes are at scale 1.
/// </summary>
internal sealed class Look(UiTextures textures)
{
    public const float PanelPaddingX = 14;
    public const float PanelPaddingY = 12;
    public const float InputTextInset = 38;
    public const float CheckboxSize = 16;
    public const float IconCell = 40;
    public const float RuleHeight = 4;
    public const float SmallTextShare = 0.82f;

    public static readonly uint White = Colour(0xFFFFFF);
    public static readonly uint Name = Colour(0xEEEEEE);
    public static readonly uint Place = Colour(0xC5C5C5);
    public static readonly uint Note = Colour(0xB5B5B5);
    public static readonly uint LinkUnderline = Colour(0x998A5C);
    public static readonly uint LinkHover = Colour(0xC8B668, 0.33f);
    public static readonly uint RowHover = Colour(0xC8B668, 0.12f);
    public static readonly uint RowPicked = Colour(0xC8B668, 0.3f);

    private const float IconSize = 36;
    private const float IconFrameSize = 44;
    private const float IconRounding = 4;
    private const float ButtonHeight = 25;
    private const float ButtonPadding = 12;
    private const float ButtonGap = 6;
    private const float PanelMargin = 2.5f;
    private const float GlassSize = 18;
    private const float HandlePadding = 4;
    private const float GlassLeft = 13;
    private const float LineInset = 14;
    private const float LineBottom = 4;
    private const float LineThickness = 1.5f;
    private const float LineFade = 0.12f;
    private const float FlatRounding = 6;

    private static readonly uint FlatBackground = Colour(0x161616, 0.93f);
    private static readonly uint FlatBorder = Colour(0x555555);
    private static readonly uint FlatCheck = Colour(0xE3A62B);
    private static readonly uint InputLine = Colour(0xE3C56B, 0.3f), InputLineFocused = Colour(0xE3C56B);
    private static readonly uint InputLineEnd = Colour(0xE3C56B, 0);
    private static readonly uint Shadow = Colour(0x000000, 0.8f);

    private static readonly Part
        Tooltip = new("ToolTipS", new(64, 48), new(0, 0), new(64, 48), Cut: new(24, 22), Corner: 12),
        Glass = new("RecipeNoteBook", new(176, 260), new(68, 170), new(114, 216), Cut: Vector2.Zero, Corner: 0),
        Block = new("HudLayout", new(312, 256), new(2, 2), new(86, 62), Cut: new(20, 20), Corner: 10),
        ButtonFace = new("ButtonA", new(200, 56), new(1, 1), new(199, 51), Cut: new(25, 25), Corner: 12.5f),
        Unchecked = new("CheckBoxA", new(64, 32), new(0, 0), new(32, 32), Cut: Vector2.Zero, Corner: 0),
        Checked = new("CheckBoxA", new(64, 32), new(32, 0), new(64, 32), Cut: Vector2.Zero, Corner: 0),
        IconFrame = new("IconA_Frame", new(852, 288), new(0, 0), new(96, 96), Cut: Vector2.Zero, Corner: 0),
        Line = new("WindowA_Line", new(64, 8), new(0, 0), new(64, 8), Cut: new(24, 0), Corner: 12);

    /// <summary>The size of places, amounts and notes, in pixels.</summary>
    public static float SmallText => ImGui.GetFontSize() * SmallTextShare;

    private static float Scale => ImGuiHelpers.GlobalScale;

    public void DrawPanel(Vector2 min, Vector2 max)
    {
        if (!TryDraw(Tooltip, min, max)) DrawFlat(min, max, FlatBorder);
    }

    /// <summary>The list's panel with a magnifier, and a line under the text that lights up while the player types.</summary>
    public void DrawInput(Vector2 min, Vector2 max, bool isFocused)
    {
        DrawPanel(min, max);

        var glass = new Vector2(min.X + GlassLeft * Scale, (min.Y + max.Y - GlassSize * Scale) / 2);
        if (!TryDraw(Glass, glass, glass + new Vector2(GlassSize * Scale)))
            Glyph(FontAwesomeIcon.Search, glass, GlassSize * SmallTextShare * Scale, Note);

        var colour = isFocused ? InputLineFocused : InputLine;
        var bottom = max.Y - LineBottom * Scale;
        var top = bottom - LineThickness * Scale;
        var (left, right) = (min.X + LineInset * Scale, max.X - LineInset * Scale);
        var fade = (right - left) * LineFade;
        var draw = ImGui.GetWindowDrawList();
        draw.AddRectFilledMultiColor(new(left, top), new(left + fade, bottom), InputLineEnd, colour, colour, InputLineEnd);
        draw.AddRectFilled(new(left + fade, top), new(right - fade, bottom), colour);
        draw.AddRectFilledMultiColor(new(right - fade, top), new(right, bottom), colour, InputLineEnd, InputLineEnd, colour);
    }

    /// <summary>Shows that the magnifier can be grabbed.</summary>
    public void DrawHandleHover(Vector2 min, Vector2 max)
    {
        var centre = new Vector2(min.X + (GlassLeft + GlassSize / 2) * Scale, (min.Y + max.Y) / 2);
        var half = new Vector2((GlassSize / 2 + HandlePadding) * Scale);
        ImGui.GetWindowDrawList().AddRectFilled(centre - half, centre + half, LinkHover, HandlePadding * Scale);
    }

    /// <summary>A block to drag, like those of the client's own HUD layout, as large as a panel there looks.</summary>
    public void DrawBlock(Vector2 min, Vector2 max)
    {
        // The panel's texture fades out before its edge.
        min += new Vector2(PanelMargin * Scale);
        max -= new Vector2(PanelMargin * Scale);
        if (!TryDraw(Block, min, max)) DrawFlat(min, max, White);
    }

    /// <summary>Draws a button, true when it is clicked.</summary>
    /// <param name="end">The middle of its right side, moved to where the next button to the left ends.</param>
    public bool Button(string id, string label, ref Vector2 end)
    {
        var textSize = ImGui.CalcTextSize(label);
        var size = new Vector2(textSize.X + 2 * ButtonPadding * Scale, ButtonHeight * Scale);
        var min = end - new Vector2(size.X, size.Y / 2);
        var max = min + size;
        end.X = min.X - ButtonGap * Scale;

        ImGui.SetCursorScreenPos(min);
        var isClicked = ImGui.InvisibleButton(id, size);
        if (!TryDraw(ButtonFace, min, max)) DrawFlat(min, max, FlatBorder);
        if (ImGui.IsItemHovered()) ImGui.GetWindowDrawList().AddRectFilled(min, max, LinkHover, size.Y / 2);
        Text(label, min + (size - textSize) / 2, ImGui.GetFontSize(), ClickableColour());
        return isClicked;
    }

    /// <summary>The text colour of the last item, which is clickable. Shows the hand while the pointer is on it.</summary>
    public static uint ClickableColour()
    {
        if (!ImGui.IsItemHovered()) return Name;

        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        return White;
    }

    public void DrawCheckbox(Vector2 min, bool isChecked)
    {
        var max = min + new Vector2(CheckboxSize * Scale);
        if (TryDraw(isChecked ? Checked : Unchecked, min, max)) return;

        DrawFlat(min, max, FlatBorder);
        var inset = new Vector2(CheckboxSize / 4 * Scale);
        if (isChecked) ImGui.GetWindowDrawList().AddRectFilled(min + inset, max - inset, FlatCheck);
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
