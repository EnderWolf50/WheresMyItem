using System.Linq;
using CentralSearchBar.Core;
using Xunit;

namespace CentralSearchBar.Tests;

public class PlaceWindowsTests
{
    private static string Describe(OpenTarget target) =>
        string.Join(" ", target.Windows.Select(shown => $"{shown.Window.Addon}:{(shown.Tab is { } tab ? tab : "any")}"));

    [Theory]
    [InlineData(StorageKind.Bag, 1, 10, "Inventory:0 InventoryLarge:0 InventoryExpansion:0")]
    [InlineData(StorageKind.Bag, 2, 10, "Inventory:1 InventoryLarge:0 InventoryExpansion:0")]
    [InlineData(StorageKind.Bag, 3, 10, "Inventory:2 InventoryLarge:1 InventoryExpansion:0")]
    [InlineData(StorageKind.Bag, 4, 10, "Inventory:3 InventoryLarge:1 InventoryExpansion:0")]
    [InlineData(StorageKind.Crystals, null, 10, "Inventory:any InventoryLarge:any InventoryExpansion:any")]
    [InlineData(StorageKind.Equipped, null, 2, "Character:0")]
    [InlineData(StorageKind.ArmouryMainHand, null, 25, "ArmouryBoard:0")]
    [InlineData(StorageKind.ArmouryOffHand, null, 25, "ArmouryBoard:6")]
    [InlineData(StorageKind.ArmourySoulCrystal, null, 25, "ArmouryBoard:11")]
    [InlineData(StorageKind.Saddlebag, 1, 77, "InventoryBuddy:0 InventoryBuddy2:0")]
    [InlineData(StorageKind.Saddlebag, 2, 77, "InventoryBuddy:0 InventoryBuddy2:0")]
    [InlineData(StorageKind.PremiumSaddlebag, 1, 77, "InventoryBuddy:1 InventoryBuddy2:1")]
    [InlineData(StorageKind.PremiumSaddlebag, 2, 77, "InventoryBuddy:1 InventoryBuddy2:1")]
    public void APlaceOpensItsWindowOnTheTabThatShowsIt(StorageKind storage, int? page, uint command, string windows)
    {
        var target = PlaceWindows.Of(new(storage, page))!;

        Assert.Equal(command, target.MainCommand);
        Assert.Equal(windows, Describe(target));
    }

    [Theory]
    [InlineData(StorageKind.RetainerBag, null, 7)]
    [InlineData(StorageKind.RetainerEquipped, null, 7)]
    [InlineData(StorageKind.RetainerCrystals, null, 7)]
    [InlineData(StorageKind.RetainerMarket, null, 7)]
    [InlineData(StorageKind.RetainerBag, null, 0)]
    [InlineData(StorageKind.Armoire, null, 0)]
    [InlineData(StorageKind.GlamourDresser, null, 0)]
    [InlineData(StorageKind.CompanyChest, 1, 0)]
    [InlineData(StorageKind.CompanyChestCrystals, null, 0)]
    [InlineData(StorageKind.HouseOutdoorStoreroom, null, 0)]
    [InlineData(StorageKind.HouseIndoorStoreroom, null, 0)]
    public void PlacesThePlayerMustTravelToOpenNothing(StorageKind storage, int? page, ulong owner) =>
        Assert.Null(PlaceWindows.Of(new(storage, page, owner)));
}
