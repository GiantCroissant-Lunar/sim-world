using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.EventSourcing.Migration;

namespace SimWorld.Core.Events.Versioning;

/// <summary>
/// Service for loading worlds with automatic compatibility checking and migration.
/// </summary>
/// <remarks>
/// This class has been superseded by <see cref="WorldCompatibilityChecker"/> which provides
/// richer RFC-011 aligned behavior. Consider using <see cref="WorldCompatibilityChecker"/>
/// for new code.
/// </remarks>
[Obsolete("Use WorldCompatibilityChecker for RFC-011 aligned compatibility checking. " +
          "This class will be removed in a future version.")]
public sealed class WorldLoader
{
    private readonly EventSchemaRegistry _schemaRegistry;
    private readonly MigrationChain _migrationChain;

    /// <summary>
    /// Initializes a new instance of the <see cref="WorldLoader"/> class.
    /// </summary>
    /// <param name="schemaRegistry">Registry containing all schema versions.</param>
    /// <param name="migrationChain">Migration chain for upgrading events.</param>
    /// <exception cref="ArgumentNullException">Thrown when required arguments are null.</exception>
    public WorldLoader(EventSchemaRegistry schemaRegistry, MigrationChain migrationChain)
    {
        _schemaRegistry = schemaRegistry ?? throw new ArgumentNullException(nameof(schemaRegistry));
        _migrationChain = migrationChain ?? throw new ArgumentNullException(nameof(migrationChain));
    }

    /// <summary>
    /// Checks the compatibility of a world with the current Sim-World version.
    /// </summary>
    /// <param name="metadata">World metadata containing schema versions.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>Compatibility level of the world.</returns>
    public Task<Compatibility> CheckCompatibilityAsync(
        WorldMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        if (metadata is null)
        {
            throw new ArgumentNullException(nameof(metadata));
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Get current Sim-World version
        var currentVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "0.0.0";

        var result = Compatibility.FullyCompatible;

        // Check schema severity for each event type
        foreach (var (eventType, version) in metadata.EventSchemaVersions)
        {
            var latestVersion = _schemaRegistry.GetLatestVersion(eventType);

            // If we're already at or ahead of the latest, continue
            if (version >= latestVersion)
            {
                continue;
            }

            // Check all versions between current and latest for severity
            for (int v = version + 1; v <= latestVersion; v++)
            {
                var schema = _schemaRegistry.GetSchema(eventType, v);

                if (schema is null)
                {
                    // Missing schema definition - can't guarantee compatibility
                    return Task.FromResult(Compatibility.Incompatible);
                }

                // Check severity
                switch (schema.Severity)
                {
                    case SchemaChangeSeverity.MigrationRequired:
                        result = Compatibility.MigrationRequired;
                        break;

                    case SchemaChangeSeverity.MigrationRecommended:
                        // Only upgrade if we haven't already determined migration is required
                        if (result == Compatibility.FullyCompatible)
                        {
                            result = Compatibility.MigrationRequired;
                        }
                        break;

                    case SchemaChangeSeverity.NonBreaking:
                        // No change needed
                        break;
                }
            }
        }

        // Check entity schema versions
        foreach (var (collectionName, version) in metadata.EntitySchemaVersions)
        {
            var latestVersion = _schemaRegistry.GetLatestEntityVersion(collectionName);

            if (version >= latestVersion)
            {
                continue;
            }

            // If entity schemas are outdated, recommend migration
            if (result == Compatibility.FullyCompatible)
            {
                result = Compatibility.MigrationRequired;
            }
        }

        return Task.FromResult(result);
    }

    /// <summary>
    /// Determines if a specific event type and version can be migrated to the latest version.
    /// </summary>
    /// <param name="eventType">The event type.</param>
    /// <param name="fromVersion">The current version.</param>
    /// <returns><c>true</c> if migration is possible; otherwise, <c>false</c>.</returns>
    public bool CanMigrate(string eventType, int fromVersion)
    {
        if (string.IsNullOrWhiteSpace(eventType))
        {
            return false;
        }

        var latestVersion = _schemaRegistry.GetLatestVersion(eventType);

        // Already at latest
        if (fromVersion >= latestVersion)
        {
            return true;
        }

        // Check if we have migrators for each step
        for (int v = fromVersion; v < latestVersion; v++)
        {
            // This would actually need to check if the migrator exists in the chain
            // For now, we assume if the schema is registered, migration is possible
            var nextSchema = _schemaRegistry.GetSchema(eventType, v + 1);
            if (nextSchema is null)
            {
                return false;
            }
        }

        return true;
    }
}
