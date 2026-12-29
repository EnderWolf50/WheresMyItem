namespace CentralSearchBar.Core;

/// <summary>Where an item can be kept, in the order the result list shows them.</summary>
public enum StorageKind
{
    Bag,

    // The client's own section order: tabs, sorters and list lines all rely on it.
    ArmouryMainHand,
    ArmouryHead,
    ArmouryBody,
    ArmouryHands,
    ArmouryLegs,
    ArmouryFeet,
    ArmouryOffHand,
    ArmouryEars,
    ArmouryNeck,
    ArmouryWrists,
    ArmouryRings,
    ArmourySoulCrystal,

    Equipped,
    Crystals,
    Saddlebag,
    PremiumSaddlebag,
    Armoire,
    GlamourDresser,
    RetainerBag,
    RetainerEquipped,
    RetainerCrystals,
    RetainerMarket,
    CompanyChest,
    CompanyChestCrystals,
    HouseOutdoorStoreroom,
    HouseIndoorStoreroom,
}

/// <param name="Page">The 1-based page as the client shows it, or null for a storage without pages.</param>
/// <param name="OwnerId">The retainer's id, or 0 for every storage that is not a retainer's.</param>
public readonly record struct StorageLocation(StorageKind Kind, int? Page = null, ulong OwnerId = 0)
{
    public bool IsRetainer => Kind is StorageKind.RetainerBag or StorageKind.RetainerEquipped
                                  or StorageKind.RetainerCrystals or StorageKind.RetainerMarket;
}

public readonly record struct StoredItem(uint ItemId, uint Quantity, StorageLocation Location);
