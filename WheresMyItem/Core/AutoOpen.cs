using System.Collections.Generic;
using System.Linq;

namespace WheresMyItem.Core;

/// <summary>Whether the search opens by itself with the windows that have just opened.</summary>
public static class AutoOpen
{
    private static readonly HashSet<string> Shops = [.. WindowLayout.Shops];

    /// <summary>A retainer's menu and sales are left out: they follow the retainer list, which has counted already.</summary>
    private static readonly HashSet<string> Storages = [.. WindowLayout.All.Select(window => window.Addon), WindowLayout.RetainerList];

    public static bool Opens(IEnumerable<string> opened, bool withShops, bool withStorages) =>
        opened.Any(name => (withShops && Shops.Contains(name)) || (withStorages && Storages.Contains(name)));
}
