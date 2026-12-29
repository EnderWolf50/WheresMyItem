using System;
using System.Numerics;
using CentralSearchBar.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;

namespace CentralSearchBar.Windows;

/// <summary>The settings, as a plain Dalamud window: the hotkey, and the way to the placing.</summary>
internal sealed class SettingsWindow : Window
{
    // Sizes at scale 1.
    private const float LabelWidth = 80;
    private const float ButtonWidth = 200;

    private readonly HotkeyCapture capture;
    private readonly PlacementEditor placementEditor;
    private readonly Func<Hotkey> hotkey;
    private readonly Func<Hotkey, string> describe;

    public SettingsWindow(
        HotkeyCapture capture, PlacementEditor placementEditor, Func<Hotkey> hotkey, Func<Hotkey, string> describe)
        : base("中央搜尋列設定###CentralSearchBarSettings")
    {
        this.capture = capture;
        this.placementEditor = placementEditor;
        this.hotkey = hotkey;
        this.describe = describe;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new(400, 240), MaximumSize = new(float.MaxValue) };
    }

    public void Open()
    {
        IsOpen = true;
        BringToFront();
    }

    public override void OnClose() => capture.Cancel();

    public override void Draw()
    {
        var isCapturing = capture.IsOn;

        // Escape then cancels the choice and must not also close the window.
        RespectCloseHotkey = !isCapturing;

        var shown = isCapturing && capture.Chosen is null ? "請按鍵（Esc 取消）" : describe(capture.Chosen ?? hotkey());
        if (DrawRow("快捷鍵", $"{shown}###hotkey"))
        {
            if (isCapturing) capture.Cancel();
            else capture.Start();
        }

        if (!isCapturing && ImGui.IsItemHovered()) ImGui.SetTooltip("需包含 Ctrl 或 Alt，或使用 F1～F12");

        if (DrawRow("位置", "調整"))
        {
            capture.Cancel();
            placementEditor.Start();
        }
    }

    private static bool DrawRow(string label, string button)
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(label);
        ImGui.SameLine(LabelWidth * ImGuiHelpers.GlobalScale);
        return ImGui.Button(button, new Vector2(ButtonWidth * ImGuiHelpers.GlobalScale, 0));
    }
}
