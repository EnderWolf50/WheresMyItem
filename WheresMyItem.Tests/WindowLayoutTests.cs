using System.Linq;
using WheresMyItem.Core;
using Xunit;

namespace WheresMyItem.Tests;

public class WindowLayoutTests
{
    private static WindowLayout Window(string addon) => WindowLayout.All.Single(window => window.Addon == addon);

    [Theory]
    [InlineData("Inventory", 0, "InventoryGrid", 0, StorageKind.Bag, 0)]
    [InlineData("Inventory", 3, "InventoryGrid", 34, StorageKind.Bag, 139)]
    [InlineData("InventoryLarge", 0, "InventoryGrid1", 0, StorageKind.Bag, 35)]
    [InlineData("InventoryLarge", 1, "InventoryGrid0", 5, StorageKind.Bag, 75)]
    [InlineData("InventoryLarge", 1, "InventoryGrid1", 5, StorageKind.Bag, 110)]
    [InlineData("InventoryExpansion", 0, "InventoryGrid0E", 1, StorageKind.Bag, 1)]
    [InlineData("InventoryExpansion", 0, "InventoryGrid3E", 1, StorageKind.Bag, 106)]
    [InlineData("InventoryBuddy", 0, "InventoryBuddy", 69, StorageKind.Saddlebag, 69)]
    [InlineData("InventoryBuddy", 1, "InventoryBuddy", 69, StorageKind.PremiumSaddlebag, 69)]
    [InlineData("InventoryBuddy2", 1, "InventoryBuddy2", 0, StorageKind.PremiumSaddlebag, 0)]
    [InlineData("InventoryRetainer", 4, "RetainerGrid", 34, StorageKind.RetainerBag, 174)]
    [InlineData("InventoryRetainerLarge", 1, "RetainerGrid2", 0, StorageKind.RetainerBag, 70)]
    [InlineData("InventoryRetainerLarge", 1, "RetainerGrid3", 0, StorageKind.RetainerBag, 105)]
    [InlineData("InventoryRetainerLarge", 2, "RetainerGrid4", 34, StorageKind.RetainerBag, 174)]
    [InlineData("ArmouryBoard", 0, "ArmouryBoard", 49, StorageKind.ArmouryMainHand, 49)]
    [InlineData("ArmouryBoard", 6, "ArmouryBoard", 0, StorageKind.ArmouryOffHand, 0)]
    [InlineData("ArmouryBoard", 11, "ArmouryBoard", 0, StorageKind.ArmourySoulCrystal, 0)]
    [InlineData("FreeCompanyChest", 0, "FreeCompanyChest", 49, StorageKind.CompanyChest, 49)]
    [InlineData("FreeCompanyChest", 4, "FreeCompanyChest", 0, StorageKind.CompanyChest, 200)]
    public void MapsASlotOfTheActiveTabToItsDisplayIndex(
        string window, int tab, string grid, int slot, StorageKind storage, int displayIndex)
    {
        var shown = Window(window).ShownBy(grid, tab)!.Value;

        Assert.Equal(storage, shown.Storage);
        Assert.Equal(displayIndex, shown.DisplayIndex(slot));
    }

    [Theory]
    [InlineData("Inventory", 4, "InventoryGrid")] // crystals
    [InlineData("InventoryLarge", 2, "InventoryGrid0")]
    [InlineData("InventoryExpansion", 1, "InventoryGrid0E")]
    [InlineData("InventoryRetainer", 5, "RetainerGrid")]
    [InlineData("Inventory", -1, "InventoryGrid")]
    [InlineData("FreeCompanyChest", -1, "FreeCompanyChest")] // crystals
    [InlineData("InventoryRetainerLarge", 0, "RetainerGrid2")] // belongs to another tab
    public void TabsWithoutTheGridShowNothingInIt(string window, int tab, string grid) =>
        Assert.Null(Window(window).ShownBy(grid, tab));

    [Fact]
    public void ASlotPastTheRangeShowsNothing() =>
        Assert.Null(Window("Inventory").ShownBy("InventoryGrid", 0)!.Value.DisplayIndex(35));

    [Theory]
    [InlineData("Inventory", 15, StorageKind.Bag, 0, 35)]
    [InlineData("Inventory", 12, StorageKind.Bag, 105, 35)]
    [InlineData("InventoryLarge", 70, StorageKind.Bag, 0, 70)]
    [InlineData("InventoryLarge", 69, StorageKind.Bag, 70, 70)]
    [InlineData("InventoryBuddy", 81, StorageKind.Saddlebag, 0, 70)]
    [InlineData("InventoryBuddy2", 80, StorageKind.PremiumSaddlebag, 0, 70)]
    [InlineData("InventoryRetainer", 13, StorageKind.RetainerBag, 0, 35)]
    [InlineData("InventoryRetainer", 9, StorageKind.RetainerBag, 140, 35)]
    [InlineData("InventoryRetainerLarge", 67, StorageKind.RetainerBag, 0, 70)]
    [InlineData("InventoryRetainerLarge", 65, StorageKind.RetainerBag, 140, 35)]
    [InlineData("ArmouryBoard", 120, StorageKind.ArmouryMainHand, 0, 50)]
    [InlineData("ArmouryBoard", 119, StorageKind.ArmouryHead, 0, 50)]
    [InlineData("ArmouryBoard", 114, StorageKind.ArmouryOffHand, 0, 50)]
    [InlineData("ArmouryBoard", 109, StorageKind.ArmourySoulCrystal, 0, 50)]
    [InlineData("FreeCompanyChest", 10, StorageKind.CompanyChest, 0, 50)]
    [InlineData("FreeCompanyChest", 14, StorageKind.CompanyChest, 200, 50)]
    public void EachTabNodeCoversItsOwnSlots(string window, int node, StorageKind storage, int first, int count) =>
        Assert.Equal(new SlotRange(storage, first, count), Window(window).Tabs.Single(tab => tab.NodeIndex == node).Slots);

    [Theory]
    [InlineData(0, 49)] // main hand
    [InlineData(1, 50)]
    [InlineData(2, 51)]
    [InlineData(3, 52)]
    [InlineData(4, 54)] // hands, above the legs in the window
    [InlineData(6, 53)] // legs
    [InlineData(7, 55)]
    [InlineData(8, 56)]
    [InlineData(9, 57)]
    [InlineData(10, 58)]
    [InlineData(11, 59)]
    [InlineData(12, 60)]
    [InlineData(13, 61)] // soul crystal
    public void TheCharacterWindowShowsEachWornSlotInItsOwnNode(int slot, uint node) =>
        Assert.Equal(node, Window("Character").Equipment.Single(shown => shown.Slot == slot).NodeId);

    [Fact]
    public void TheCharacterWindowHasNoSlotForTheRemovedBelt()
    {
        Assert.Equal(13, Window("Character").Equipment.Count);
        Assert.DoesNotContain(Window("Character").Equipment, shown => shown.Slot == 5);
    }

    [Fact]
    public void TabButtonsAreListedInTheOrderOfTheTabsTheyLeadTo()
    {
        foreach (var window in WindowLayout.All)
            for (var tab = 0; tab < window.Tabs.Length; tab++)
            {
                var slots = window.Tabs[tab].Slots;
                Assert.Equal(tab, window.TabShowing(slots.Storage, slots.First));
                Assert.Equal(tab, window.TabShowing(slots.Storage, slots.First + slots.Count - 1));
            }
    }

    [Fact]
    public void AWindowsGridsIncludeThoseOfItsInactiveTabs()
    {
        Assert.Equal(["RetainerGrid0", "RetainerGrid1", "RetainerGrid2", "RetainerGrid3", "RetainerGrid4"],
                     Window("InventoryRetainerLarge").GridAddons);
        Assert.Equal(["InventoryGrid"], Window("Inventory").GridAddons);
    }
}
