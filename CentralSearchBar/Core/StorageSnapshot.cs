using System.Collections.Generic;

namespace CentralSearchBar.Core;

/// <summary>Where a snapshot came from. Everything but <see cref="AllaganTools"/> is game memory, named after why.</summary>
public enum SnapshotOrigin
{
    AllaganTools,
    AllaganToolsNotLoaded,
    AllaganToolsNotInitialized,
    AllaganToolsFailed,
}

public sealed record StorageSnapshot(IReadOnlyList<StoredItem> Items, SnapshotOrigin Origin);
