using System.Collections.Generic;
using System.Linq;

namespace CentralSearchBar.Core;

/// <summary>A run of slots of one storage, counted in the order the client displays it.</summary>
public readonly record struct SlotRange(StorageKind Storage, int First, int Count)
{
    /// <summary>The display index the grid's n-th slot shows, or null for a slot past the range.</summary>
    public int? DisplayIndex(int slot) => slot < Count ? First + slot : null;
}

public readonly record struct GridView(string Addon, SlotRange Slots);

/// <param name="NodeIndex">The tab's index in the window's <c>UldManager.NodeList</c>.</param>
public readonly record struct TabNode(int NodeIndex, SlotRange Slots);

/// <param name="GridsByTab">The grids on screen for each <c>TabIndex</c>. A tab past the end shows none (crystals, key items).</param>
public sealed record WindowLayout(string Addon, GridView[][] GridsByTab, TabNode[] Tabs)
{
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
    ];

    private static SlotRange Bag(int first, int count) => new(StorageKind.Bag, first, count);

    private static SlotRange Retainer(int first, int count) => new(StorageKind.RetainerBag, first, count);

    private static WindowLayout Saddlebag(string addon)
    {
        var regular = new SlotRange(StorageKind.Saddlebag, 0, 70);
        var premium = new SlotRange(StorageKind.PremiumSaddlebag, 0, 70);
        return new(addon, [[new(addon, regular)], [new(addon, premium)]], [new(81, regular), new(80, premium)]);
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
