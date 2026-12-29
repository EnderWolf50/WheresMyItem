using System;
using CentralSearchBar.Core;
using Xunit;

namespace CentralSearchBar.Tests;

public class LocationTextTests
{
    private static string? Name(ulong id) => id == 100 ? "小紅" : null;

    [Theory]
    [InlineData(StorageKind.Bag, 3, 0UL, "背包 第 3 頁")]
    [InlineData(StorageKind.ArmouryOffHand, null, 0UL, "兵裝庫：副手")]
    [InlineData(StorageKind.ArmourySoulCrystal, null, 0UL, "兵裝庫：靈魂水晶")]
    [InlineData(StorageKind.Equipped, null, 0UL, "裝備中")]
    [InlineData(StorageKind.Armoire, null, 0UL, "收藏櫃")]
    [InlineData(StorageKind.GlamourDresser, null, 0UL, "投影台")]
    [InlineData(StorageKind.RetainerBag, null, 100UL, "僱員「小紅」")]
    [InlineData(StorageKind.RetainerMarket, null, 100UL, "僱員「小紅」：出售中")]
    [InlineData(StorageKind.RetainerBag, null, 200UL, "僱員（名稱未知）")]
    public void UsesTheClientsTerms(StorageKind kind, int? page, ulong owner, string text) =>
        Assert.Equal(text, LocationText.Describe(new(kind, page, owner), Name));

    [Fact]
    public void EveryStorageHasItsOwnText()
    {
        var kinds = Enum.GetValues<StorageKind>();

        Assert.Distinct(Array.ConvertAll(kinds, kind => LocationText.Describe(new(kind, 1, 100), Name)));
    }
}
