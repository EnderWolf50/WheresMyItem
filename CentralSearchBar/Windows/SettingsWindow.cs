using System;
using System.Numerics;
using CentralSearchBar.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace CentralSearchBar.Windows;

/// <summary>The settings, in the middle of the screen: the hotkey, and the way to the placing.</summary>
internal sealed class SettingsWindow(
    HotkeyCapture capture, PlacementEditor placementEditor, Look look, Func<Hotkey> hotkey, Func<Hotkey, string> describe)
{
    private const string CaptureHint = "按下新的組合，Esc 取消。\n要包含 Ctrl 或 Alt，或使用 F1～F12。";

    // Sizes at scale 1.
    private const float Width = 300;
    private const float RowHeight = 34;
    private const float HintHeight = 36;

    private bool isOpen;

    private static float Scale => ImGuiHelpers.GlobalScale;

    public void Open() => isOpen = true;

    public void Draw()
    {
        if (!isOpen) return;

        var isCapturing = capture.IsOn;
        var padding = new Vector2(Look.PanelPaddingX, Look.PanelPaddingY) * Scale;
        var height = 4 * RowHeight + Look.RuleHeight + (isCapturing ? HintHeight : 0);
        var size = new Vector2(Width * Scale, height * Scale + 2 * padding.Y);
        if (PanelWindow.Begin("###CentralSearchBarSettings", new((SearchLayout.Screen - size) / 2, size)))
        {
            var min = ImGui.GetWindowPos();
            look.DrawPanel(min, min + size);

            var row = min + padding;
            var width = size.X - 2 * padding.X;
            DrawRow(ref row, "中央搜尋列設定");
            look.DrawRule(row, width);
            row.Y += Look.RuleHeight * Scale;

            var end = DrawRow(ref row, "快捷鍵", width);
            var shown = isCapturing && capture.Chosen is null ? "請按鍵…" : describe(capture.Chosen ?? hotkey());
            if (look.Button("hotkey", shown, ref end))
            {
                if (isCapturing) capture.Cancel();
                else capture.Start();
            }

            if (isCapturing)
            {
                Look.Text(CaptureHint, row, Look.SmallText, Look.Note);
                row.Y += HintHeight * Scale;
            }

            end = DrawRow(ref row, "搜尋框與清單的位置", width);
            if (look.Button("place", "調整", ref end))
            {
                capture.Cancel();
                placementEditor.Start();
            }

            end = DrawRow(ref row, string.Empty, width);
            if (look.Button("close", "關閉", ref end))
            {
                capture.Cancel();
                isOpen = false;
            }
        }

        ImGui.End();
    }

    /// <summary>Draws a row's label and moves on to the next row. Returns where the row's button ends.</summary>
    private static Vector2 DrawRow(ref Vector2 row, string label, float width = 0)
    {
        var middle = row.Y + RowHeight / 2 * Scale;
        Look.Text(label, new(row.X, middle - ImGui.GetFontSize() / 2), ImGui.GetFontSize(), Look.Name);
        var end = new Vector2(row.X + width, middle);
        row.Y += RowHeight * Scale;
        return end;
    }
}
