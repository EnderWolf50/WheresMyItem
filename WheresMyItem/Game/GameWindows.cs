using System;
using System.Linq;
using System.Numerics;
using WheresMyItem.Core;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace WheresMyItem.Game;

/// <summary>The windows the search goes with, as the game has them right now.</summary>
internal sealed unsafe class GameWindows(IGameGui gameGui)
{
    /// <summary>A retainer's own menu and his sales. Other characters use the same menu window, so it only counts at the bell.</summary>
    private static readonly string[] BellMenus = ["SelectString", "RetainerSellList"];

    private static readonly string[] Names =
        [.. WindowLayout.All.Select(window => window.Addon), WindowLayout.RetainerList, .. WindowLayout.Shops, .. BellMenus];

    /// <summary>The windows on screen and where they are, in pixels.</summary>
    /// <param name="atBell">The player is using a summoning bell.</param>
    public OpenWindow[] Shown(bool atBell) =>
        [.. Names.Where(name => (atBell || !BellMenus.Contains(name)) && IsShown(name)).Select(name => new OpenWindow(name, FrameOf(name), Find(name) != null))];

    /// <summary>The one of those windows the game has focused, itself or one of its grids, or null.</summary>
    public string? Focused()
    {
        var manager = RaptureAtkUnitManager.Instance();
        var focused = manager == null ? null : manager->FocusedAddon;
        if (focused == null) return null;

        foreach (var name in Names)
            if (Address(name) == focused) return name;

        foreach (var window in WindowLayout.All)
        {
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
        WindowLayout.CompanyChest => SelectedTabOf(addon),
        _ => throw new ArgumentOutOfRangeException(nameof(window), window, "No TabIndex is known for this window."),
    };

    /// <summary>The tab's button, or null when the window does not have it.</summary>
    public static AtkResNode* TabNodeOf(AtkUnitBase* addon, TabNode tab)
    {
        if (tab.IsNodeId) return addon->GetNodeById((uint)tab.NodeIndex);

        return tab.NodeIndex < addon->UldManager.NodeListCount ? addon->UldManager.NodeList[tab.NodeIndex] : null;
    }

    /// <summary>The page the company chest shows, or -1 for the crystals or none.</summary>
    private static int SelectedTabOf(AtkUnitBase* addon)
    {
        var tabs = WindowLayout.All.Single(window => window.Addon == WindowLayout.CompanyChest).Tabs;
        for (var i = 0; i < tabs.Length; i++)
        {
            var button = (AtkComponentRadioButton*)addon->GetComponentByNodeId((uint)tabs[i].NodeIndex);
            if (button != null && button->IsSelected) return i;
        }

        return -1;
    }

    private Frame FrameOf(string name)
    {
        var addon = Address(name);
        var root = addon->RootNode;
        var size = root == null ? Vector2.Zero : new Vector2(root->Width, root->Height) * addon->Scale;
        return new(new(addon->X, addon->Y), size);
    }

    private AtkUnitBase* Address(string name) => (AtkUnitBase*)gameGui.GetAddonByName(name).Address;
}
