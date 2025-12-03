using System;
using System.Collections.Generic;
using System.Text.Json;
using SimWorld.Core.Events.Migration;
using SimWorld.Core.Events.Versioning;

namespace SimWorld.EventSourcing.Migration;

/// <summary>
/// Orchestrates sequential migrations from one schema version to another.
/// </summary>
public sealed class MigrationChain
{
    private readonly Dictionary<(string EventType, int FromVersion, int ToVersion), IEventMigrator> _migrators = new();

    /// <summary>
    /// Registers a migrator in the chain.
    /// </summary>
    /// <param name="migrator">The migrator to register.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="migrator"/> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when a migrator for the same event type and version range is already registered.</exception>
    public void Register(IEventMigrator migrator)
    {
        if (migrator is null)
        {
            throw new ArgumentNullException(nameof(migrator));
        }

        var key = (migrator.EventType, migrator.FromVersion, migrator.ToVersion);

        if (_migrators.ContainsKey(key))
        {
            throw new InvalidOperationException(
                $"Migrator for {migrator.EventType} v{migrator.FromVersion} → v{migrator.ToVersion} is already registered.");
        }

        _migrators[key] = migrator;
    }

    /// <summary>
    /// Migrates a payload to the latest schema version.
    /// </summary>
    /// <param name="eventType">The event type.</param>
    /// <param name="fromVersion">The current schema version of the payload.</param>
    /// <param name="payload">The payload to migrate.</param>
    /// <param name="registry">Schema registry to determine the latest version.</param>
    /// <returns>The migrated payload at the latest schema version.</returns>
    /// <exception cref="ArgumentNullException">Thrown when required arguments are null.</exception>
    /// <exception cref="MigrationException">Thrown when migration fails or a required migrator is missing.</exception>
    public JsonDocument MigrateToLatest(
        string eventType,
        int fromVersion,
        JsonDocument payload,
        EventSchemaRegistry registry)
    {
        if (string.IsNullOrWhiteSpace(eventType))
        {
            throw new ArgumentNullException(nameof(eventType));
        }

        if (payload is null)
        {
            throw new ArgumentNullException(nameof(payload));
        }

        if (registry is null)
        {
            throw new ArgumentNullException(nameof(registry));
        }

        int latestVersion = registry.GetLatestVersion(eventType);

        // If no schema is registered or we're already at the latest, return as-is
        if (latestVersion == 0 || fromVersion == latestVersion)
        {
            return payload;
        }

        // If somehow we're ahead of the latest registered version, return as-is
        if (fromVersion > latestVersion)
        {
            return payload;
        }

        var current = payload;
        int currentVersion = fromVersion;

        while (currentVersion < latestVersion)
        {
            int nextVersion = currentVersion + 1;
            var key = (eventType, currentVersion, nextVersion);

            if (!_migrators.TryGetValue(key, out var migrator))
            {
                throw new MigrationException(
                    $"No migrator found for {eventType} v{currentVersion} → v{nextVersion}")
                {
                    EventType = eventType,
                    FromVersion = currentVersion,
                    ToVersion = nextVersion
                };
            }

            try
            {
                current = migrator.Migrate(current);
                currentVersion = nextVersion;
            }
            catch (Exception ex) when (ex is not MigrationException)
            {
                throw new MigrationException(
                    $"Migration failed for {eventType} v{currentVersion} → v{nextVersion}: {ex.Message}",
                    ex)
                {
                    EventType = eventType,
                    FromVersion = currentVersion,
                    ToVersion = nextVersion
                };
            }
        }

        return current;
    }

    /// <summary>
    /// Gets the number of registered migrators.
    /// </summary>
    public int Count => _migrators.Count;
}
