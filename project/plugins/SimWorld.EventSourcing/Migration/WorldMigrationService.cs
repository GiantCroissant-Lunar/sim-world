using System.Diagnostics;
using System.Reflection;
using Microsoft.Extensions.Logging;
using SimWorld.Core.Events.Versioning;
using SimWorld.Storage;

namespace SimWorld.EventSourcing.Migration;

/// <summary>
/// Service for migrating world events and entities to the latest schema versions.
/// Implements RFC-011 versioning and migration strategy.
/// </summary>
public sealed class WorldMigrationService : IWorldMigrationService
{
    private readonly IEventStore _eventStore;
    private readonly EventSchemaRegistry _schemaRegistry;
    private readonly MigrationChain _migrationChain;
    private readonly IWorldCompatibilityChecker _compatibilityChecker;
    private readonly IWorldMetadataStore _metadataStore;
    private readonly ILogger<WorldMigrationService>? _logger;
    private readonly string _currentVersion;

    /// <summary>
    /// Creates a new WorldMigrationService.
    /// </summary>
    public WorldMigrationService(
        IEventStore eventStore,
        EventSchemaRegistry schemaRegistry,
        MigrationChain migrationChain,
        IWorldCompatibilityChecker compatibilityChecker,
        IWorldMetadataStore metadataStore,
        ILogger<WorldMigrationService>? logger = null,
        string? currentVersion = null)
    {
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
        _schemaRegistry = schemaRegistry ?? throw new ArgumentNullException(nameof(schemaRegistry));
        _migrationChain = migrationChain ?? throw new ArgumentNullException(nameof(migrationChain));
        _compatibilityChecker = compatibilityChecker ?? throw new ArgumentNullException(nameof(compatibilityChecker));
        _metadataStore = metadataStore ?? throw new ArgumentNullException(nameof(metadataStore));
        _logger = logger;
        _currentVersion = currentVersion ?? GetAssemblyVersion();
    }

    /// <inheritdoc />
    public async Task<MigrationPreview> PreviewMigrationAsync(string worldId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(worldId);

        _logger?.LogInformation("Previewing migration for world {WorldId}", worldId);

        var metadata = await _metadataStore.GetMetadataAsync(worldId, ct).ConfigureAwait(false);
        if (metadata == null)
        {
            return new MigrationPreview
            {
                WorldId = worldId,
                MigrationNeeded = false,
                EventTypes = [],
                EntityCollections = [],
                Warnings = [$"World '{worldId}' not found or has no metadata"]
            };
        }

        var report = _compatibilityChecker.GetDetailedReport(metadata);
        var eventTypeItems = new List<MigrationPreviewItem>();
        var entityCollectionItems = new List<MigrationPreviewItem>();
        var warnings = new List<string>();

        // Build preview items for event types
        foreach (var info in report.EventTypes)
        {
            if (!info.RequiresMigration) continue;

            // Estimate event count by querying the event store
            var events = await _eventStore.GetEventsAsync(worldId, cancellationToken: ct).ConfigureAwait(false);
            var eventCount = events.Count(e => e.EventType == info.EventType && e.SchemaVersion < info.LatestVersion);

            eventTypeItems.Add(new MigrationPreviewItem
            {
                Name = info.EventType,
                FromVersion = info.CurrentVersion,
                ToVersion = info.LatestVersion,
                EstimatedItemCount = eventCount,
                Severity = info.Severity
            });

            // Check if migrator exists for all version steps
            for (int v = info.CurrentVersion; v < info.LatestVersion; v++)
            {
                // We can't directly check migrators, but we can warn if the gap is large
                if (info.LatestVersion - info.CurrentVersion > 3)
                {
                    warnings.Add($"Event type '{info.EventType}' has a large version gap ({info.CurrentVersion} → {info.LatestVersion}). Migration may take longer.");
                }
            }
        }

        // Build preview items for entity collections
        foreach (var info in report.EntityCollections)
        {
            if (!info.RequiresMigration) continue;

            entityCollectionItems.Add(new MigrationPreviewItem
            {
                Name = info.CollectionName,
                FromVersion = info.CurrentVersion,
                ToVersion = info.LatestVersion,
                EstimatedItemCount = null, // Would need to query each collection
                Severity = info.Severity
            });
        }

        var migrationNeeded = eventTypeItems.Count > 0 || entityCollectionItems.Count > 0;

        // Estimate duration (rough heuristic: 1ms per event + 10ms per entity)
        TimeSpan? estimatedDuration = null;
        if (migrationNeeded)
        {
            var totalEvents = eventTypeItems.Sum(i => i.EstimatedItemCount ?? 0);
            var milliseconds = totalEvents * 1 + entityCollectionItems.Count * 100;
            estimatedDuration = TimeSpan.FromMilliseconds(milliseconds);
        }

        return new MigrationPreview
        {
            WorldId = worldId,
            MigrationNeeded = migrationNeeded,
            EventTypes = eventTypeItems,
            EntityCollections = entityCollectionItems,
            EstimatedDuration = estimatedDuration,
            Warnings = warnings
        };
    }

    /// <inheritdoc />
    public async Task<MigrationResult> MigrateAsync(string worldId, MigrationOptions options, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(worldId);
        ArgumentNullException.ThrowIfNull(options);

        var stopwatch = Stopwatch.StartNew();
        _logger?.LogInformation("Starting migration for world {WorldId}", worldId);

        try
        {
            // Get metadata
            var metadata = await _metadataStore.GetMetadataAsync(worldId, ct).ConfigureAwait(false);
            if (metadata == null)
            {
                return new MigrationResult
                {
                    Success = false,
                    WorldId = worldId,
                    ErrorMessage = $"World '{worldId}' not found or has no metadata"
                };
            }

            // Check compatibility
            var report = _compatibilityChecker.GetDetailedReport(metadata);
            if (report.Compatibility == Compatibility.FullyCompatible)
            {
                _logger?.LogInformation("World {WorldId} is already at the latest schema versions", worldId);
                return new MigrationResult
                {
                    Success = true,
                    WorldId = worldId,
                    Duration = stopwatch.Elapsed
                };
            }

            if (report.Compatibility == Compatibility.Incompatible)
            {
                return new MigrationResult
                {
                    Success = false,
                    WorldId = worldId,
                    ErrorMessage = $"World '{worldId}' is incompatible and cannot be migrated automatically"
                };
            }

            // Create backup if requested
            string? backupPath = null;
            if (options.CreateBackup)
            {
                backupPath = await CreateBackupAsync(worldId, ct).ConfigureAwait(false);
                _logger?.LogInformation("Created backup at {BackupPath}", backupPath);
            }

            // Determine which event types to migrate
            var eventTypesToMigrate = options.EventTypes?.ToHashSet()
                ?? report.EventTypes.Where(e => e.RequiresMigration).Select(e => e.EventType).ToHashSet();

            // Per RFC-011 §7: Events are immutable. We migrate at read-time via projectors.
            // This service updates metadata to track which migrations have been applied,
            // allowing projectors to know what versions to expect.

            int eventsReprocessed = 0;
            int entitiesMigrated = 0;
            var migratedEventTypes = new List<string>();

            // Update metadata schema versions to indicate migration readiness
            foreach (var eventTypeInfo in report.EventTypes.Where(e => eventTypesToMigrate.Contains(e.EventType) && e.RequiresMigration))
            {
                _logger?.LogDebug("Marking event type {EventType} as migrated from v{From} to v{To}",
                    eventTypeInfo.EventType, eventTypeInfo.CurrentVersion, eventTypeInfo.LatestVersion);

                migratedEventTypes.Add(eventTypeInfo.EventType);

                // Count events that will be affected when replayed
                var events = await _eventStore.GetEventsAsync(worldId, cancellationToken: ct).ConfigureAwait(false);
                eventsReprocessed += events.Count(e =>
                    e.EventType == eventTypeInfo.EventType &&
                    e.SchemaVersion < eventTypeInfo.LatestVersion);
            }

            // Update entity collection schema versions
            var collectionsToMigrate = options.EntityCollections?.ToHashSet()
                ?? report.EntityCollections.Where(c => c.RequiresMigration).Select(c => c.CollectionName).ToHashSet();

            foreach (var collectionInfo in report.EntityCollections.Where(c => collectionsToMigrate.Contains(c.CollectionName) && c.RequiresMigration))
            {
                _logger?.LogDebug("Marking collection {Collection} as migrated from v{From} to v{To}",
                    collectionInfo.CollectionName, collectionInfo.CurrentVersion, collectionInfo.LatestVersion);

                entitiesMigrated++; // Simplified count
            }

            // Create migration record
            var migrationRecord = new MigrationRecord
            {
                MigratedAt = DateTimeOffset.UtcNow,
                FromVersion = metadata.CreatedWithVersion,
                ToVersion = _currentVersion,
                MigratedEventTypes = migratedEventTypes,
                EventsMigrated = eventsReprocessed
            };

            // Update metadata with new schema versions
            var updatedMetadata = UpdateMetadataSchemaVersions(metadata, report, migrationRecord);
            await _metadataStore.SaveMetadataAsync(updatedMetadata, ct).ConfigureAwait(false);

            _logger?.LogInformation("Migration complete for world {WorldId}: {EventsReprocessed} events, {EntitiesMigrated} collections",
                worldId, eventsReprocessed, entitiesMigrated);

            // Validate if requested
            MigrationValidationResult? validationResult = null;
            if (options.ValidateAfterMigration)
            {
                validationResult = await ValidateAsync(worldId, ct).ConfigureAwait(false);
                if (!validationResult.IsValid)
                {
                    _logger?.LogWarning("Post-migration validation found issues for world {WorldId}: {Errors}",
                        worldId, string.Join(", ", validationResult.Errors));
                }
            }

            stopwatch.Stop();
            return new MigrationResult
            {
                Success = true,
                WorldId = worldId,
                MigrationRecord = migrationRecord,
                EventsReprocessed = eventsReprocessed,
                EntitiesMigrated = entitiesMigrated,
                Duration = stopwatch.Elapsed,
                BackupPath = backupPath
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Migration failed for world {WorldId}", worldId);
            stopwatch.Stop();
            return new MigrationResult
            {
                Success = false,
                WorldId = worldId,
                Duration = stopwatch.Elapsed,
                ErrorMessage = ex.Message
            };
        }
    }

    /// <inheritdoc />
    public async Task<MigrationValidationResult> ValidateAsync(string worldId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(worldId);

        _logger?.LogInformation("Validating world {WorldId} after migration", worldId);

        var errors = new List<string>();
        var warnings = new List<string>();

        // Validate hash chain integrity
        var hashChainValid = await _eventStore.VerifyChainAsync(worldId, cancellationToken: ct).ConfigureAwait(false);
        if (!hashChainValid)
        {
            errors.Add("Hash chain integrity check failed");
        }

        // Validate projections consistency (would need projection service)
        // For now, we assume projections are consistent if hash chain is valid
        var projectionsConsistent = hashChainValid;

        // Validate entity references (would need to query collections)
        // For now, we assume references are valid
        var referencesValid = true;

        // Get metadata and check for schema version consistency
        var metadata = await _metadataStore.GetMetadataAsync(worldId, ct).ConfigureAwait(false);
        if (metadata != null)
        {
            // Check that all event types in the store have registered schemas
            var events = await _eventStore.GetEventsAsync(worldId, cancellationToken: ct).ConfigureAwait(false);
            var eventTypes = events.Select(e => e.EventType).Distinct();

            foreach (var eventType in eventTypes)
            {
                var latestVersion = _schemaRegistry.GetLatestVersion(eventType);
                if (latestVersion == 0)
                {
                    warnings.Add($"Event type '{eventType}' has no registered schema");
                }
            }
        }

        var isValid = errors.Count == 0;

        return new MigrationValidationResult
        {
            IsValid = isValid,
            WorldId = worldId,
            HashChainValid = hashChainValid,
            ProjectionsConsistent = projectionsConsistent,
            ReferencesValid = referencesValid,
            Errors = errors,
            Warnings = warnings
        };
    }

    private async Task<string> CreateBackupAsync(string worldId, CancellationToken ct)
    {
        // Create a simple backup by serializing metadata
        // In a full implementation, this would backup the entire world state
        var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMdd_HHmmss");
        var backupPath = Path.Combine(Path.GetTempPath(), $"sim-world-backup_{worldId}_{timestamp}.json");

        var metadata = await _metadataStore.GetMetadataAsync(worldId, ct).ConfigureAwait(false);
        if (metadata != null)
        {
            var json = System.Text.Json.JsonSerializer.Serialize(metadata, new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true
            });
            await File.WriteAllTextAsync(backupPath, json, ct).ConfigureAwait(false);
        }

        return backupPath;
    }

    private WorldMetadata UpdateMetadataSchemaVersions(
        WorldMetadata metadata,
        CompatibilityReport report,
        MigrationRecord migrationRecord)
    {
        // Update event schema versions to latest
        var updatedEventVersions = new Dictionary<string, int>(metadata.EventSchemaVersions);
        foreach (var info in report.EventTypes.Where(e => e.RequiresMigration))
        {
            updatedEventVersions[info.EventType] = info.LatestVersion;
        }

        // Update entity schema versions to latest
        var updatedEntityVersions = new Dictionary<string, int>(metadata.EntitySchemaVersions);
        foreach (var info in report.EntityCollections.Where(c => c.RequiresMigration))
        {
            updatedEntityVersions[info.CollectionName] = info.LatestVersion;
        }

        // Add migration record to history
        var migrationHistory = new List<MigrationRecord>(metadata.MigrationHistory) { migrationRecord };

        return metadata with
        {
            EventSchemaVersions = updatedEventVersions,
            EntitySchemaVersions = updatedEntityVersions,
            MigrationHistory = migrationHistory
        };
    }

    private static string GetAssemblyVersion()
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        return version != null
            ? $"{version.Major}.{version.Minor}.{version.Build}"
            : "0.0.0";
    }
}
