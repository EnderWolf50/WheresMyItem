using System;
using System.Collections.Generic;
using WheresMyItem.Core;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.Interop;

namespace WheresMyItem.Game;

/// <summary>Dims the slots that do not match in every open bag window, and the tabs and retainers without a match.</summary>
internal sealed unsafe class WindowHighlighter(GameWindows windows)
{
    private static readonly Rgb Dimmed = Rgb.Grey(20), DimmedTab = Rgb.Grey(40);

    private const uint RetainerRowsNodeId = 27;

    /// <summary>The item in a gear slot of the character window. The slot's other nodes are its condition gauge.</summary>
    private const uint GearItemNodeId = 5;

    private readonly NodeTint tint = new();

    /// <summary>
    /// Repaints every window, or gives them their own colours back when there is no search. Runs every frame, because
    /// the game and InventorySearchBar reset these colours on their own.
    /// </summary>
    public void Update(ItemMatches? matches, IReadOnlySet<ulong> retainersWithout)
    {
        if (matches is not null)
        {
            PaintAll(matches);
            PaintRetainers(retainersWithout);
        }
        else if (!tint.IsEmpty) Restore();
    }

    private void Restore()
    {
        try
        {
            PaintAll(null);
            PaintRetainers(null);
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
            var addon = windows.Find(window.Addon);
            if (addon == null) continue;

            var shown = addon->IsVisible ? matches : null;
            PaintSlots(window, GameWindows.TabIndexOf(window.Addon, addon), shown);
            PaintEquipment(window, addon, shown);
            PaintTabs(window, addon, shown);
        }
    }

    private void PaintSlots(WindowLayout window, int tabIndex, ItemMatches? matches)
    {
        foreach (var gridName in window.GridAddons)
        {
            var grid = windows.Find(gridName);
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
                          && !IsMatch(SortedContainers.ItemAt(sorter, displayIndex), matches!);
                tint.Set(node, dim ? Dimmed : null);
            }
        }
    }

    private void PaintEquipment(WindowLayout window, AtkUnitBase* addon, ItemMatches? matches)
    {
        foreach (var (nodeId, slot) in window.Equipment)
        {
            var gear = addon->GetComponentByNodeId(nodeId);
            var node = gear == null ? null : gear->UldManager.SearchNodeById(GearItemNodeId);
            if (node == null) continue;

            var dim = matches is not null && node->IsVisible() && !IsMatch(SortedContainers.WornItemAt(slot), matches);
            tint.Set(node, dim ? Dimmed : null);
        }
    }

    private void PaintTabs(WindowLayout window, AtkUnitBase* addon, ItemMatches? matches)
    {
        foreach (var tab in window.Tabs)
        {
            if (tab.NodeIndex >= addon->UldManager.NodeListCount) continue;

            var node = addon->UldManager.NodeList[tab.NodeIndex];
            if (node == null) continue;

            tint.Set(node, matches is not null && !HoldsAny(tab.Slots, matches) ? DimmedTab : null);
        }
    }

    /// <summary>Dims these retainers' rows in the summoning bell's list. The rows are reused while it scrolls.</summary>
    private void PaintRetainers(IReadOnlySet<ulong>? dimmed)
    {
        var addon = windows.Find(WindowLayout.RetainerList);
        var list = addon == null ? null : addon->GetComponentListById(RetainerRowsNodeId);
        var retainers = RetainerManager.Instance();
        if (list == null) return;

        // A row that is not in use now may be one we dimmed, and the list would show it again.
        if (dimmed is null)
        {
            for (var i = 0; i < list->UldManager.NodeListCount; i++)
                if (list->UldManager.NodeList[i] != null) tint.Set(list->UldManager.NodeList[i], null);
            return;
        }

        if (list->ItemRendererList == null || retainers == null) return;

        for (var i = 0; i < list->ListLength; i++)
        {
            var row = list->ItemRendererList[i].AtkComponentListItemRenderer;
            if (row == null || row->OwnerNode == null) continue;

            var retainer = row->ListItemIndex < 0 ? null : retainers->GetRetainerBySortedIndex((uint)row->ListItemIndex);
            var dim = addon->IsVisible && retainer != null && dimmed.Contains(retainer->RetainerId);
            tint.Set((AtkResNode*)row->OwnerNode, dim ? DimmedTab : null);
        }
    }

    private static bool HoldsAny(SlotRange range, ItemMatches matches)
    {
        var sorter = SortedContainers.SorterOf(range.Storage);
        for (var i = 0; i < range.Count; i++)
            if (IsMatch(SortedContainers.ItemAt(sorter, range.First + i), matches)) return true;

        return false;
    }

    private static bool IsMatch(InventoryItem* item, ItemMatches matches) =>
        item != null && matches.Contains(item->ItemId);

    private static Span<Pointer<AtkComponentDragDrop>> SlotsOf(string grid, AtkUnitBase* addon) => grid switch
    {
        "InventoryBuddy" or "InventoryBuddy2" => ((AddonInventoryBuddy*)addon)->Slots,
        "ArmouryBoard" => ((AddonArmouryBoard*)addon)->Slots,
        _ => ((AddonInventoryGrid*)addon)->Slots,
    };
}
