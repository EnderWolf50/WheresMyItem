using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;

namespace CentralSearchBar.Game;

/// <summary>The textures the game draws its own windows with, at twice their size on screen.</summary>
internal sealed class UiTextures(ITextureProvider textures)
{
    /// <summary>False while the game's file is still loading, or when it cannot be read.</summary>
    public bool TryGet(string name, out ImTextureID texture)
    {
        var isLoaded = textures.GetFromGame($"ui/uld/{name}_hr1.tex").TryGetWrap(out var wrap, out _);
        texture = isLoaded ? wrap!.Handle : default;
        return isLoaded;
    }
}
