using System;
using System.Collections.Generic;
using System.Linq;
using WheresMyItem.Core;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.Interop;
using Lumina.Text.ReadOnly;

namespace WheresMyItem.Game;

/// <summary>Dims what does not match in every open window: slots, shop rows, and the tabs and retainers without a match.</summary>
internal sealed unsafe class WindowHighlighter(GameWindows windows, ItemNames names, IPluginLog log)
{
    private static readonly Rgb Dimmed = Rgb.Grey(20), DimmedTab = Rgb.Grey(40);

    /// <summary>The opacity of a shop row that does not match, of 255.</summary>
    private const byte FadedRow = 77;

    private const uint RetainerRowsNodeId = 27;

    /// <summary>The item in a gear slot of the character window. The slot's other nodes are its condition gauge.</summary>
    private const uint GearItemNodeId = 5;

    private readonly NodeTint tint = new();
    private readonly HashSet<string> reportedShops = [];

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
            PaintShops(matches);
        }
        else if (!tint.IsEmpty) Restore();
    }

    private void Restore()
    {
        try
        {
            PaintAll(null);
            PaintRetainers(null);
            PaintShops(null);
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
            if (range is { } known && !SortedContainers.IsKnown(known)) range = null;
            var sorter = range is { } shown ? SortedContainers.SorterOf(shown.Storage) : null;

            var slots = SlotsOf(gridName, grid);
            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i].Value;
                if (slot == null || slot->OwnerNode == null) continue;

                var node = (AtkResNode*)slot->OwnerNode;
                var dim = range?.DisplayIndex(i) is { } displayIndex
                          && node->IsVisible()
                          && !IsMatch(SortedContainers.ItemAt(range.Value.Storage, sorter, displayIndex), matches!);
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
            var node = GameWindows.TabNodeOf(addon, tab);
            if (node == null) continue;

            var dim = matches is not null && SortedContainers.IsKnown(tab.Slots) && !HoldsAny(tab.Slots, matches);
            tint.Set(node, dim ? DimmedTab : null);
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
            foreach (var node in NodesOf(&list->UldManager)) tint.Set(node.Value, null);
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

    /// <summary>Dims the rows that sell something else. A row whose item cannot be told keeps its colour.</summary>
    private void PaintShops(ItemMatches? matches)
    {
        foreach (var shop in WindowLayout.Shops)
        {
            var addon = windows.Find(shop);
            if (addon == null) continue;

            var shown = addon->IsVisible ? matches : null;
            foreach (var node in NodesOf(&addon->UldManager))
            {
                var list = ComponentOf(node.Value, ComponentType.List, ComponentType.TreeList);
                if (list != null) PaintShopRows(shop, list, shown);
            }
        }
    }

    /// <summary>The list has a row for each line on screen and gives it another item while it scrolls.</summary>
    private void PaintShopRows(string shop, AtkComponentBase* list, ItemMatches? matches)
    {
        var texts = new List<string>();
        var named = 0;
        foreach (var node in NodesOf(&list->UldManager))
        {
            var row = ComponentOf(node.Value, ComponentType.ListItemRenderer);
            if (row == null) continue;

            var dim = false;
            if (matches is not null && node.Value->IsVisible())
            {
                var rowTexts = TextsIn(row);
                var items = names.FindIn(rowTexts);
                dim = items.Count > 0 && !items.Any(matches.Contains);
                texts.AddRange(rowTexts);
                if (items.Count > 0) named++;
            }

            tint.Fade(node.Value, dim ? FadedRow : null);
        }

        if (texts.Count > 0 && reportedShops.Add(shop))
            log.Information("{Shop}: {Named} rows name an item; texts: {Texts}", shop, named, string.Join(" | ", texts.Take(12)));
    }

    private static string[] TextsIn(AtkComponentBase* row)
    {
        var texts = new List<string>();
        foreach (var node in NodesOf(&row->UldManager))
            if (node.Value->Type == NodeType.Text && node.Value->IsVisible())
                texts.Add(new ReadOnlySeStringSpan(((AtkTextNode*)node.Value)->NodeText.AsSpan()).ExtractText());

        return [.. texts.Where(text => text.Length > 0)];
    }

    private static Pointer<AtkResNode>[] NodesOf(AtkUldManager* manager)
    {
        if (manager->NodeList == null) return [];

        var nodes = new List<Pointer<AtkResNode>>(manager->NodeListCount);
        for (var i = 0; i < manager->NodeListCount; i++)
            if (manager->NodeList[i] != null) nodes.Add(manager->NodeList[i]);

        return [.. nodes];
    }

    /// <summary>The node's component when it is one of these kinds, or null.</summary>
    private static AtkComponentBase* ComponentOf(AtkResNode* node, params ComponentType[] kinds)
    {
        if ((ushort)node->Type < 1000) return null;

        var component = ((AtkComponentNode*)node)->Component;
        var info = component == null ? null : (AtkUldComponentInfo*)component->UldManager.Objects;
        return info != null && kinds.Contains(info->ComponentType) ? component : null;
    }

    private static bool HoldsAny(SlotRange range, ItemMatches matches)
    {
        var sorter = SortedContainers.SorterOf(range.Storage);
        for (var i = 0; i < range.Count; i++)
            if (IsMatch(SortedContainers.ItemAt(range.Storage, sorter, range.First + i), matches)) return true;

        return false;
    }

    private static bool IsMatch(InventoryItem* item, ItemMatches matches) =>
        item != null && matches.Contains(item->ItemId);

    private static Span<Pointer<AtkComponentDragDrop>> SlotsOf(string grid, AtkUnitBase* addon) => grid switch
    {
        "InventoryBuddy" or "InventoryBuddy2" => ((AddonInventoryBuddy*)addon)->Slots,
        "ArmouryBoard" => ((AddonArmouryBoard*)addon)->Slots,
        WindowLayout.CompanyChest => CompanyChestSlots(addon),
        _ => ((AddonInventoryGrid*)addon)->Slots,
    };

    private static Span<Pointer<AtkComponentDragDrop>> CompanyChestSlots(AtkUnitBase* addon)
    {
        var slots = new Pointer<AtkComponentDragDrop>[StorageContainers.CompanyChestPageSize];
        for (var i = 0; i < slots.Length; i++)
            slots[i] = (AtkComponentDragDrop*)addon->GetComponentByNodeId(WindowLayout.CompanyChestFirstSlotNodeId + (uint)i);

        return slots;
    }
}
