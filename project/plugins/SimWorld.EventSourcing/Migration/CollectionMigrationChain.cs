using System.Text.Json;
using SimWorld.Core.Events.Migration;

namespace SimWorld.EventSourcing.Migration;

/// <summary>
/// Registry and chain for collection migrators.
/// Handles finding and chaining collection migrators for snapshot migration.
/// </summary>
public sealed class CollectionMigrationChain
{
    private readonly Dictionary<(string, int, int), ICollectionMigrator> _migrators = new();

    /// <summary>
    /// Registers a collection migrator.
    /// </summary>
    /// <param name="migrator">The migrator to register.</param>
    /// <exception cref="ArgumentNullException">Thrown when migrator is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when a migrator for the same collection and versions already exists.</exception>
    public void Register(ICollectionMigrator migrator)
    {
        ArgumentNullException.ThrowIfNull(migrator);

        var key = (migrator.CollectionName, migrator.FromVersion, migrator.ToVersion);

        if (_migrators.ContainsKey(key))
        {
            throw new InvalidOperationException(
                $"Migrator for {migrator.CollectionName} v{migrator.FromVersion} → v{migrator.ToVersion} already registered.");
        }

        _migrators[key] = migrator;
    }

    /// <summary>
    /// Checks if a migration path exists from one version to another for a collection.
    /// </summary>
    /// <param name="collectionName">Collection name.</param>
    /// <param name="fromVersion">Source version.</param>
    /// <param name="toVersion">Target version.</param>
    /// <returns>True if a complete migration path exists.</returns>
    public bool CanMigrate(string collectionName, int fromVersion, int toVersion)
    {
        if (fromVersion >= toVersion)
            return true;

        var currentVersion = fromVersion;
        while (currentVersion < toVersion)
        {
            var nextVersion = currentVersion + 1;
            var key = (collectionName, currentVersion, nextVersion);
            if (!_migrators.ContainsKey(key))
                return false;
            currentVersion = nextVersion;
        }

        return true;
    }

    /// <summary>
    /// Gets the migration path for a collection.
    /// </summary>
    /// <param name="collectionName">Collection name.</param>
    /// <param name="fromVersion">Source version.</param>
    /// <param name="toVersion">Target version.</param>
    /// <returns>Ordered list of migrators to apply, or empty if no migration needed or path unavailable.</returns>
    public IReadOnlyList<ICollectionMigrator> GetMigrationPath(string collectionName, int fromVersion, int toVersion)
    {
        if (fromVersion >= toVersion)
            return Array.Empty<ICollectionMigrator>();

        var path = new List<ICollectionMigrator>();
        var currentVersion = fromVersion;

        while (currentVersion < toVersion)
        {
            var nextVersion = currentVersion + 1;
            var key = (collectionName, currentVersion, nextVersion);

            if (!_migrators.TryGetValue(key, out var migrator))
            {
                return Array.Empty<ICollectionMigrator>(); // Incomplete path
            }

            path.Add(migrator);
            currentVersion = nextVersion;
        }

        return path;
    }

    /// <summary>
    /// Migrates a collection of entities through the entire migration chain.
    /// </summary>
    /// <param name="collectionName">Collection name.</param>
    /// <param name="fromVersion">Source version.</param>
    /// <param name="toVersion">Target version.</param>
    /// <param name="entities">Entities to migrate.</param>
    /// <returns>Migrated entities.</returns>
    /// <exception cref="MigrationException">Thrown when migration path is unavailable.</exception>
    public IEnumerable<JsonDocument> MigrateCollection(
        string collectionName,
        int fromVersion,
        int toVersion,
        IEnumerable<JsonDocument> entities)
    {
        if (fromVersion >= toVersion)
            return entities;

        var path = GetMigrationPath(collectionName, fromVersion, toVersion);
        if (path.Count == 0)
        {
            throw new MigrationException(
                $"No migration path available for {collectionName} v{fromVersion} → v{toVersion}");
        }

        var current = entities;
        foreach (var migrator in path)
        {
            current = migrator.MigrateCollection(current);
        }

        return current;
    }

    /// <summary>
    /// Migrates a single entity through the entire migration chain.
    /// </summary>
    /// <param name="collectionName">Collection name.</param>
    /// <param name="fromVersion">Source version.</param>
    /// <param name="toVersion">Target version.</param>
    /// <param name="entity">Entity to migrate.</param>
    /// <returns>Migrated entity.</returns>
    /// <exception cref="MigrationException">Thrown when migration path is unavailable.</exception>
    public JsonDocument MigrateEntity(
        string collectionName,
        int fromVersion,
        int toVersion,
        JsonDocument entity)
    {
        if (fromVersion >= toVersion)
            return entity;

        var path = GetMigrationPath(collectionName, fromVersion, toVersion);
        if (path.Count == 0)
        {
            throw new MigrationException(
                $"No migration path available for {collectionName} v{fromVersion} → v{toVersion}");
        }

        var current = entity;
        foreach (var migrator in path)
        {
            current = migrator.MigrateEntity(current);
        }

        return current;
    }

    /// <summary>
    /// Gets all registered collection names.
    /// </summary>
    public IReadOnlyList<string> GetRegisteredCollections()
    {
        return _migrators.Keys
            .Select(k => k.Item1)
            .Distinct()
            .OrderBy(c => c)
            .ToList();
    }

    /// <summary>
    /// Gets all migrators for a specific collection.
    /// </summary>
    /// <param name="collectionName">Collection name.</param>
    public IReadOnlyList<ICollectionMigrator> GetMigratorsForCollection(string collectionName)
    {
        return _migrators
            .Where(kv => kv.Key.Item1 == collectionName)
            .Select(kv => kv.Value)
            .OrderBy(m => m.FromVersion)
            .ToList();
    }
}
