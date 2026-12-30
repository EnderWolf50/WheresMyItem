using System.Collections.Generic;
using System.Linq;

namespace WheresMyItem.Core;

/// <summary>A run of slots of one storage, counted in the order the client displays it.</summary>
public readonly record struct SlotRange(StorageKind Storage, int First, int Count)
{
    /// <summary>The display index the grid's n-th slot shows, or null for a slot past the range.</summary>
    public int? DisplayIndex(int slot) => slot < Count ? First + slot : null;

    public bool Holds(StorageKind storage, int displayIndex) =>
        storage == Storage && displayIndex >= First && displayIndex < First + Count;
}

public readonly record struct GridView(string Addon, SlotRange Slots);

/// <param name="NodeIndex">The tab's index in the window's <c>UldManager.NodeList</c>, or its node id.</param>
public readonly record struct TabNode(int NodeIndex, SlotRange Slots, bool IsNodeId = false);

/// <param name="NodeId">The slot's node id in the window, which is not its index in the node list.</param>
/// <param name="Slot">The slot in the worn gear, which the client shows unsorted.</param>
public readonly record struct EquipmentNode(uint NodeId, int Slot);

/// <param name="GridsByTab">The grids on screen for each <c>TabIndex</c>. A tab past the end shows none (crystals, key items).</param>
/// <param name="Tabs">The tab buttons in <c>TabIndex</c> order. Empty for a window whose tabs do not divide the slots.</param>
public sealed record WindowLayout(string Addon, GridView[][] GridsByTab, TabNode[] Tabs)
{
    /// <summary>The worn gear a window shows as single nodes instead of a grid, whichever tab is active.</summary>
    public IReadOnlyList<EquipmentNode> Equipment { get; init; } = [];

    /// <summary>Every addon that holds slots of this window, whichever tab is active.</summary>
    public IReadOnlyList<string> GridAddons { get; } =
        [.. GridsByTab.SelectMany(grids => grids).Select(grid => grid.Addon).Distinct()];

    /// <summary>What a grid shows under a tab, or null when the tab does not show that grid.</summary>
    public SlotRange? ShownBy(string gridAddon, int tabIndex)
    {
        if (tabIndex < 0 || tabIndex >= GridsByTab.Length) return null;

        foreach (var grid in GridsByTab[tabIndex])
            if (grid.Addon == gridAddon) return grid.Slots;

        return null;
    }

    /// <summary>The tab under which the window shows a slot of a storage, or null when it never does.</summary>
    public int? TabShowing(StorageKind storage, int displayIndex)
    {
        if (storage == StorageKind.Equipped) return Equipment.Count > 0 ? 0 : null;

        for (var tab = 0; tab < GridsByTab.Length; tab++)
            if (GridsByTab[tab].Any(grid => grid.Slots.Holds(storage, displayIndex))) return tab;

        return null;
    }

    /// <summary>The summoning bell's list of retainers. It shows no slots, so it has no layout.</summary>
    public const string RetainerList = "RetainerList";

    /// <summary>The windows that sell or trade items, as lists of names. They show no slots either.</summary>
    public static IReadOnlyList<string> Shops { get; } =
    [
        "Shop", "ShopExchangeCurrency", "ShopExchangeItem", "InclusionShop", "GrandCompanyExchange", "FreeCompanyCreditShop", "FreeShop",
    ];

    /// <summary>The company chest. Its slots are the nodes from this id on, row by row.</summary>
    public const string CompanyChest = "FreeCompanyChest";

    public const uint CompanyChestFirstSlotNodeId = 23;

    public static IReadOnlyList<WindowLayout> All { get; } =
    [
        new("Inventory",
            [
                [new("InventoryGrid", Bag(0, 35))],
                [new("InventoryGrid", Bag(35, 35))],
                [new("InventoryGrid", Bag(70, 35))],
                [new("InventoryGrid", Bag(105, 35))],
            ],
            [new(15, Bag(0, 35)), new(14, Bag(35, 35)), new(13, Bag(70, 35)), new(12, Bag(105, 35))]),

        new("InventoryLarge",
            [
                [new("InventoryGrid0", Bag(0, 35)), new("InventoryGrid1", Bag(35, 35))],
                [new("InventoryGrid0", Bag(70, 35)), new("InventoryGrid1", Bag(105, 35))],
            ],
            [new(70, Bag(0, 70)), new(69, Bag(70, 70))]),

        new("InventoryExpansion",
            [
                [
                    new("InventoryGrid0E", Bag(0, 35)), new("InventoryGrid1E", Bag(35, 35)),
                    new("InventoryGrid2E", Bag(70, 35)), new("InventoryGrid3E", Bag(105, 35)),
                ],
            ],
            []),

        Saddlebag("InventoryBuddy"),
        Saddlebag("InventoryBuddy2"),

        new("InventoryRetainer",
            [
                [new("RetainerGrid", Retainer(0, 35))],
                [new("RetainerGrid", Retainer(35, 35))],
                [new("RetainerGrid", Retainer(70, 35))],
                [new("RetainerGrid", Retainer(105, 35))],
                [new("RetainerGrid", Retainer(140, 35))],
            ],
            [
                new(13, Retainer(0, 35)), new(12, Retainer(35, 35)), new(11, Retainer(70, 35)),
                new(10, Retainer(105, 35)), new(9, Retainer(140, 35)),
            ]),

        new("InventoryRetainerLarge",
            [
                [new("RetainerGrid0", Retainer(0, 35)), new("RetainerGrid1", Retainer(35, 35))],
                [new("RetainerGrid2", Retainer(70, 35)), new("RetainerGrid3", Retainer(105, 35))],
                [new("RetainerGrid4", Retainer(140, 35))],
            ],
            [new(67, Retainer(0, 70)), new(66, Retainer(70, 70)), new(65, Retainer(140, 35))]),

        Armoury(),
        CompanyChestWindow(),

        // 53 and 54 are swapped on purpose: the hands' node sits above the legs' one. Slot 5 was the belt.
        new("Character", [], [])
        {
            Equipment =
            [
                new(49, 0), new(50, 1), new(51, 2), new(52, 3), new(54, 4), new(53, 6), new(55, 7),
                new(56, 8), new(57, 9), new(58, 10), new(59, 11), new(60, 12), new(61, 13),
            ],
        },
    ];

    private static SlotRange Bag(int first, int count) => new(StorageKind.Bag, first, count);

    private static SlotRange Retainer(int first, int count) => new(StorageKind.RetainerBag, first, count);

    private static WindowLayout Saddlebag(string addon)
    {
        var regular = new SlotRange(StorageKind.Saddlebag, 0, 70);
        var premium = new SlotRange(StorageKind.PremiumSaddlebag, 0, 70);
        return new(addon, [[new(addon, regular)], [new(addon, premium)]], [new(81, regular), new(80, premium)]);
    }

    private static WindowLayout CompanyChestWindow()
    {
        const int pageSize = StorageContainers.CompanyChestPageSize, firstTabNodeId = 10;
        SlotRange[] pages =
            [.. Enumerable.Range(0, 5).Select(page => new SlotRange(StorageKind.CompanyChest, page * pageSize, pageSize))];
        return new(CompanyChest,
                   [.. pages.Select(page => new[] { new GridView(CompanyChest, page) })],
                   [.. pages.Select((page, tab) => new TabNode(firstTabNodeId + tab, page, IsNodeId: true))]);
    }

    private static WindowLayout Armoury()
    {
        const string addon = "ArmouryBoard";
        SlotRange[] sections =
        [
            .. Enumerable.Range((int)StorageKind.ArmouryMainHand, 12)
                         .Select(kind => new SlotRange((StorageKind)kind, 0, 50)),
        ];
        return new(addon,
                   [.. sections.Select(section => new[] { new GridView(addon, section) })],
                   [.. sections.Select((section, tab) => new TabNode(120 - tab, section))]);
    }
}
