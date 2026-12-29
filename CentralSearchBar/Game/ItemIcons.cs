using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

namespace CentralSearchBar.Game;

internal sealed class ItemIcons(IDataManager data, ITextureProvider textures)
{
    /// <summary>The item's icon for this frame, transparent until the game's texture has loaded.</summary>
    public ImTextureID Of(uint itemId)
    {
        uint iconId = data.GetExcelSheet<Item>().GetRowOrDefault(itemId)?.Icon ?? 0;
        return textures.GetFromGameIcon(iconId).GetWrapOrEmpty().Handle;
    }
}
