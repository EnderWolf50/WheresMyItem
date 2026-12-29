using System;
using System.Collections.Generic;
using WheresMyItem.Core;
using Dalamud.Configuration;

namespace WheresMyItem;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    /// <summary>Names by retainer id. The client only knows them after a visit to a summoning bell.</summary>
    public Dictionary<ulong, string> RetainerNames = [];

    public SearchPlacement Placement = new();

    public Hotkey Hotkey = Hotkey.Default;

    /// <summary>The hotkey opens the search only while a window it marks items in is on screen.</summary>
    public bool OnlyWithWindows = true;

    /// <summary>The search opens by itself with a shop.</summary>
    public bool OpensWithShops;

    /// <summary>The search opens by itself with any other window it marks items in.</summary>
    public bool OpensWithStorages;
}
