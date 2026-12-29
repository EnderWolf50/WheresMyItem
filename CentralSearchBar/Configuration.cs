using System;
using System.Collections.Generic;
using CentralSearchBar.Core;
using Dalamud.Configuration;

namespace CentralSearchBar;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    /// <summary>Names by retainer id. The client only knows them after a visit to a summoning bell.</summary>
    public Dictionary<ulong, string> RetainerNames = [];

    public SearchPlacement Placement = new();

    public Hotkey Hotkey = Hotkey.Default;
}
