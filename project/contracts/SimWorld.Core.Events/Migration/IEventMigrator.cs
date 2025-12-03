using System.Text.Json;

namespace SimWorld.Core.Events.Migration;

/// <summary>
/// Migrates event payloads from one schema version to another.
/// </summary>
public interface IEventMigrator
{
    /// <summary>
    /// Gets the event type this migrator handles.
    /// </summary>
    string EventType { get; }

    /// <summary>
    /// Gets the source schema version (migrate FROM this version).
    /// </summary>
    int FromVersion { get; }

    /// <summary>
    /// Gets the target schema version (migrate TO this version).
    /// </summary>
    int ToVersion { get; }

    /// <summary>
    /// Migrates the payload from the source version to the target version.
    /// </summary>
    /// <param name="oldPayload">The payload in the old schema version.</param>
    /// <returns>A new <see cref="JsonDocument"/> with the migrated payload.</returns>
    JsonDocument Migrate(JsonDocument oldPayload);
}
