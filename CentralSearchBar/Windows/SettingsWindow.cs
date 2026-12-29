using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace CentralSearchBar.Windows;

internal sealed class SettingsWindow(PlacementEditor editor)
{
    // At scale 1. ImGui fits a window to its content and leaves the title out.
    private const float MinWidth = 220;

    private bool isOpen;

    public void Open() => isOpen = true;

    public void Draw()
    {
        if (!isOpen) return;

        ImGui.SetNextWindowSizeConstraints(new Vector2(MinWidth * ImGuiHelpers.GlobalScale, 0), new Vector2(float.MaxValue));
        if (ImGui.Begin("中央搜尋列設定###CentralSearchBarSettings", ref isOpen, ImGuiWindowFlags.AlwaysAutoResize))
        {
            var isPlacing = editor.IsOn;
            if (ImGui.Checkbox("調整位置", ref isPlacing)) editor.IsOn = isPlacing;

            var follows = editor.ListFollowsBox;
            if (ImGui.Checkbox("清單跟著搜尋框", ref follows)) editor.ListFollowsBox = follows;

            if (ImGui.Button("恢復預設位置")) editor.RestoreDefault();
        }

        ImGui.End();
        if (!isOpen) editor.IsOn = false;
    }
}
