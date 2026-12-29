namespace CentralSearchBar.Core;

/// <summary>One item as Allagan Tools' IPC sends it: the numbers of CriticalCommonLib's InventoryItem.ToNumeric.</summary>
public static class AllaganItem
{
    private const int ItemId = 2, Quantity = 3, SortedContainer = 20, OwnerId = 23;

    public static StoredItem? TryParse(ulong[] numbers)
    {
        if (numbers.Length <= OwnerId) return null;
        if (numbers[ItemId] is 0 or > uint.MaxValue) return null;
        if (numbers[Quantity] is 0 or > uint.MaxValue) return null;
        if (numbers[SortedContainer] > uint.MaxValue) return null;

        return StorageContainers.Locate((uint)numbers[SortedContainer], numbers[OwnerId]) is { } location
                   ? new StoredItem((uint)numbers[ItemId], (uint)numbers[Quantity], location)
                   : null;
    }
}
