using System;
using System.Numerics;
using WheresMyItem.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;

namespace WheresMyItem.Windows;

/// <summary>The settings, as a plain Dalamud window: the hotkey, when it works, and the way to the placing.</summary>
internal sealed class SettingsWindow : Window
{
    /// <summary>At scale 1.</summary>
    private const float LabelWidth = 64;

    private readonly HotkeyCapture capture;
    private readonly PlacementEditor placementEditor;
    private readonly Configuration config;
    private readonly Action save;
    private readonly Func<Hotkey, string> describe;

    public SettingsWindow(
        HotkeyCapture capture, PlacementEditor placementEditor, Configuration config, Action save,
        Func<Hotkey, string> describe)
        : base("Where's My Item 設定###WheresMyItemConfig")
    {
        this.capture = capture;
        this.placementEditor = placementEditor;
        this.config = config;
        this.save = save;
        this.describe = describe;
        Size = new Vector2(310, 230);
        SizeCondition = ImGuiCond.FirstUseEver;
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

        var shown = isCapturing && capture.Chosen is null ? "請輸入" : describe(capture.Chosen ?? config.Hotkey);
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

        if (ImGui.Checkbox("只在可搜尋的視窗開啟時啟用", ref config.OnlyWithWindows)) save();

        var attaches = config.Placement.AttachesToWindows;
        if (ImGui.Checkbox("吸附在視窗上", ref attaches))
        {
            config.Placement.AttachesToWindows = attaches;
            save();
        }

        if (ImGui.Checkbox("開啟商店時自動開啟", ref config.OpensWithShops)) save();
        if (ImGui.Checkbox("開啟介面時自動開啟", ref config.OpensWithStorages)) save();
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("背包、兵裝庫、鞍囊、僱員、角色與公會儲物櫃");
    }

    private static bool DrawRow(string label, string button)
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(label);
        ImGui.SameLine(LabelWidth * ImGuiHelpers.GlobalScale);
        return ImGui.Button(button);
    }
}
