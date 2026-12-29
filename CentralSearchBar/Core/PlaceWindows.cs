using System.Collections.Generic;
using System.Linq;

namespace CentralSearchBar.Core;

/// <param name="Tab">The <c>TabIndex</c> that shows the place, or null when any tab will do.</param>
public readonly record struct WindowTab(WindowLayout Window, int? Tab);

/// <param name="MainCommand">The row of the client's <c>MainCommand</c> sheet that opens the window.</param>
/// <param name="Windows">The windows it may open: which one is up to the player's settings.</param>
public sealed record OpenTarget(uint MainCommand, IReadOnlyList<WindowTab> Windows);

/// <summary>Which game window shows a place, and the command that opens it.</summary>
public static class PlaceWindows
{
    private static readonly Dictionary<StorageLocation, OpenTarget> Targets =
        (from place in StorageContainers.Places
         let command = CommandFor(place.Kind)
         where command is not null
         select (place, target: new OpenTarget(command.Value, [.. WindowsShowing(place)])))
        .ToDictionary(entry => entry.place, entry => entry.target);

    /// <summary>The window to open for a place, or null for one the player cannot open from anywhere.</summary>
    public static OpenTarget? Of(StorageLocation place) => Targets.GetValueOrDefault(place);

    private static uint? CommandFor(StorageKind storage) => storage switch
    {
        StorageKind.Equipped => 2,
        StorageKind.Bag or StorageKind.Crystals => 10,
        >= StorageKind.ArmouryMainHand and <= StorageKind.ArmourySoulCrystal => 25,
        StorageKind.Saddlebag or StorageKind.PremiumSaddlebag => 77,
        _ => null,
    };

    private static IEnumerable<WindowTab> WindowsShowing(StorageLocation place)
    {
        // The bag windows show the crystals too, each in its own corner, but as counters and not as slots.
        if (place.Kind == StorageKind.Crystals)
            return WindowsShowing(new(StorageKind.Bag, 1)).Select(bag => bag with { Tab = null });

        return from window in WindowLayout.All
               let tab = window.TabShowing(place.Kind, StorageContainers.FirstDisplayIndex(place))
               where tab is not null
               select new WindowTab(window, tab);
    }
}
