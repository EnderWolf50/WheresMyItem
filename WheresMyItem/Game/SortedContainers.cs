using WheresMyItem.Core;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;

namespace WheresMyItem.Game;

/// <summary>Reads a storage in the order the client displays it, which the game's own sorters hold.</summary>
internal static unsafe class SortedContainers
{
    public static ulong ActiveRetainerId
    {
        get
        {
            var order = ItemOrderModule.Instance();
            return order == null ? 0 : order->ActiveRetainerId;
        }
    }

    /// <summary>The storage's sorter, or null when the game has none (not logged in, no retainer summoned).</summary>
    public static ItemOrderModuleSorter* SorterOf(StorageKind storage)
    {
        var order = ItemOrderModule.Instance();
        if (order == null) return null;

        return storage switch
        {
            StorageKind.Bag => order->InventorySorter,
            StorageKind.Saddlebag => order->SaddleBagSorter,
            StorageKind.PremiumSaddlebag => order->PremiumSaddleBagSorter,
            StorageKind.RetainerBag => order->RetainerSorter.TryGetValuePointer(order->ActiveRetainerId, out var sorter)
                                           ? sorter->Value
                                           : null,
            >= StorageKind.ArmouryMainHand and <= StorageKind.ArmourySoulCrystal
                => order->ArmourySorter[storage - StorageKind.ArmouryMainHand].Value,
            _ => null,
        };
    }

    /// <summary>The item the client shows at a display index, or null for an empty slot or a container that is not loaded.</summary>
    public static InventoryItem* ItemAt(ItemOrderModuleSorter* sorter, int displayIndex)
    {
        if (sorter == null || displayIndex >= sorter->Items.Count) return null;

        var entry = sorter->Items[displayIndex].Value;
        if (entry == null) return null;

        return ItemIn(sorter->InventoryType + entry->Page, entry->Slot);
    }

    /// <summary>
    /// The item at a display index of a storage. The company chest has no sorter: the client shows each page in its
    /// container's own order.
    /// </summary>
    public static InventoryItem* ItemAt(StorageKind storage, ItemOrderModuleSorter* sorter, int displayIndex)
    {
        const int pageSize = StorageContainers.CompanyChestPageSize;
        return storage == StorageKind.CompanyChest
                   ? ItemIn(InventoryType.FreeCompanyPage1 + (uint)(displayIndex / pageSize), displayIndex % pageSize)
                   : ItemAt(sorter, displayIndex);
    }

    /// <summary>
    /// Whether the client knows what these slots hold. It gets a page of the company chest only once that is opened,
    /// so one without any item may just not be there yet.
    /// </summary>
    public static bool IsKnown(SlotRange range)
    {
        if (range.Storage != StorageKind.CompanyChest) return true;

        for (var i = 0; i < range.Count; i++)
            if (ItemAt(range.Storage, null, range.First + i) != null) return true;

        return false;
    }

    /// <summary>The worn item in a slot, or null when it is empty. The client shows these in the container's own order.</summary>
    public static InventoryItem* WornItemAt(int slot) => ItemIn(InventoryType.EquippedItems, slot);

    private static InventoryItem* ItemIn(InventoryType type, int slot)
    {
        var container = InventoryManager.Instance()->GetInventoryContainer(type);
        if (container == null || !container->IsLoaded) return null;

        var item = container->GetInventorySlot(slot);
        return item == null || item->ItemId == 0 ? null : item;
    }
}
