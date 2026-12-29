using System;
using CentralSearchBar.Core;

namespace CentralSearchBar.Windows;

/// <summary>A finished search with made-up amounts, for the list the player places.</summary>
internal static class SampleSearch
{
    public static SearchSession Create()
    {
        var session = new SearchSession(
            new([(5111, "鐵礦"), (5106, "銅礦"), (5113, "銀礦")]),
            () => new(
                [
                    new(5106, 12, new(StorageKind.Bag, 1)), new(5106, 99, new(StorageKind.Saddlebag, 1)),
                    new(5111, 48, new(StorageKind.Bag, 2)), new(5113, 7, new(StorageKind.PremiumSaddlebag, 2)),
                ],
                SnapshotOrigin.AllaganTools),
            () => null);
        session.Open();
        session.Enter("礦");
        session.Update(TimeSpan.Zero);
        return session;
    }
}
