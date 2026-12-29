using System;
using CentralSearchBar.Core;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.Interop;

namespace CentralSearchBar.Game;

/// <summary>Dims the slots that do not match in every open bag window, and lights the tabs that hold a match.</summary>
internal sealed unsafe class WindowHighlighter(IGameGui gameGui)
{
    private static readonly Rgb Dimmed = Rgb.Grey(20), Lit = Rgb.Grey(250);

    private readonly NodeTint tint = new();

    /// <summary>
    /// Repaints every window, or gives them their own colours back when there is no search. Runs every frame, because
    /// the game and InventorySearchBar reset these colours on their own.
    /// </summary>
    public void Update(ItemMatches? matches)
    {
        if (matches is not null) PaintAll(matches);
        else if (!tint.IsEmpty) Restore();
    }

    private void Restore()
    {
        try
        {
            PaintAll(null);
        }
        finally
        {
            tint.Forget();
        }
    }

    private void PaintAll(ItemMatches? matches)
    {
        foreach (var window in WindowLayout.All)
        {
            var addon = FindAddon(window.Addon);
            if (addon == null) continue;

            var shown = addon->IsVisible ? matches : null;
            PaintSlots(window, TabIndexOf(window.Addon, addon), shown);
            PaintTabs(window, addon, shown);
        }
    }

    private void PaintSlots(WindowLayout window, int tabIndex, ItemMatches? matches)
    {
        foreach (var gridName in window.GridAddons)
        {
            var grid = FindAddon(gridName);
            if (grid == null) continue;

            var range = matches is null ? null : window.ShownBy(gridName, tabIndex);
            var sorter = range is { } shown ? SortedContainers.SorterOf(shown.Storage) : null;

            var slots = SlotsOf(gridName, grid);
            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i].Value;
                if (slot == null || slot->OwnerNode == null) continue;

                var node = (AtkResNode*)slot->OwnerNode;
                var dim = range?.DisplayIndex(i) is { } displayIndex
                          && node->IsVisible()
                          && !Holds(sorter, displayIndex, matches!);
                tint.Set(node, dim ? Dimmed : null);
            }
        }
    }

    private void PaintTabs(WindowLayout window, AtkUnitBase* addon, ItemMatches? matches)
    {
        foreach (var tab in window.Tabs)
        {
            if (tab.NodeIndex >= addon->UldManager.NodeListCount) continue;

            var node = addon->UldManager.NodeList[tab.NodeIndex];
            if (node == null) continue;

            tint.Set(node, matches is not null && HoldsAny(tab.Slots, matches) ? Lit : null);
        }
    }

    private static bool HoldsAny(SlotRange range, ItemMatches matches)
    {
        var sorter = SortedContainers.SorterOf(range.Storage);
        for (var i = 0; i < range.Count; i++)
            if (Holds(sorter, range.First + i, matches)) return true;

        return false;
    }

    private static bool Holds(ItemOrderModuleSorter* sorter, int displayIndex, ItemMatches matches)
    {
        var item = SortedContainers.ItemAt(sorter, displayIndex);
        return item != null && matches.Contains(item->ItemId);
    }

    /// <summary>The addon, or null while it does not exist or is still loading its nodes.</summary>
    private AtkUnitBase* FindAddon(string name)
    {
        var addon = (AtkUnitBase*)gameGui.GetAddonByName(name).Address;
        return addon != null && addon->IsReady ? addon : null;
    }

    private static int TabIndexOf(string window, AtkUnitBase* addon) => window switch
    {
        "Inventory" => ((AddonInventory*)addon)->TabIndex,
        "InventoryLarge" => ((AddonInventoryLarge*)addon)->TabIndex,
        "InventoryExpansion" => ((AddonInventoryExpansion*)addon)->TabIndex,
        "InventoryBuddy" or "InventoryBuddy2" => ((AddonInventoryBuddy*)addon)->TabIndex,
        "InventoryRetainer" => ((AddonInventoryRetainer*)addon)->TabIndex,
        "InventoryRetainerLarge" => ((AddonInventoryRetainerLarge*)addon)->TabIndex,
        "ArmouryBoard" => ((AddonArmouryBoard*)addon)->TabIndex,
        _ => throw new ArgumentOutOfRangeException(nameof(window), window, "No TabIndex is known for this window."),
    };

    private static Span<Pointer<AtkComponentDragDrop>> SlotsOf(string grid, AtkUnitBase* addon) => grid switch
    {
        "InventoryBuddy" or "InventoryBuddy2" => ((AddonInventoryBuddy*)addon)->Slots,
        "ArmouryBoard" => ((AddonArmouryBoard*)addon)->Slots,
        _ => ((AddonInventoryGrid*)addon)->Slots,
    };
}
