namespace SimWorld.Core.Events.Materialization.Models;

/// <summary>
/// Indicates the type of snapshot captured for a world.
/// </summary>
public enum SnapshotType
{
    /// <summary>
    /// Snapshot contains all collections and all documents.
    /// </summary>
    Full = 0,

    /// <summary>
    /// Snapshot contains only changes since the previous snapshot.
    /// </summary>
    Incremental = 1,

    /// <summary>
    /// Snapshot covers a single domain layer only.
    /// </summary>
    LayerSpecific = 2
}
