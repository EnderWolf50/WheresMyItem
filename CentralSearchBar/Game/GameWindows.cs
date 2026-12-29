using System;
using System.Linq;
using CentralSearchBar.Core;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace CentralSearchBar.Game;

/// <summary>The windows of <see cref="WindowLayout"/> as the game has them right now.</summary>
internal sealed unsafe class GameWindows(IGameGui gameGui)
{
    public bool AnyShown => WindowLayout.All.Any(window => IsShown(window.Addon));

    /// <summary>Whether the window is on screen, which it can be some frames before its nodes are loaded.</summary>
    public bool IsShown(string name)
    {
        var addon = Address(name);
        return addon != null && addon->IsVisible;
    }

    /// <summary>The addon, or null while it does not exist or is still loading its nodes.</summary>
    public AtkUnitBase* Find(string name)
    {
        var addon = Address(name);
        return addon != null && addon->IsReady ? addon : null;
    }

    public static int TabIndexOf(string window, AtkUnitBase* addon) => window switch
    {
        "Inventory" => ((AddonInventory*)addon)->TabIndex,
        "InventoryLarge" => ((AddonInventoryLarge*)addon)->TabIndex,
        "InventoryExpansion" => ((AddonInventoryExpansion*)addon)->TabIndex,
        "InventoryBuddy" or "InventoryBuddy2" => ((AddonInventoryBuddy*)addon)->TabIndex,
        "InventoryRetainer" => ((AddonInventoryRetainer*)addon)->TabIndex,
        "InventoryRetainerLarge" => ((AddonInventoryRetainerLarge*)addon)->TabIndex,
        "ArmouryBoard" => ((AddonArmouryBoard*)addon)->TabIndex,
        "Character" => ((AddonCharacter*)addon)->TabIndex,
        _ => throw new ArgumentOutOfRangeException(nameof(window), window, "No TabIndex is known for this window."),
    };

    private AtkUnitBase* Address(string name) => (AtkUnitBase*)gameGui.GetAddonByName(name).Address;
}
