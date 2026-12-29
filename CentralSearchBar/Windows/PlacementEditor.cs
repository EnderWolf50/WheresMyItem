using System;
using System.Numerics;
using CentralSearchBar.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace CentralSearchBar.Windows;

/// <summary>
/// Shows a block for the box and one for the list, which the player drags where they want them, and the settings beside
/// them.
/// </summary>
internal sealed class PlacementEditor(SearchPlacement placement, Look look, Action save)
{
    private enum Dragged
    {
        Nothing,
        Box,
        List,
    }

    // Sizes at scale 1.
    private const float ListHeight = 156; // a list of three rows
    private const float ToolbarHeight = 32;
    private const float ToolbarGap = 6;
    private const float ToolbarPadding = 4;
    private const float ButtonPadding = 12;
    private const float ButtonGap = 6;
    private const float CheckGap = 6;

    private Dragged dragged;
    private Vector2 grabbedAt;
    private Vector2 lastMouse;
    private bool hasMoved;

    public bool IsOn { get; private set; }

    private static float Scale => ImGuiHelpers.GlobalScale;

    public void Start() => IsOn = true;

    public void Draw()
    {
        var layout = SearchLayout.Of(placement);
        var list = ListFrame(layout);

        var isListHovered = DrawBlock("###CentralSearchBarPlacingList", list, "清單");
        var isBoxHovered = DrawBlock("###CentralSearchBarPlacing", layout.Box, "搜尋框");
        if (isBoxHovered || isListHovered || dragged != Dragged.Nothing) ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
        Drag(layout.Box, isBoxHovered, list, isListHovered);

        DrawToolbar(Placement.PlaceToolbar(
            layout.Box, list, new Vector2(SearchLayout.Width, ToolbarHeight) * Scale, ToolbarGap * Scale, SearchLayout.Screen));
    }

    private static Frame ListFrame(SearchLayout layout) =>
        layout.List.Fit(new(SearchLayout.Width * Scale, Math.Min(ListHeight * Scale, layout.List.MaxHeight)));

    private bool DrawBlock(string id, Frame frame, string label)
    {
        var isHovered = false;
        if (PanelWindow.Begin(id, frame, ImGuiWindowFlags.NoFocusOnAppearing))
        {
            isHovered = PanelWindow.IsHovered;
            var min = ImGui.GetWindowPos();
            look.DrawBlock(min, min + frame.Size);
            Look.Text(label, min + (frame.Size - ImGui.CalcTextSize(label)) / 2, ImGui.GetFontSize(), Look.White);
        }

        ImGui.End();
        return isHovered;
    }

    private void Drag(Frame box, bool isBoxHovered, Frame list, bool isListHovered)
    {
        var mouse = ImGui.GetMousePos() - ImGui.GetMainViewport().Pos;
        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left) && (isBoxHovered || isListHovered))
        {
            dragged = isBoxHovered ? Dragged.Box : Dragged.List;
            grabbedAt = mouse - (isBoxHovered ? box : list).Position;
            lastMouse = mouse;
        }

        if (dragged == Dragged.Nothing) return;

        if (!ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            EndDrag();
            return;
        }

        // A press alone moves nothing, or it would already take the list off the box.
        if (mouse == lastMouse) return;

        lastMouse = mouse;
        hasMoved = true;
        var position = mouse - grabbedAt;
        if (dragged == Dragged.Box) placement.Box = Placement.BoxPlaceOf(box with { Position = position }, SearchLayout.Screen);
        else placement.List = Placement.ListPlaceOf(list with { Position = position }, SearchLayout.Screen);
    }

    private void EndDrag()
    {
        dragged = Dragged.Nothing;
        if (!hasMoved) return;

        hasMoved = false;
        save();
    }

    private void DrawToolbar(Frame frame)
    {
        if (PanelWindow.Begin("###CentralSearchBarPlacingTools", frame, ImGuiWindowFlags.NoFocusOnAppearing))
        {
            var min = ImGui.GetWindowPos();
            var end = min + frame.Size;
            look.DrawPanel(min, end);

            if (DrawFollowCheckbox(min + new Vector2(Look.PanelPaddingX * Scale, 0), frame.Size.Y)) ToggleListFollowsBox();

            end.X -= ToolbarPadding * Scale;
            if (DrawButton("完成", ref end, frame.Size.Y)) Finish();
            if (DrawButton("恢復預設", ref end, frame.Size.Y)) RestoreDefault();
        }

        ImGui.End();
    }

    private bool DrawFollowCheckbox(Vector2 position, float height)
    {
        const string label = "清單吸附搜尋框";
        var size = Look.CheckboxSize * Scale;
        var textSize = ImGui.CalcTextSize(label);
        ImGui.SetCursorScreenPos(position);
        var isClicked = ImGui.InvisibleButton(label, new Vector2(size + CheckGap * Scale + textSize.X, height));

        look.DrawCheckbox(position + new Vector2(0, (height - size) / 2), placement.List is null);
        Look.Text(label, position + new Vector2(size + CheckGap * Scale, (height - textSize.Y) / 2), ImGui.GetFontSize(), HoverColour());
        return isClicked;
    }

    /// <summary>Draws a button that ends at a corner, and moves the corner to where the next one ends.</summary>
    private bool DrawButton(string label, ref Vector2 end, float rowHeight)
    {
        var textSize = ImGui.CalcTextSize(label);
        var size = new Vector2(textSize.X + 2 * ButtonPadding * Scale, Look.ButtonHeight * Scale);
        var min = new Vector2(end.X - size.X, end.Y - (rowHeight + size.Y) / 2);
        end.X = min.X - ButtonGap * Scale;

        ImGui.SetCursorScreenPos(min);
        var isClicked = ImGui.InvisibleButton(label, size);
        look.DrawButton(min, min + size, ImGui.IsItemHovered());
        Look.Text(label, min + (size - textSize) / 2, ImGui.GetFontSize(), HoverColour());
        return isClicked;
    }

    private static uint HoverColour()
    {
        if (!ImGui.IsItemHovered()) return Look.Name;

        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        return Look.White;
    }

    /// <summary>Turned off, the list stays where it is now.</summary>
    private void ToggleListFollowsBox()
    {
        placement.List = placement.List is null
                             ? Placement.ListPlaceOf(ListFrame(SearchLayout.Of(placement)), SearchLayout.Screen)
                             : null;
        save();
    }

    private void RestoreDefault()
    {
        placement.Reset();
        save();
    }

    private void Finish()
    {
        EndDrag();
        IsOn = false;
    }
}
