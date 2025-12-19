using Microsoft.Extensions.Logging;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Events.Materialization;
using SimWorld.Events.Materialization.Models;
using SimWorld.Events.Versioning;
using SimWorld.EventSourcing.Migration;
using SimWorld.Time;

namespace SimWorld.Infrastructure.Materialization.Snapshots;

/// <summary>
/// Implementation of snapshot migration service per RFC-011.
/// Handles checking and migrating snapshots from older schema versions.
/// </summary>
public sealed class SnapshotMigrationService : ISnapshotMigrationService
{
    private readonly ISnapshotStore _snapshotStore;
    private readonly IWorldStateReconstructor _reconstructor;
    private readonly IEventVersionProvider _versionProvider;
    private readonly CollectionMigrationChain? _collectionMigrationChain;
    private readonly ILogger<SnapshotMigrationService>? _logger;

    /// <summary>
    /// Creates a new SnapshotMigrationService.
    /// </summary>
    /// <param name="snapshotStore">Snapshot store for loading snapshot data.</param>
    /// <param name="reconstructor">Reconstructor for rebuilding from events.</param>
    /// <param name="versionProvider">Version provider for current schema versions.</param>
    /// <param name="collectionMigrationChain">Optional collection migration chain for in-place migration.</param>
    /// <param name="logger">Optional logger.</param>
    public SnapshotMigrationService(
        ISnapshotStore snapshotStore,
        IWorldStateReconstructor reconstructor,
        IEventVersionProvider versionProvider,
        CollectionMigrationChain? collectionMigrationChain = null,
        ILogger<SnapshotMigrationService>? logger = null)
    {
        _snapshotStore = snapshotStore ?? throw new ArgumentNullException(nameof(snapshotStore));
        _reconstructor = reconstructor ?? throw new ArgumentNullException(nameof(reconstructor));
        _versionProvider = versionProvider ?? throw new ArgumentNullException(nameof(versionProvider));
        _collectionMigrationChain = collectionMigrationChain;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<SnapshotMigrationCheckResult> CheckMigrationNeededAsync(
        WorldSnapshot snapshot,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var collectionsToMigrate = new List<CollectionMigrationInfo>();

        foreach (var (collectionName, currentVersion) in snapshot.CollectionSchemaVersions)
        {
            var targetVersion = _versionProvider.GetEntityVersion(collectionName);

            if (currentVersion < targetVersion)
            {
                var migratorAvailable = _collectionMigrationChain?.CanMigrate(
                    collectionName, currentVersion, targetVersion) ?? false;

                collectionsToMigrate.Add(new CollectionMigrationInfo
                {
                    CollectionName = collectionName,
                    CurrentVersion = currentVersion,
                    TargetVersion = targetVersion,
                    MigratorAvailable = migratorAvailable
                });
            }
        }

        // Also check for new collections that don't exist in snapshot
        // (This would indicate schema additions, not necessarily migrations)

        var migrationRequired = collectionsToMigrate.Count > 0;
        var allMigratorsAvailable = collectionsToMigrate.All(c => c.MigratorAvailable);

        var summary = migrationRequired
            ? allMigratorsAvailable
                ? $"Snapshot requires migration: {collectionsToMigrate.Count} collection(s) can be migrated in-place"
                : $"Snapshot requires migration: {collectionsToMigrate.Count} collection(s) need updates ({collectionsToMigrate.Count(c => !c.MigratorAvailable)} require rebuild)"
            : "Snapshot is up to date";

        _logger?.LogDebug(
            "Checked snapshot {SnapshotId}: {MigrationRequired}, {CollectionCount} collections to migrate",
            snapshot.Id,
            migrationRequired,
            collectionsToMigrate.Count);

        return Task.FromResult(new SnapshotMigrationCheckResult
        {
            MigrationRequired = migrationRequired,
            CollectionsToMigrate = collectionsToMigrate,
            Summary = summary
        });
    }

    /// <inheritdoc />
    public async Task<SnapshotMigrationResult> LoadAndMigrateAsync(
        string snapshotId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(snapshotId))
        {
            throw new ArgumentNullException(nameof(snapshotId));
        }

        try
        {
            // Check if we have a migration chain configured
            if (_collectionMigrationChain == null)
            {
                _logger?.LogInformation(
                    "Snapshot migration requested for {SnapshotId}. " +
                    "No collection migration chain configured - recommending rebuild from events.",
                    snapshotId);

                return new SnapshotMigrationResult
                {
                    Success = false,
                    ErrorMessage = "No collection migration chain configured. Use RebuildFromEventsAsync instead.",
                    ShouldRebuildFromEvents = true
                };
            }

            // Load and decompress the snapshot
            await using var compressedStream = await _snapshotStore.LoadSnapshotAsync(snapshotId, cancellationToken);

            if (compressedStream == null || compressedStream == Stream.Null)
            {
                return new SnapshotMigrationResult
                {
                    Success = false,
                    ErrorMessage = $"Snapshot {snapshotId} not found.",
                    ShouldRebuildFromEvents = true
                };
            }

            // Decompress the snapshot payload
            var compressor = new SnapshotCompressor();
            using var decompressedStream = new MemoryStream();
            await compressor.DecompressAsync(compressedStream, decompressedStream, cancellationToken);
            decompressedStream.Position = 0;

            // Parse the snapshot data as JSON
            var snapshotData = await System.Text.Json.JsonSerializer.DeserializeAsync<SnapshotPayload>(
                decompressedStream, cancellationToken: cancellationToken);

            if (snapshotData == null)
            {
                return new SnapshotMigrationResult
                {
                    Success = false,
                    ErrorMessage = "Failed to deserialize snapshot payload.",
                    ShouldRebuildFromEvents = true
                };
            }

            // Migrate each collection
            var migratedCollections = new List<CollectionMigrationInfo>();
            var migratedData = new Dictionary<string, object>();
            var allMigrated = true;

            foreach (var (collectionName, collectionData) in snapshotData.Collections)
            {
                var currentVersion = snapshotData.SchemaVersions.GetValueOrDefault(collectionName, 1);
                var targetVersion = _versionProvider.GetEntityVersion(collectionName);

                if (currentVersion >= targetVersion)
                {
                    // No migration needed, keep original data
                    migratedData[collectionName] = collectionData;
                    continue;
                }

                // Check if migration path exists
                if (!_collectionMigrationChain.CanMigrate(collectionName, currentVersion, targetVersion))
                {
                    _logger?.LogWarning(
                        "No migration path available for {Collection} v{From} → v{To}",
                        collectionName, currentVersion, targetVersion);

                    allMigrated = false;
                    migratedCollections.Add(new CollectionMigrationInfo
                    {
                        CollectionName = collectionName,
                        CurrentVersion = currentVersion,
                        TargetVersion = targetVersion,
                        MigratorAvailable = false
                    });
                    continue;
                }

                // Convert collection data to JsonDocuments and migrate
                var entities = ConvertToJsonDocuments(collectionData);
                var migratedEntities = _collectionMigrationChain.MigrateCollection(
                    collectionName, currentVersion, targetVersion, entities);

                migratedData[collectionName] = ConvertFromJsonDocuments(migratedEntities);

                migratedCollections.Add(new CollectionMigrationInfo
                {
                    CollectionName = collectionName,
                    CurrentVersion = currentVersion,
                    TargetVersion = targetVersion,
                    MigratorAvailable = true
                });

                _logger?.LogInformation(
                    "Migrated collection {Collection} from v{From} to v{To}",
                    collectionName, currentVersion, targetVersion);
            }

            if (!allMigrated)
            {
                return new SnapshotMigrationResult
                {
                    Success = false,
                    ErrorMessage = "Some collections could not be migrated. Recommend rebuild from events.",
                    ShouldRebuildFromEvents = true,
                    MigratedCollections = migratedCollections
                };
            }

            _logger?.LogInformation(
                "Successfully migrated snapshot {SnapshotId}: {Count} collection(s) migrated",
                snapshotId, migratedCollections.Count);

            return new SnapshotMigrationResult
            {
                Success = true,
                MigratedData = migratedData,
                MigratedCollections = migratedCollections
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to load and migrate snapshot {SnapshotId}", snapshotId);
            return new SnapshotMigrationResult
            {
                Success = false,
                ErrorMessage = ex.Message,
                ShouldRebuildFromEvents = true
            };
        }
    }

    private static IEnumerable<System.Text.Json.JsonDocument> ConvertToJsonDocuments(object collectionData)
    {
        if (collectionData is System.Text.Json.JsonElement jsonElement)
        {
            if (jsonElement.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                foreach (var item in jsonElement.EnumerateArray())
                {
                    yield return System.Text.Json.JsonDocument.Parse(item.GetRawText());
                }
            }
        }
        else if (collectionData is IEnumerable<object> enumerable)
        {
            foreach (var item in enumerable)
            {
                var json = System.Text.Json.JsonSerializer.Serialize(item);
                yield return System.Text.Json.JsonDocument.Parse(json);
            }
        }
    }

    private static List<System.Text.Json.JsonElement> ConvertFromJsonDocuments(
        IEnumerable<System.Text.Json.JsonDocument> documents)
    {
        return documents.Select(d => d.RootElement.Clone()).ToList();
    }

    /// <summary>
    /// Internal representation of snapshot payload for migration.
    /// </summary>
    private sealed class SnapshotPayload
    {
        public Dictionary<string, object> Collections { get; set; } = new();
        public Dictionary<string, int> SchemaVersions { get; set; } = new();
    }

    /// <inheritdoc />
    public async Task<WorldSnapshot> RebuildFromEventsAsync(
        string worldId,
        CanonicalTick targetTick,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(worldId))
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        _logger?.LogInformation(
            "Rebuilding snapshot for world {WorldId} at tick {Tick} from events",
            worldId,
            targetTick.Value);

        // Use the reconstructor to replay events and rebuild state
        var reconstructed = await _reconstructor.ReconstructAtTickAsync(
            worldId,
            targetTick,
            new ReconstructionOptions
            {
                Persist = false,
                VerifyHashes = true
            },
            cancellationToken).ConfigureAwait(false);

        // Build collection schema versions using the version provider
        var collectionSchemaVersions = new Dictionary<string, int>();

        // We'd need to know which collections exist in the reconstructed state
        // For now, we'll create an empty snapshot metadata
        // In a full implementation, we'd enumerate the collections from the state

        var snapshot = new WorldSnapshot
        {
            Id = $"snapshot_{worldId}_{targetTick.Value}",
            WorldId = worldId,
            Tick = targetTick,
            CreatedAt = DateTimeOffset.UtcNow,
            LastEventHash = string.Empty, // Would need event store to compute
            EventCount = reconstructed.EventsReplayed,
            CollectionHashes = new Dictionary<string, string>(), // Would need collection hasher
            Type = SnapshotType.Full,
            CompressedSizeBytes = 0, // Not compressed in this path
            SimWorldVersion = _versionProvider.ApplicationVersion,
            CollectionSchemaVersions = collectionSchemaVersions
        };

        _logger?.LogInformation(
            "Rebuilt snapshot {SnapshotId} with {EventCount} events replayed",
            snapshot.Id,
            reconstructed.EventsReplayed);

        return snapshot;
    }
}
