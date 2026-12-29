using System;
using System.Numerics;
using WheresMyItem.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace WheresMyItem.Windows;

/// <summary>The search box, with the result list beside it. The box is moved by its magnifier.</summary>
internal sealed class SearchWindow(
    SearchSession session, SearchPlacement placement, ShownWindows windows, ResultList results, Look look,
    Action savePlacement)
{
    private const int MaxTextBytes = 200;

    /// <summary>The room between the handle and the text, at scale 1.</summary>
    private const float TextPadding = 4;

    /// <summary>How long the field may take to get the focus it was given, in frames.</summary>
    private const int FocusDelay = 3;

    private bool focusRequested;
    private bool releaseRequested;
    private int framesToFocus;
    private bool selectAll;
    private bool isBoxHovered;
    private bool isTyping;
    private BoxState drawn;
    private Vector2 grabbedAt;
    private bool wasTyping;
    private bool hasMoved;

    private static float Scale => ImGuiHelpers.GlobalScale;

    /// <summary>Whether the pointer was over the box or the list when they were last drawn.</summary>
    public bool IsHovered => isBoxHovered || results.IsHovered;

    /// <summary>Puts the cursor in the box with the whole text selected.</summary>
    public void FocusInput()
    {
        focusRequested = selectAll = true;
        releaseRequested = false;
    }

    /// <summary>Shows the box without taking the keyboard. The first click in it selects the whole text.</summary>
    public void ShowUnfocused()
    {
        focusRequested = false;
        selectAll = true;
    }

    /// <summary>Takes the cursor out of the box, so that the keys go to the game again. The search stays.</summary>
    public void ReleaseInput()
    {
        focusRequested = false;
        releaseRequested = true;
    }

    /// <summary>The box as drawn since the last call. Hidden when it was not, so a cutscene never leaves it "focused".</summary>
    public BoxState TakeBoxState()
    {
        var state = drawn;
        drawn = BoxState.Hidden;
        return state;
    }

    public void Draw()
    {
        if (!session.IsOpen)
        {
            SaveMove();
            return;
        }

        // While the field is still about to take the focus there is nothing to release yet.
        if (releaseRequested && isTyping) ImGui.SetWindowFocus((string?)null);
        if (isTyping || framesToFocus == 0) releaseRequested = false;

        var layout = SearchLayout.Of(placement, windows);
        var width = SearchLayout.Width * Scale;
        if (focusRequested) ImGui.SetNextWindowFocus();
        results.Draw(layout.List.Fit(new(width, results.Height(width, layout.List.MaxHeight))));

        if (focusRequested) ImGui.SetNextWindowFocus();
        DrawBox(layout);
    }

    private void DrawBox(SearchLayout layout)
    {
        var box = layout.Box;
        if (PanelWindow.Begin("###WheresMyItem", box))
        {
            isBoxHovered = PanelWindow.IsHovered;
            var position = ImGui.GetWindowPos();
            look.DrawInput(position, position + box.Size, isTyping);
            DrawHandle(position, layout);
            DrawInput(position, box.Size);
        }

        ImGui.End();
    }

    /// <summary>The magnifier: dragging it moves the box, and a click on it enters the field like one anywhere else.</summary>
    private void DrawHandle(Vector2 position, SearchLayout layout)
    {
        var box = layout.Box;
        var size = new Vector2((Look.InputTextInset - TextPadding) * Scale, box.Size.Y);
        ImGui.SetCursorScreenPos(position);
        ImGui.InvisibleButton("##handle", size);

        var mouse = ImGui.GetMousePos();
        if (ImGui.IsItemActivated())
        {
            grabbedAt = mouse - position;
            wasTyping = isTyping;
        }

        if (ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left))
        {
            hasMoved = true;
            var moved = box with { Position = mouse - grabbedAt - ImGui.GetMainViewport().Pos };
            layout.Drop(moved, placement);
        }

        if (ImGui.IsItemHovered() || ImGui.IsItemActive())
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
            look.DrawHandleHover(position, position + size);
        }

        if (!ImGui.IsItemDeactivated()) return;

        // Pressing the handle took the keyboard from the field.
        focusRequested = wasTyping || !hasMoved;
        SaveMove();
    }

    private void SaveMove()
    {
        if (!hasMoved) return;

        hasMoved = false;
        savePlacement();
    }

    private void DrawInput(Vector2 position, Vector2 size)
    {
        var inset = new Vector2((Look.InputTextInset - TextPadding) * Scale, 0);
        ImGui.SetCursorScreenPos(position + inset);
        ImGui.SetNextItemWidth(size.X - inset.X);

        // The padding makes the field as high as the box, so a click anywhere beside the handle enters it.
        var padding = new Vector2(TextPadding * Scale, (size.Y - ImGui.GetFontSize()) / 2);
        using var style = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, padding).Push(ImGuiStyleVar.FrameBorderSize, 0f);
        using var colour = ImRaii.PushColor(ImGuiCol.FrameBg, 0u)
                                 .Push(ImGuiCol.FrameBgHovered, 0u)
                                 .Push(ImGuiCol.FrameBgActive, 0u)
                                 .Push(ImGuiCol.Text, Look.White)
                                 .Push(ImGuiCol.TextDisabled, Look.Note);

        framesToFocus = focusRequested ? FocusDelay : Math.Max(framesToFocus - 1, 0);
        if (focusRequested) ImGui.SetKeyboardFocusHere();
        focusRequested = false;

        var text = session.Text;
        var flags = selectAll ? ImGuiInputTextFlags.AutoSelectAll : ImGuiInputTextFlags.None;
        var isEdited = ImGui.InputTextWithHint("##text", "搜尋道具名稱", ref text, MaxTextBytes, flags);
        isTyping = ImGui.IsItemActive();
        drawn = isTyping ? BoxState.Focused : BoxState.Unfocused;

        // The field takes the focus a frame or more after it was asked for. A click must not select the text later on.
        if (isTyping) selectAll = false;

        // On Escape the field hands back the text it had when it was entered, which is not what the player typed last.
        if (ImGui.IsItemDeactivated() && ImGui.IsKeyPressed(ImGuiKey.Escape))
        {
            session.Close();
            drawn = BoxState.Hidden;
        }
        else if (isEdited)
        {
            session.Enter(text);
        }
    }
}
