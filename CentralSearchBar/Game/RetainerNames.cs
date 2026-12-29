using System.Collections.Generic;
using Dalamud.Plugin;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace CentralSearchBar.Game;

internal sealed unsafe class RetainerNames(Configuration config, IDalamudPluginInterface pluginInterface)
{
    public string? Find(ulong retainerId) => config.RetainerNames.GetValueOrDefault(retainerId);

    /// <summary>Saves the names the client knows right now, so they outlive the session.</summary>
    public void Remember()
    {
        var manager = RetainerManager.Instance();
        if (manager == null || !manager->IsReady) return;

        var changed = false;
        foreach (ref var retainer in manager->Retainers)
        {
            if (retainer.RetainerId == 0) continue;

            var name = retainer.NameString;
            if (name.Length == 0 || Find(retainer.RetainerId) == name) continue;

            config.RetainerNames[retainer.RetainerId] = name;
            changed = true;
        }

        if (changed) pluginInterface.SavePluginConfig(config);
    }
}
