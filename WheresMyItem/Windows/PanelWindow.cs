using System.Numerics;
using WheresMyItem.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace WheresMyItem.Windows;

/// <summary>A window with nothing of ImGui's own look, held at a given place on the game's screen.</summary>
internal static class PanelWindow
{
    private const ImGuiWindowFlags Bare =
        ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoMove
        | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoDocking
        | ImGuiWindowFlags.NoFocusOnAppearing;

    /// <summary>True while the pointer is over the current window or its children, even if a text field is active.</summary>
    public static bool IsHovered =>
        ImGui.IsWindowHovered(ImGuiHoveredFlags.RootAndChildWindows | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);

    /// <summary>Like <c>ImGui.Begin</c>, which <c>ImGui.End</c> must follow whatever it returns.</summary>
    public static bool Begin(string id, Frame frame, ImGuiWindowFlags flags = ImGuiWindowFlags.None)
    {
        var viewport = ImGui.GetMainViewport();
        ImGui.SetNextWindowViewport(viewport.ID);
        ImGui.SetNextWindowPos(viewport.Pos + frame.Position);
        ImGui.SetNextWindowSize(frame.Size);
        using var style = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, Vector2.Zero)
                                .Push(ImGuiStyleVar.WindowBorderSize, 0f)
                                .Push(ImGuiStyleVar.WindowMinSize, Vector2.One);
        return ImGui.Begin(id, Bare | flags);
    }
}
