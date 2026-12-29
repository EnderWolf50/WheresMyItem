using System;
using System.Numerics;
using CentralSearchBar.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace CentralSearchBar.Windows;

/// <summary>Shows the box and a sample list for the player to drag where they want them.</summary>
internal sealed class PlacementEditor(SearchPlacement placement, ResultList sample, Look look, Action save)
{
    private enum Dragged
    {
        Nothing,
        Box,
        List,
    }

    private const string BoxLabel = "搜尋框";
    private const string ListLabel = "清單";

    private bool isOn;
    private Dragged dragged;
    private Vector2 grabbedAt;
    private Vector2 lastMouse;
    private bool hasMoved;

    public bool IsOn
    {
        get => isOn;
        set
        {
            isOn = value;
            if (!isOn) EndDrag();
        }
    }

    /// <summary>Whether the list follows the box. Turned off, the list stays where it is now.</summary>
    public bool ListFollowsBox
    {
        get => placement.List is null;
        set
        {
            placement.List = value ? null : Placement.ListPlaceOf(SampleFrame(SearchLayout.Of(placement)), SearchLayout.Screen);
            save();
        }
    }

    public void RestoreDefault()
    {
        placement.Reset();
        save();
    }

    public void Draw()
    {
        var layout = SearchLayout.Of(placement);
        var list = SampleFrame(layout);
        using (ImRaii.Disabled()) sample.Draw(list);

        var isBoxHovered = DrawBox(layout.Box);
        DrawOutline(layout.Box);
        DrawOutline(list);
        DrawListLabel(list, layout.List.GrowsUp);

        if (isBoxHovered || sample.IsHovered || dragged != Dragged.Nothing) ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
        Drag(layout.Box, isBoxHovered, list);
    }

    private Frame SampleFrame(SearchLayout layout)
    {
        var width = SearchLayout.Width * ImGuiHelpers.GlobalScale;
        return layout.List.Fit(new(width, sample.Height(width, layout.List.MaxHeight)));
    }

    private void Drag(Frame box, bool isBoxHovered, Frame list)
    {
        var mouse = ImGui.GetMousePos() - ImGui.GetMainViewport().Pos;
        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left) && (isBoxHovered || sample.IsHovered))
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

    private bool DrawBox(Frame box)
    {
        var isHovered = false;
        if (PanelWindow.Begin("###CentralSearchBarPlacing", box, ImGuiWindowFlags.NoFocusOnAppearing))
        {
            isHovered = PanelWindow.IsHovered;
            var min = ImGui.GetWindowPos();
            look.DrawInput(min, min + box.Size, false);
            Look.Text(BoxLabel, min + (box.Size - ImGui.CalcTextSize(BoxLabel)) / 2, ImGui.GetFontSize(), Look.White);
        }

        ImGui.End();
        return isHovered;
    }

    private static void DrawOutline(Frame frame)
    {
        var min = ImGui.GetMainViewport().Pos + frame.Position;
        var scale = ImGuiHelpers.GlobalScale;
        ImGui.GetForegroundDrawList().AddRect(min, min + frame.Size, Look.Outline, 4 * scale, ImDrawFlags.None, 2 * scale);
    }

    /// <summary>The label sits on the edge the list grows towards, away from a box the list follows.</summary>
    private static void DrawListLabel(Frame list, bool growsUp)
    {
        var padding = new Vector2(8, 2) * ImGuiHelpers.GlobalScale;
        var size = ImGui.CalcTextSize(ListLabel) + 2 * padding;
        var edge = new Vector2(list.Centre.X, growsUp ? list.Position.Y : list.End.Y);
        var min = ImGui.GetMainViewport().Pos + edge - size / 2;
        var draw = ImGui.GetForegroundDrawList();
        draw.AddRectFilled(min, min + size, Look.Outline, size.Y / 2);
        draw.AddText(min + padding, Look.OutlineText, ListLabel);
    }
}
