using System.Collections.Generic;
using System.Linq;
using WheresMyItem.Core;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace WheresMyItem.Game;

/// <summary>What the client itself has loaded: bags, armoury, saddlebags, worn gear, crystals, the summoned retainer and the company chest's opened pages.</summary>
internal static unsafe class GameMemorySource
{
    private static readonly StorageKind[] SortedStorages =
    [
        StorageKind.Bag, StorageKind.Saddlebag, StorageKind.PremiumSaddlebag, StorageKind.RetainerBag,
        .. Enumerable.Range((int)StorageKind.ArmouryMainHand, 12).Select(kind => (StorageKind)kind),
    ];

    private static readonly InventoryType[] UnsortedContainers =
    [
        InventoryType.EquippedItems, InventoryType.Crystals,
        InventoryType.RetainerEquippedItems, InventoryType.RetainerCrystals, InventoryType.RetainerMarket,
        InventoryType.FreeCompanyPage1, InventoryType.FreeCompanyPage2, InventoryType.FreeCompanyPage3,
        InventoryType.FreeCompanyPage4, InventoryType.FreeCompanyPage5, InventoryType.FreeCompanyCrystals,
    ];

    public static IReadOnlyList<StoredItem> Read()
    {
        var items = new List<StoredItem>();
        var retainerId = SortedContainers.ActiveRetainerId;
        foreach (var storage in SortedStorages) ReadSorted(storage, retainerId, items);
        foreach (var container in UnsortedContainers) ReadContainer(container, retainerId, items);
        return items;
    }

    private static void ReadSorted(StorageKind storage, ulong retainerId, List<StoredItem> items)
    {
        var sorter = SortedContainers.SorterOf(storage);
        if (sorter == null) return;

        for (var i = 0; i < sorter->Items.Count; i++)
        {
            var item = SortedContainers.ItemAt(sorter, i);
            if (item == null) continue;

            items.Add(new(item->ItemId, (uint)item->Quantity, StorageContainers.AtDisplayIndex(storage, i, retainerId)));
        }
    }

    private static void ReadContainer(InventoryType type, ulong retainerId, List<StoredItem> items)
    {
        if (StorageContainers.Locate((uint)type, retainerId) is not { } location) return;
        if (location.IsRetainer && retainerId == 0) return;

        var container = InventoryManager.Instance()->GetInventoryContainer(type);
        if (container == null || !container->IsLoaded) return;

        for (var i = 0; i < container->Size; i++)
        {
            var item = container->GetInventorySlot(i);
            if (item == null || item->ItemId == 0) continue;

            items.Add(new(item->ItemId, (uint)item->Quantity, location));
        }
    }
}
