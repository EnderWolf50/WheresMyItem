using System.Linq;
using System.Text.Json;

namespace CentralSearchBar.Core;

public static class VanillaPlusConfig
{
    private static readonly string[] SearchBars =
        ["InventorySearchBar", "ArmourySearchBar", "RetainerSearchBar", "SaddlebagSearchBar"];

    /// <summary>Whether VanillaPlus' system.config.json enables one of its search bars. False for a file we cannot read.</summary>
    public static bool EnablesSearchBar(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement is { ValueKind: JsonValueKind.Object } root
                   && root.TryGetProperty("EnabledModifications", out var enabled)
                   && enabled.ValueKind == JsonValueKind.Array
                   && enabled.EnumerateArray().Any(name => name.ValueKind == JsonValueKind.String
                                                           && SearchBars.Contains(name.GetString()));
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
