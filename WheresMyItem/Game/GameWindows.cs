using System;
using System.Linq;
using System.Numerics;
using WheresMyItem.Core;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace WheresMyItem.Game;

/// <summary>The windows of <see cref="WindowLayout"/> as the game has them right now.</summary>
internal sealed unsafe class GameWindows(IGameGui gameGui)
{
    /// <summary>The windows on screen and where they are, in pixels.</summary>
    public (string Name, Frame Frame)[] Shown() =>
        [.. WindowLayout.All.Where(window => IsShown(window.Addon)).Select(window => (window.Addon, FrameOf(window.Addon)))];

    /// <summary>The one of those windows the game has focused, itself or one of its grids, or null.</summary>
    public string? Focused()
    {
        var manager = RaptureAtkUnitManager.Instance();
        var focused = manager == null ? null : manager->FocusedAddon;
        if (focused == null) return null;

        foreach (var window in WindowLayout.All)
        {
            if (Address(window.Addon) == focused) return window.Addon;

            foreach (var grid in window.GridAddons)
                if (IsShown(window.Addon) && Address(grid) == focused) return window.Addon;
        }

        return null;
    }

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

    private Frame FrameOf(string name)
    {
        var addon = Address(name);
        var root = addon->RootNode;
        var size = root == null ? Vector2.Zero : new Vector2(root->Width, root->Height) * addon->Scale;
        return new(new(addon->X, addon->Y), size);
    }

    private AtkUnitBase* Address(string name) => (AtkUnitBase*)gameGui.GetAddonByName(name).Address;
}
