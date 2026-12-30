using WheresMyItem.Core;
using Xunit;

namespace WheresMyItem.Tests;

public class StorageContainersTests
{
    private const ulong Owner = 33776997236408320;

    [Theory]
    [InlineData(0u, StorageKind.Bag, 1)]
    [InlineData(3u, StorageKind.Bag, 4)]
    [InlineData(4000u, StorageKind.Saddlebag, 1)]
    [InlineData(4001u, StorageKind.Saddlebag, 2)]
    [InlineData(4100u, StorageKind.PremiumSaddlebag, 1)]
    [InlineData(4101u, StorageKind.PremiumSaddlebag, 2)]
    [InlineData(20000u, StorageKind.CompanyChest, 1)]
    [InlineData(20004u, StorageKind.CompanyChest, 5)]
    [InlineData(1000u, StorageKind.Equipped, null)]
    [InlineData(2001u, StorageKind.Crystals, null)]
    [InlineData(2500u, StorageKind.Armoire, null)]
    [InlineData(2501u, StorageKind.GlamourDresser, null)]
    [InlineData(3500u, StorageKind.ArmouryMainHand, null)]
    [InlineData(3201u, StorageKind.ArmouryHead, null)]
    [InlineData(3202u, StorageKind.ArmouryBody, null)]
    [InlineData(3203u, StorageKind.ArmouryHands, null)]
    [InlineData(3205u, StorageKind.ArmouryLegs, null)]
    [InlineData(3206u, StorageKind.ArmouryFeet, null)]
    [InlineData(3200u, StorageKind.ArmouryOffHand, null)]
    [InlineData(3207u, StorageKind.ArmouryEars, null)]
    [InlineData(3208u, StorageKind.ArmouryNeck, null)]
    [InlineData(3209u, StorageKind.ArmouryWrists, null)]
    [InlineData(3300u, StorageKind.ArmouryRings, null)]
    [InlineData(3400u, StorageKind.ArmourySoulCrystal, null)]
    [InlineData(22001u, StorageKind.CompanyChestCrystals, null)]
    [InlineData(27000u, StorageKind.HouseOutdoorStoreroom, null)]
    [InlineData(27001u, StorageKind.HouseIndoorStoreroom, null)]
    [InlineData(27008u, StorageKind.HouseIndoorStoreroom, null)]
    public void LocatesCharacterCompanyAndHouseStorageWithoutAnOwner(uint container, StorageKind kind, int? page) =>
        Assert.Equal(new StorageLocation(kind, page), StorageContainers.Locate(container, Owner));

    [Theory]
    [InlineData(10000u, StorageKind.RetainerBag)]
    [InlineData(10003u, StorageKind.RetainerBag)]
    [InlineData(10006u, StorageKind.RetainerBag)]
    [InlineData(11000u, StorageKind.RetainerEquipped)]
    [InlineData(12001u, StorageKind.RetainerCrystals)]
    [InlineData(12002u, StorageKind.RetainerMarket)]
    public void LocatesRetainerStorageByOwnerWithoutAPage(uint container, StorageKind kind) =>
        Assert.Equal(new StorageLocation(kind, null, Owner), StorageContainers.Locate(container, Owner));

    [Theory]
    [InlineData(2000u)] // currency
    [InlineData(2003u)] // mail
    [InlineData(2004u)] // key items
    [InlineData(2009u)] // examine
    [InlineData(12000u)] // retainer gil
    [InlineData(22000u)] // company gil
    [InlineData(25001u)] // placed furniture
    [InlineData(25003u)]
    [InlineData(20005u)]
    [InlineData(123456u)]
    public void OtherContainersAreNotSearched(uint container) => Assert.Null(StorageContainers.Locate(container, Owner));

    [Theory]
    [InlineData(StorageKind.Bag, 0, 1)]
    [InlineData(StorageKind.Bag, 34, 1)]
    [InlineData(StorageKind.Bag, 35, 2)]
    [InlineData(StorageKind.Bag, 139, 4)]
    [InlineData(StorageKind.PremiumSaddlebag, 69, 2)]
    [InlineData(StorageKind.CompanyChest, 49, 1)]
    [InlineData(StorageKind.CompanyChest, 200, 5)]
    [InlineData(StorageKind.ArmouryRings, 49, null)]
    public void DisplayedSlotsBelongToTheirStoragesPages(StorageKind storage, int displayIndex, int? page) =>
        Assert.Equal(new StorageLocation(storage, page), StorageContainers.AtDisplayIndex(storage, displayIndex, Owner));

    [Fact]
    public void DisplayedRetainerSlotIsTheSameLocationAsItsContainer() =>
        Assert.Equal(StorageContainers.Locate(10004, Owner), StorageContainers.AtDisplayIndex(StorageKind.RetainerBag, 174, Owner));
}
