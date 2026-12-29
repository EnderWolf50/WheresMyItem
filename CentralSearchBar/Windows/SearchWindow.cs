using System.Numerics;
using CentralSearchBar.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace CentralSearchBar.Windows;

internal sealed class SearchWindow(SearchSession session, ResultList results)
{
    // Sizes at scale 1.
    private const float Width = 330;
    private const float ListGap = 6;
    private const float BottomMargin = 120;

    private const float MaxListShareOfScreen = 0.4f;
    private const int MaxTextBytes = 200;

    private const ImGuiWindowFlags Flags =
        ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoMove
        | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoDocking;

    private bool focusRequested;
    private bool selectAll;
    private BoxState drawn;

    /// <summary>Whether the pointer was over the box or the list when they were last drawn.</summary>
    public bool IsHovered { get; private set; }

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

        var scale = ImGuiHelpers.GlobalScale;
        var viewport = ImGui.GetMainViewport();
        var maxListHeight = viewport.Size.Y * MaxListShareOfScreen;
        var width = Width * scale;
        var listHeight = results.Height(width, maxListHeight);
        var barTop = listHeight == 0 ? 0 : listHeight + ListGap * scale;
        var barHeight = ImGui.GetFontSize() + 2 * Look.PaddingY * scale;

        // The size is set from this frame's content rather than left to auto-resize, which lags a frame and makes the bar jump.
        ImGui.SetNextWindowViewport(viewport.ID);
        ImGui.SetNextWindowPos(viewport.Pos + new Vector2(viewport.Size.X / 2, viewport.Size.Y - BottomMargin * scale),
                               ImGuiCond.Always, new Vector2(0.5f, 1));
        ImGui.SetNextWindowSize(new Vector2(width, barTop + barHeight), ImGuiCond.Always);
        if (focusRequested) ImGui.SetNextWindowFocus();

        using var style = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, Vector2.Zero).Push(ImGuiStyleVar.WindowBorderSize, 0f);
        if (ImGui.Begin("###CentralSearchBar", Flags))
        {
            // An active text field would otherwise hide that the pointer is over the list.
            IsHovered = ImGui.IsWindowHovered(ImGuiHoveredFlags.RootAndChildWindows | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);

            var origin = ImGui.GetCursorScreenPos();
            if (listHeight > 0) results.Draw(origin, new Vector2(width, listHeight), maxListHeight);
            DrawBar(origin + new Vector2(0, barTop), new Vector2(width, barHeight));
        }

        ImGui.End();
    }

    private void DrawBar(Vector2 origin, Vector2 size)
    {
        Look.Panel(origin, origin + size, Look.BarBackground, Look.BarBorder);

        var padding = new Vector2(Look.PaddingX, Look.PaddingY) * ImGuiHelpers.GlobalScale;
        var buttonSize = size.Y - 2 * padding.Y;
        var button = origin + new Vector2(size.X - padding.X - buttonSize, padding.Y);

        ImGui.SetCursorScreenPos(origin + padding);
        ImGui.SetNextItemWidth(button.X - origin.X - 2 * padding.X);
        DrawInput();

        ImGui.SetCursorScreenPos(button);
        if (ImGui.InvisibleButton("clear", new Vector2(buttonSize)))
        {
            session.Enter(string.Empty);
            focusRequested = true;
        }

        var iconInset = (buttonSize - Look.IconWidth(FontAwesomeIcon.Times, buttonSize)) / 2;
        Look.Icon(FontAwesomeIcon.Times, button + new Vector2(iconInset, 0), buttonSize,
                  ImGui.IsItemHovered() ? Look.White : Look.DarkGrey);
    }

    private void DrawInput()
    {
        using var style = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, Vector2.Zero).Push(ImGuiStyleVar.FrameBorderSize, 0f);
        using var colour = ImRaii.PushColor(ImGuiCol.FrameBg, 0u)
                                 .Push(ImGuiCol.FrameBgHovered, 0u)
                                 .Push(ImGuiCol.FrameBgActive, 0u)
                                 .Push(ImGuiCol.Text, Look.White)
                                 .Push(ImGuiCol.TextDisabled, Look.DarkGrey);

        if (focusRequested) ImGui.SetKeyboardFocusHere();
        focusRequested = false;

        var text = session.Text;
        var flags = selectAll ? ImGuiInputTextFlags.AutoSelectAll : ImGuiInputTextFlags.None;
        var isEdited = ImGui.InputTextWithHint("##text", "搜尋道具名稱", ref text, MaxTextBytes, flags);
        drawn = ImGui.IsItemActive() ? BoxState.Focused : BoxState.Unfocused;

        // The field takes the focus a frame or more after it was asked for. A click must not select the text later on.
        if (drawn == BoxState.Focused) selectAll = false;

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
