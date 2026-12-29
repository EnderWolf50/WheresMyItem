using System;
using System.Collections.Generic;
using System.Linq;
using CentralSearchBar.Core;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Ipc.Exceptions;
using Dalamud.Plugin.Services;

namespace CentralSearchBar.Game;

/// <summary>Takes the snapshot from Allagan Tools, or from game memory with the reason when Allagan Tools cannot give one.</summary>
internal sealed class AllaganToolsSource(IDalamudPluginInterface pluginInterface, IPluginLog log)
{
    private readonly ICallGateSubscriber<bool> isInitialized =
        pluginInterface.GetIpcSubscriber<bool>("AllaganTools.IsInitialized");

    private readonly ICallGateSubscriber<ulong> currentCharacter =
        pluginInterface.GetIpcSubscriber<ulong>("AllaganTools.CurrentCharacter");

    private readonly ICallGateSubscriber<bool, HashSet<ulong>> charactersOwnedByActive =
        pluginInterface.GetIpcSubscriber<bool, HashSet<ulong>>("AllaganTools.GetCharactersOwnedByActive");

    private readonly ICallGateSubscriber<ulong, HashSet<ulong[]>> characterItems =
        pluginInterface.GetIpcSubscriber<ulong, HashSet<ulong[]>>("AllaganTools.GetCharacterItems");

    private SnapshotOrigin? loggedOrigin;

    public StorageSnapshot TakeSnapshot()
    {
        var items = new List<StoredItem>();
        Exception? failure = null;
        SnapshotOrigin origin;
        try
        {
            origin = Read(items);
        }
        catch (IpcNotReadyError)
        {
            origin = SnapshotOrigin.AllaganToolsNotInitialized;
        }
        catch (Exception exception)
        {
            origin = SnapshotOrigin.AllaganToolsFailed;
            failure = exception;
        }

        if (origin != loggedOrigin)
        {
            loggedOrigin = origin;
            if (failure is null) log.Information("Item storage is read from: {Origin}", origin);
            else log.Warning(failure, "Allagan Tools' IPC failed; item storage is read from game memory");
        }

        return new(origin == SnapshotOrigin.AllaganTools ? items : GameMemorySource.Read(), origin);
    }

    private SnapshotOrigin Read(List<StoredItem> items)
    {
        if (!pluginInterface.InstalledPlugins.Any(plugin => plugin is { InternalName: "InventoryTools", IsLoaded: true }))
            return SnapshotOrigin.AllaganToolsNotLoaded;

        if (!isInitialized.InvokeFunc()) return SnapshotOrigin.AllaganToolsNotInitialized;

        // Until it has loaded this character's items, its answer would leave out the bags the player is looking at.
        var owned = charactersOwnedByActive.InvokeFunc(true);
        if (!owned.Contains(currentCharacter.InvokeFunc())) return SnapshotOrigin.AllaganToolsNotInitialized;

        foreach (var characterId in owned)
        foreach (var numbers in characterItems.InvokeFunc(characterId))
            if (AllaganItem.TryParse(numbers) is { } item) items.Add(item);

        return SnapshotOrigin.AllaganTools;
    }
}
