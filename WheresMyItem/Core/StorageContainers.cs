using System.Collections.Generic;
using System.Linq;

namespace WheresMyItem.Core;

public static class StorageContainers
{
    public const int CompanyChestPageSize = 50;

    private const int PageSize = 35;

    private static readonly Dictionary<uint, StorageLocation> Locations = new()
    {
        [0] = new(StorageKind.Bag, 1),
        [1] = new(StorageKind.Bag, 2),
        [2] = new(StorageKind.Bag, 3),
        [3] = new(StorageKind.Bag, 4),
        [1000] = new(StorageKind.Equipped),
        [2001] = new(StorageKind.Crystals),
        // 2500 and 2501 are Allagan Tools' own ids for the armoire and the glamour dresser.
        [2500] = new(StorageKind.Armoire),
        [2501] = new(StorageKind.GlamourDresser),
        [3200] = new(StorageKind.ArmouryOffHand),
        [3201] = new(StorageKind.ArmouryHead),
        [3202] = new(StorageKind.ArmouryBody),
        [3203] = new(StorageKind.ArmouryHands),
        [3205] = new(StorageKind.ArmouryLegs),
        [3206] = new(StorageKind.ArmouryFeet),
        [3207] = new(StorageKind.ArmouryEars),
        [3208] = new(StorageKind.ArmouryNeck),
        [3209] = new(StorageKind.ArmouryWrists),
        [3300] = new(StorageKind.ArmouryRings),
        [3400] = new(StorageKind.ArmourySoulCrystal),
        [3500] = new(StorageKind.ArmouryMainHand),
        [4000] = new(StorageKind.Saddlebag, 1),
        [4001] = new(StorageKind.Saddlebag, 2),
        [4100] = new(StorageKind.PremiumSaddlebag, 1),
        [4101] = new(StorageKind.PremiumSaddlebag, 2),
        // A retainer holds 7 containers of 25 but shows 5 pages of 35, so the container says nothing about the page.
        [10000] = new(StorageKind.RetainerBag),
        [10001] = new(StorageKind.RetainerBag),
        [10002] = new(StorageKind.RetainerBag),
        [10003] = new(StorageKind.RetainerBag),
        [10004] = new(StorageKind.RetainerBag),
        [10005] = new(StorageKind.RetainerBag),
        [10006] = new(StorageKind.RetainerBag),
        [11000] = new(StorageKind.RetainerEquipped),
        [12001] = new(StorageKind.RetainerCrystals),
        [12002] = new(StorageKind.RetainerMarket),
        [20000] = new(StorageKind.CompanyChest, 1),
        [20001] = new(StorageKind.CompanyChest, 2),
        [20002] = new(StorageKind.CompanyChest, 3),
        [20003] = new(StorageKind.CompanyChest, 4),
        [20004] = new(StorageKind.CompanyChest, 5),
        [22001] = new(StorageKind.CompanyChestCrystals),
        // The storeroom window groups furnishings by category, so its containers are not pages either.
        [27000] = new(StorageKind.HouseOutdoorStoreroom),
        [27001] = new(StorageKind.HouseIndoorStoreroom),
        [27002] = new(StorageKind.HouseIndoorStoreroom),
        [27003] = new(StorageKind.HouseIndoorStoreroom),
        [27004] = new(StorageKind.HouseIndoorStoreroom),
        [27005] = new(StorageKind.HouseIndoorStoreroom),
        [27006] = new(StorageKind.HouseIndoorStoreroom),
        [27007] = new(StorageKind.HouseIndoorStoreroom),
        [27008] = new(StorageKind.HouseIndoorStoreroom),
    };

    /// <summary>Every place there is, without the owner of the retainers' ones.</summary>
    public static IEnumerable<StorageLocation> Places => Locations.Values.Distinct();

    /// <summary>The location of a container, or null for one that is not searched (currency, mail, placed furniture...).</summary>
    public static StorageLocation? Locate(uint containerId, ulong ownerId) =>
        Locations.TryGetValue(containerId, out var location) ? OwnedBy(location, ownerId) : null;

    /// <summary>The location of a slot counted in the order the client displays the storage.</summary>
    public static StorageLocation AtDisplayIndex(StorageKind storage, int displayIndex, ulong ownerId)
    {
        var isPaged = storage is StorageKind.Bag or StorageKind.Saddlebag or StorageKind.PremiumSaddlebag or StorageKind.CompanyChest;
        return OwnedBy(new(storage, isPaged ? displayIndex / PageSizeOf(storage) + 1 : null), ownerId);
    }

    /// <summary>The inverse of <see cref="AtDisplayIndex"/>: where the location's first slot is displayed.</summary>
    public static int FirstDisplayIndex(StorageLocation location) => ((location.Page ?? 1) - 1) * PageSizeOf(location.Kind);

    private static int PageSizeOf(StorageKind storage) => storage == StorageKind.CompanyChest ? CompanyChestPageSize : PageSize;

    private static StorageLocation OwnedBy(StorageLocation location, ulong ownerId) =>
        location.IsRetainer ? location with { OwnerId = ownerId } : location;
}
