using System;

namespace CentralSearchBar.Core;

public static class LocationText
{
    /// <param name="retainerName">Looks a retainer's name up by id, null when it is not known.</param>
    public static string Describe(StorageLocation location, Func<ulong, string?> retainerName)
    {
        return location.Kind switch
        {
            StorageKind.Bag => $"背包 第 {location.Page} 頁",
            StorageKind.ArmouryMainHand => "兵裝庫：主手",
            StorageKind.ArmouryHead => "兵裝庫：頭部",
            StorageKind.ArmouryBody => "兵裝庫：身體",
            StorageKind.ArmouryHands => "兵裝庫：手臂",
            StorageKind.ArmouryLegs => "兵裝庫：腿部",
            StorageKind.ArmouryFeet => "兵裝庫：腳部",
            StorageKind.ArmouryOffHand => "兵裝庫：副手",
            StorageKind.ArmouryEars => "兵裝庫：耳部",
            StorageKind.ArmouryNeck => "兵裝庫：頸部",
            StorageKind.ArmouryWrists => "兵裝庫：腕部",
            StorageKind.ArmouryRings => "兵裝庫：戒指",
            StorageKind.ArmourySoulCrystal => "兵裝庫：靈魂水晶",
            StorageKind.Equipped => "裝備中",
            StorageKind.Crystals => "水晶",
            // The number is the tab in the client's saddlebag window (鞍囊1, 鞍囊2), which holds two pages side by side.
            StorageKind.Saddlebag => $"陸行鳥鞍囊 1 第 {location.Page} 頁",
            StorageKind.PremiumSaddlebag => $"陸行鳥鞍囊 2 第 {location.Page} 頁",
            StorageKind.Armoire => "收藏櫃",
            StorageKind.GlamourDresser => "投影台",
            StorageKind.RetainerBag => Retainer(),
            StorageKind.RetainerEquipped => $"{Retainer()}：裝備中",
            StorageKind.RetainerCrystals => $"{Retainer()}：水晶",
            StorageKind.RetainerMarket => $"{Retainer()}：出售中",
            StorageKind.CompanyChest => $"公會儲物櫃 第 {location.Page} 頁",
            StorageKind.CompanyChestCrystals => "公會儲物櫃：水晶",
            StorageKind.HouseOutdoorStoreroom => "房屋倉庫：庭具",
            StorageKind.HouseIndoorStoreroom => "房屋倉庫：傢俱",
            _ => throw new ArgumentOutOfRangeException(nameof(location)),
        };

        string Retainer() => retainerName(location.OwnerId) is { } name ? $"僱員「{name}」" : "僱員（名稱未知）";
    }
}
