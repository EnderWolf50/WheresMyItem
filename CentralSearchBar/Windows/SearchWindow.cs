using System.Numerics;
using CentralSearchBar.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace CentralSearchBar.Windows;

/// <summary>The search box, with the result list beside it.</summary>
internal sealed class SearchWindow(SearchSession session, ResultList results, Look look)
{
    // Sizes at scale 1.
    private const float Width = 340;
    private const float Height = 28;
    private const float ListGap = 6;
    private const float BottomMargin = 120;

    private const float MaxListShareOfScreen = 0.4f;
    private const int MaxTextBytes = 200;
    private const string ClearLabel = "清除";

    private bool focusRequested;
    private bool selectAll;
    private bool isBoxHovered;
    private bool isTyping;
    private BoxState drawn;

    private static float Scale => ImGuiHelpers.GlobalScale;

    /// <summary>Whether the pointer was over the box or the list when they were last drawn.</summary>
    public bool IsHovered => isBoxHovered || results.IsHovered;

    /// <summary>Puts the cursor in the box with the whole text selected.</summary>
    public void FocusInput() => focusRequested = selectAll = true;

    /// <summary>The box as drawn since the last call. Hidden when it was not, so a cutscene never leaves it "focused".</summary>
    public BoxState TakeBoxState()
    {
        var state = drawn;
        drawn = BoxState.Hidden;
        return state;
    }

    public void Draw()
    {
        if (!session.IsOpen) return;

        var viewport = ImGui.GetMainViewport();
        var size = new Vector2(Width, Height) * Scale;
        var box = viewport.Pos + new Vector2((viewport.Size.X - size.X) / 2, viewport.Size.Y - BottomMargin * Scale - size.Y);

        var listHeight = results.Height(size.X, viewport.Size.Y * MaxListShareOfScreen);
        if (focusRequested) ImGui.SetNextWindowFocus();
        results.Draw(box - new Vector2(0, ListGap * Scale + listHeight), size with { Y = listHeight });

        if (focusRequested) ImGui.SetNextWindowFocus();
        DrawBox(box, size);
    }

    private void DrawBox(Vector2 position, Vector2 size)
    {
        if (PanelWindow.Begin("###CentralSearchBar", position, size))
        {
            isBoxHovered = PanelWindow.IsHovered;
            look.DrawInput(position, position + size, isTyping);

            var hasText = session.Text.Length > 0;
            var labelSize = ImGui.CalcTextSize(ClearLabel) * Look.SmallTextShare;
            var labelRoom = hasText ? labelSize.X + Look.InputPadding * Scale : 0;
            DrawInput(position, size - new Vector2(labelRoom, 0));

            if (hasText) DrawClearLabel(position + new Vector2(size.X - labelRoom, (size.Y - labelSize.Y) / 2), labelSize);
        }

        ImGui.End();
    }

    private void DrawClearLabel(Vector2 position, Vector2 size)
    {
        ImGui.SetCursorScreenPos(position);
        if (ImGui.InvisibleButton("clear", size))
        {
            session.Enter(string.Empty);
            FocusInput();
        }

        var isHovered = ImGui.IsItemHovered();
        if (isHovered) ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        Look.Text(ClearLabel, position, Look.SmallText, isHovered ? Look.White : Look.Button);
    }

    private void DrawInput(Vector2 position, Vector2 size)
    {
        ImGui.SetCursorScreenPos(position);
        ImGui.SetNextItemWidth(size.X);

        // The padding makes the field as high as the box, so a click anywhere on the box enters it.
        var padding = new Vector2(Look.InputPadding * Scale, (size.Y - ImGui.GetFontSize()) / 2);
        using var style = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, padding).Push(ImGuiStyleVar.FrameBorderSize, 0f);
        using var colour = ImRaii.PushColor(ImGuiCol.FrameBg, 0u)
                                 .Push(ImGuiCol.FrameBgHovered, 0u)
                                 .Push(ImGuiCol.FrameBgActive, 0u)
                                 .Push(ImGuiCol.Text, Look.White)
                                 .Push(ImGuiCol.TextDisabled, Look.Note);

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
