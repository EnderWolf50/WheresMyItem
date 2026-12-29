using System;
using System.IO;
using System.Linq;
using CentralSearchBar.Core;
using Dalamud.Plugin;

namespace CentralSearchBar.Game;

/// <summary>Other plugins that colour the same slots.</summary>
internal sealed class ConflictingPlugins(IDalamudPluginInterface pluginInterface)
{
    public string? FindNotice()
    {
        string?[] names =
        [
            IsLoaded("InventorySearchBar") ? "Inventory Search Bar" : null,
            IsLoaded("VanillaPlus") && VanillaPlusConfig.EnablesSearchBar(ReadVanillaPlusConfig()) ? "VanillaPlus 的搜尋列" : null,
        ];
        var active = string.Join("、", names.Where(name => name is not null));

        return active.Length == 0 ? null : $"{active}也會改變格子的顏色，建議只留一個。";
    }

    private bool IsLoaded(string internalName) =>
        pluginInterface.InstalledPlugins.Any(plugin => plugin.IsLoaded && plugin.InternalName == internalName);

    private string ReadVanillaPlusConfig()
    {
        var configs = pluginInterface.ConfigDirectory.Parent!.FullName;
        try
        {
            return File.ReadAllText(Path.Combine(configs, "VanillaPlus", "Configs", "system.config.json"));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }
}
