using System;
using CentralSearchBar.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace CentralSearchBar.Windows;

/// <summary>The settings, as a plain Dalamud window: the hotkey, and the way to the placing.</summary>
internal sealed class SettingsWindow(
    HotkeyCapture capture, PlacementEditor placementEditor, Func<Hotkey> hotkey, Func<Hotkey, string> describe)
    : Window("中央搜尋列設定###CentralSearchBarSettings", ImGuiWindowFlags.AlwaysAutoResize)
{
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

        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted("快捷鍵");
        ImGui.SameLine();
        var shown = isCapturing && capture.Chosen is null ? "請按鍵…" : describe(capture.Chosen ?? hotkey());
        if (ImGui.Button($"{shown}###hotkey"))
        {
            if (isCapturing) capture.Cancel();
            else capture.Start();
        }

        ImGui.TextDisabled(isCapturing
                               ? "按下新的組合，Esc 取消。\n要包含 Ctrl 或 Alt，或使用 F1～F12。"
                               : "點按鈕更改。");

        ImGui.Separator();
        if (ImGui.Button("調整搜尋框與清單的位置"))
        {
            capture.Cancel();
            placementEditor.Start();
        }
    }
}
