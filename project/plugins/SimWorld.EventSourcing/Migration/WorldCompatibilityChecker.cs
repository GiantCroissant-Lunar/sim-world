using System.Reflection;
using Microsoft.Extensions.Logging;
using SimWorld.Core.Events.Versioning;

namespace SimWorld.EventSourcing.Migration;

/// <summary>
/// Implementation of world compatibility checking per RFC-011.
/// </summary>
public sealed class WorldCompatibilityChecker : IWorldCompatibilityChecker
{
    private readonly EventSchemaRegistry _registry;
    private readonly ILogger<WorldCompatibilityChecker>? _logger;
    private readonly string _currentVersion;

    /// <summary>
    /// Creates a new WorldCompatibilityChecker.
    /// </summary>
    /// <param name="registry">The event schema registry.</param>
    /// <param name="logger">Optional logger.</param>
    /// <param name="currentVersion">Override for current version (for testing). If null, uses assembly version.</param>
    public WorldCompatibilityChecker(
        EventSchemaRegistry registry,
        ILogger<WorldCompatibilityChecker>? logger = null,
        string? currentVersion = null)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _logger = logger;
        _currentVersion = currentVersion ?? GetAssemblyVersion();
    }

    /// <inheritdoc />
    public CompatibilityResult CheckCompatibility(WorldMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        var report = GetDetailedReport(metadata);

        var summary = report.Compatibility switch
        {
            Compatibility.FullyCompatible =>
                $"World '{metadata.WorldId}' is fully compatible with Sim-World {_currentVersion}.",
            Compatibility.MigrationRequired =>
                $"World '{metadata.WorldId}' requires migration: " +
                $"{report.EventTypesRequiringMigration} event type(s), " +
                $"{report.EntityCollectionsRequiringMigration} collection(s) need updates.",
            Compatibility.Incompatible =>
                $"World '{metadata.WorldId}' is incompatible with Sim-World {_currentVersion}. " +
                $"It was created with version {metadata.CreatedWithVersion}.",
            _ => "Unknown compatibility status."
        };

        return new CompatibilityResult
        {
            Compatibility = report.Compatibility,
            Summary = summary
        };
    }

    /// <inheritdoc />
    public CompatibilityReport GetDetailedReport(WorldMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        var eventTypeInfos = new List<EventTypeMigrationInfo>();
        var entityCollectionInfos = new List<EntityCollectionMigrationInfo>();
        var overallCompatibility = Compatibility.FullyCompatible;
        var anyMigrationRequired = false;

        // Check event types
        foreach (var (eventType, currentVersion) in metadata.EventSchemaVersions)
        {
            var latestVersion = _registry.GetLatestVersion(eventType);

            // If no schema is registered for this event type, assume compatible
            if (latestVersion == 0)
            {
                _logger?.LogDebug("No schema registered for event type {EventType}, assuming compatible", eventType);
                continue;
            }

            var severity = SchemaChangeSeverity.NonBreaking;

            // Check severity of all versions between current and latest
            for (int v = currentVersion + 1; v <= latestVersion; v++)
            {
                var schema = _registry.GetSchema(eventType, v);
                if (schema?.Severity > severity)
                {
                    severity = schema.Severity;
                }
            }

            var info = new EventTypeMigrationInfo
            {
                EventType = eventType,
                CurrentVersion = currentVersion,
                LatestVersion = latestVersion,
                Severity = severity
            };

            eventTypeInfos.Add(info);

            if (info.RequiresMigration)
            {
                anyMigrationRequired = true;

                if (severity == SchemaChangeSeverity.MigrationRequired)
                {
                    _logger?.LogWarning(
                        "Event type {EventType} requires migration from v{Current} to v{Latest} (severity: {Severity})",
                        eventType, currentVersion, latestVersion, severity);
                }
            }
        }

        // Check entity collections
        foreach (var (collection, currentVersion) in metadata.EntitySchemaVersions)
        {
            var latestVersion = _registry.GetLatestEntityVersion(collection);

            // If no schema is registered for this collection, assume compatible
            if (latestVersion == 0)
            {
                _logger?.LogDebug("No schema registered for collection {Collection}, assuming compatible", collection);
                continue;
            }

            var severity = SchemaChangeSeverity.NonBreaking;

            // Check severity of all versions between current and latest
            for (int v = currentVersion + 1; v <= latestVersion; v++)
            {
                var schema = _registry.GetEntitySchema(collection, v);
                if (schema?.Severity > severity)
                {
                    severity = schema.Severity;
                }
            }

            var info = new EntityCollectionMigrationInfo
            {
                CollectionName = collection,
                CurrentVersion = currentVersion,
                LatestVersion = latestVersion,
                Severity = severity
            };

            entityCollectionInfos.Add(info);

            if (info.RequiresMigration)
            {
                anyMigrationRequired = true;

                if (severity == SchemaChangeSeverity.MigrationRequired)
                {
                    _logger?.LogWarning(
                        "Collection {Collection} requires migration from v{Current} to v{Latest} (severity: {Severity})",
                        collection, currentVersion, latestVersion, severity);
                }
            }
        }

        // Determine overall compatibility
        if (anyMigrationRequired)
        {
            overallCompatibility = Compatibility.MigrationRequired;
        }

        // Check for incompatibility (future: check if any required migrations are missing)
        // For now, we assume all migrations are available if they're registered

        return new CompatibilityReport
        {
            Compatibility = overallCompatibility,
            CreatedWithVersion = metadata.CreatedWithVersion,
            CurrentVersion = _currentVersion,
            EventTypes = eventTypeInfos,
            EntityCollections = entityCollectionInfos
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
