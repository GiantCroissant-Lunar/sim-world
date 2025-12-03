namespace SimWorld.Core.Events.Versioning;

/// <summary>
/// Provides schema version information for event creation.
/// Centralizes version assignment per RFC-011 to ensure new events
/// are consistently stamped with the correct schema version.
/// </summary>
public interface IEventVersionProvider
{
    /// <summary>
    /// Gets the current schema version to use when creating new events of the specified type.
    /// </summary>
    /// <param name="eventType">The event type (e.g., "Speciation", "Extinction", "Genesis").</param>
    /// <returns>
    /// The schema version number to assign to new events of this type.
    /// Returns 1 if no schema is registered for the event type.
    /// </returns>
    int GetCurrentVersion(string eventType);

    /// <summary>
    /// Gets the current schema version for an entity collection.
    /// </summary>
    /// <param name="collectionName">The collection name (e.g., "species", "settlements").</param>
    /// <returns>
    /// The schema version number for the collection.
    /// Returns 1 if no schema is registered for the collection.
    /// </returns>
    int GetEntityVersion(string collectionName);

    /// <summary>
    /// Gets the Sim-World application version string.
    /// </summary>
    string ApplicationVersion { get; }
}
