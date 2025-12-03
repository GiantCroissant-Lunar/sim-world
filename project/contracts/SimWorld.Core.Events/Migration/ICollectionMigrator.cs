using System.Text.Json;

namespace SimWorld.Core.Events.Migration;

/// <summary>
/// Interface for migrating snapshot collection data from one schema version to another.
/// Used for in-place snapshot migration per RFC-011.
/// </summary>
public interface ICollectionMigrator
{
    /// <summary>
    /// The collection name this migrator handles (e.g., "species", "settlements").
    /// </summary>
    string CollectionName { get; }

    /// <summary>
    /// Source version (migrate FROM this version).
    /// </summary>
    int FromVersion { get; }

    /// <summary>
    /// Target version (migrate TO this version).
    /// </summary>
    int ToVersion { get; }

    /// <summary>
    /// Migrates a collection of entities from the source version to the target version.
    /// </summary>
    /// <param name="entities">Collection of entities as JSON documents.</param>
    /// <returns>Migrated entities as JSON documents.</returns>
    IEnumerable<JsonDocument> MigrateCollection(IEnumerable<JsonDocument> entities);

    /// <summary>
    /// Migrates a single entity from the source version to the target version.
    /// </summary>
    /// <param name="entity">Entity as JSON document.</param>
    /// <returns>Migrated entity as JSON document.</returns>
    JsonDocument MigrateEntity(JsonDocument entity);
}
