using System.Collections.Generic;

namespace SimWorld.Events.Versioning;

/// <summary>
/// Metadata about a world's creation version and schema compatibility.
/// </summary>
public sealed record WorldMetadata
{
    /// <summary>
    /// The world identifier.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Sim-World version that created this world (e.g., "1.2.0").
    /// </summary>
    public required string CreatedWithVersion { get; init; }

    /// <summary>
    /// Schema versions used for each event type.
    /// Key: EventType, Value: Schema version number.
    /// </summary>
    public required Dictionary<string, int> EventSchemaVersions { get; init; }

    /// <summary>
    /// Schema versions used for materialized entity collections.
    /// Key: Collection name, Value: Schema version number.
    /// </summary>
    public required Dictionary<string, int> EntitySchemaVersions { get; init; }

    /// <summary>
    /// History of migrations applied to this world.
    /// </summary>
    public required IReadOnlyList<MigrationRecord> MigrationHistory { get; init; }
}
