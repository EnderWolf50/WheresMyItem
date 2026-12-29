using System;
using CentralSearchBar.Core;
using Xunit;

namespace CentralSearchBar.Tests;

public class LocationTextTests
{
    private static string? Name(ulong id) => id == 100 ? "小紅" : null;

    [Theory]
    [InlineData(StorageKind.Bag, 3, 0UL, "背包 3")]
    [InlineData(StorageKind.ArmouryHead, null, 0UL, "兵裝庫 頭部")]
    [InlineData(StorageKind.ArmourySoulCrystal, null, 0UL, "兵裝庫 靈魂水晶")]
    [InlineData(StorageKind.Saddlebag, 2, 0UL, "鞍囊 1 右")]
    [InlineData(StorageKind.PremiumSaddlebag, 1, 0UL, "鞍囊 2 左")]
    [InlineData(StorageKind.Equipped, null, 0UL, "裝備中")]
    [InlineData(StorageKind.Armoire, null, 0UL, "收藏櫃")]
    [InlineData(StorageKind.GlamourDresser, null, 0UL, "投影台")]
    [InlineData(StorageKind.RetainerBag, null, 100UL, "小紅")]
    [InlineData(StorageKind.RetainerMarket, null, 100UL, "小紅 出售中")]
    [InlineData(StorageKind.RetainerBag, null, 200UL, "僱員（名稱未知）")]
    public void UsesTheClientsTerms(StorageKind kind, int? page, ulong owner, string text) =>
        Assert.Equal(text, LocationText.Describe(new(kind, page, owner), Name, recorded: true));

    [Theory]
    [InlineData(100UL, "僱員 小紅")]
    [InlineData(200UL, "僱員（名稱未知）")]
    public void SaysRetainerWhenNoRecordMarkDoes(ulong owner, string text) =>
        Assert.Equal(text, LocationText.Describe(new(StorageKind.RetainerBag, null, owner), Name, recorded: false));

    [Fact]
    public void EveryStorageHasItsOwnText()
    {
        var kinds = Enum.GetValues<StorageKind>();

        Assert.Distinct(Array.ConvertAll(kinds, kind => LocationText.Describe(new(kind, 1, 100), Name, recorded: true)));
    }
}
