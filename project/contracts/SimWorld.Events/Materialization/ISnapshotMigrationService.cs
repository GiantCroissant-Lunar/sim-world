using SimWorld.Events.Materialization.Models;
using SimWorld.Events.Versioning;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Events.Materialization;

/// <summary>
/// Service for migrating snapshots from older schema versions to the current version.
/// Per RFC-011, snapshots are derived state - migration can either upgrade in-place
/// or rebuild from events if migration fails.
/// </summary>
public interface ISnapshotMigrationService
{
    /// <summary>
    /// Checks if a snapshot requires migration to current schema versions.
    /// </summary>
    /// <param name="snapshot">The snapshot to check.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Migration check result indicating if migration is needed.</returns>
    Task<SnapshotMigrationCheckResult> CheckMigrationNeededAsync(
        WorldSnapshot snapshot,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads a snapshot and migrates its collections to current schema versions.
    /// </summary>
    /// <param name="snapshotId">ID of the snapshot to load and migrate.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Migrated snapshot data.</returns>
    Task<SnapshotMigrationResult> LoadAndMigrateAsync(
        string snapshotId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Rebuilds a snapshot from events at the specified tick.
    /// Fallback when in-place migration fails or is unavailable.
    /// </summary>
    /// <param name="worldId">World identifier.</param>
    /// <param name="targetTick">Tick to rebuild to.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Newly reconstructed snapshot.</returns>
    Task<WorldSnapshot> RebuildFromEventsAsync(
        string worldId,
        CanonicalTick targetTick,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of checking if a snapshot needs migration.
/// </summary>
public sealed record SnapshotMigrationCheckResult
{
    /// <summary>
    /// Whether migration is required.
    /// </summary>
    public required bool MigrationRequired { get; init; }

    /// <summary>
    /// Collections that need migration.
    /// </summary>
    public required IReadOnlyList<CollectionMigrationInfo> CollectionsToMigrate { get; init; }

    /// <summary>
    /// Human-readable summary of migration needs.
    /// </summary>
    public required string Summary { get; init; }
}

/// <summary>
/// Information about a collection that needs migration.
/// </summary>
public sealed record CollectionMigrationInfo
{
    /// <summary>
    /// Collection name.
    /// </summary>
    public required string CollectionName { get; init; }

    /// <summary>
    /// Current schema version in the snapshot.
    /// </summary>
    public required int CurrentVersion { get; init; }

    /// <summary>
    /// Target schema version.
    /// </summary>
    public required int TargetVersion { get; init; }

    /// <summary>
    /// Whether a migrator is available for this collection.
    /// </summary>
    public required bool MigratorAvailable { get; init; }
}

/// <summary>
/// Result of loading and migrating a snapshot.
/// </summary>
public sealed record SnapshotMigrationResult
{
    /// <summary>
    /// Whether migration was successful.
    /// </summary>
    public required bool Success { get; init; }

    /// <summary>
    /// The migrated snapshot metadata.
    /// </summary>
    public WorldSnapshot? Snapshot { get; init; }

    /// <summary>
    /// Migrated collection data by collection name.
    /// </summary>
    public IReadOnlyDictionary<string, object>? MigratedData { get; init; }

    /// <summary>
    /// Collections that were migrated.
    /// </summary>
    public IReadOnlyList<CollectionMigrationInfo>? MigratedCollections { get; init; }

    /// <summary>
    /// Error message if migration failed.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Whether to fall back to rebuilding from events.
    /// </summary>
    public bool ShouldRebuildFromEvents { get; init; }
}
