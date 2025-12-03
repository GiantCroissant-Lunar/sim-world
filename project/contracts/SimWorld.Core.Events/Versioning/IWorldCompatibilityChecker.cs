namespace SimWorld.Core.Events.Versioning;

/// <summary>
/// Service for checking world compatibility with the current Sim-World version.
/// See RFC-011 for versioning and migration strategy.
/// </summary>
public interface IWorldCompatibilityChecker
{
    /// <summary>
    /// Checks the compatibility of a world with the current Sim-World version.
    /// </summary>
    /// <param name="metadata">The world metadata to check.</param>
    /// <returns>Compatibility assessment result.</returns>
    CompatibilityResult CheckCompatibility(WorldMetadata metadata);

    /// <summary>
    /// Gets detailed compatibility information for a world, including
    /// which event types need migration and their severity.
    /// </summary>
    /// <param name="metadata">The world metadata to analyze.</param>
    /// <returns>Detailed compatibility report.</returns>
    CompatibilityReport GetDetailedReport(WorldMetadata metadata);
}

/// <summary>
/// Result of a compatibility check.
/// </summary>
public sealed record CompatibilityResult
{
    /// <summary>
    /// The overall compatibility level.
    /// </summary>
    public required Compatibility Compatibility { get; init; }

    /// <summary>
    /// Human-readable summary of the compatibility status.
    /// </summary>
    public required string Summary { get; init; }

    /// <summary>
    /// Whether the world can be loaded (FullyCompatible or MigrationRequired).
    /// </summary>
    public bool CanLoad => Compatibility != Compatibility.Incompatible;

    /// <summary>
    /// Whether migration is needed before optimal operation.
    /// </summary>
    public bool NeedsMigration => Compatibility == Compatibility.MigrationRequired;
}

/// <summary>
/// Detailed compatibility report showing per-event-type migration status.
/// </summary>
public sealed record CompatibilityReport
{
    /// <summary>
    /// The overall compatibility level.
    /// </summary>
    public required Compatibility Compatibility { get; init; }

    /// <summary>
    /// The Sim-World version that created this world.
    /// </summary>
    public required string CreatedWithVersion { get; init; }

    /// <summary>
    /// The current Sim-World version.
    /// </summary>
    public required string CurrentVersion { get; init; }

    /// <summary>
    /// Per-event-type migration details.
    /// </summary>
    public required IReadOnlyList<EventTypeMigrationInfo> EventTypes { get; init; }

    /// <summary>
    /// Per-entity-collection migration details.
    /// </summary>
    public required IReadOnlyList<EntityCollectionMigrationInfo> EntityCollections { get; init; }

    /// <summary>
    /// Total number of event types requiring migration.
    /// </summary>
    public int EventTypesRequiringMigration => EventTypes.Count(e => e.RequiresMigration);

    /// <summary>
    /// Total number of entity collections requiring migration.
    /// </summary>
    public int EntityCollectionsRequiringMigration => EntityCollections.Count(e => e.RequiresMigration);
}

/// <summary>
/// Migration information for a specific event type.
/// </summary>
public sealed record EventTypeMigrationInfo
{
    /// <summary>
    /// The event type name.
    /// </summary>
    public required string EventType { get; init; }

    /// <summary>
    /// Current schema version in the world.
    /// </summary>
    public required int CurrentVersion { get; init; }

    /// <summary>
    /// Latest available schema version.
    /// </summary>
    public required int LatestVersion { get; init; }

    /// <summary>
    /// Whether migration is required for this event type.
    /// </summary>
    public bool RequiresMigration => CurrentVersion < LatestVersion;

    /// <summary>
    /// The most severe change level between current and latest versions.
    /// </summary>
    public required SchemaChangeSeverity Severity { get; init; }

    /// <summary>
    /// Number of migration steps required.
    /// </summary>
    public int MigrationSteps => LatestVersion - CurrentVersion;
}

/// <summary>
/// Migration information for a specific entity collection.
/// </summary>
public sealed record EntityCollectionMigrationInfo
{
    /// <summary>
    /// The entity collection name.
    /// </summary>
    public required string CollectionName { get; init; }

    /// <summary>
    /// Current schema version in the world.
    /// </summary>
    public required int CurrentVersion { get; init; }

    /// <summary>
    /// Latest available schema version.
    /// </summary>
    public required int LatestVersion { get; init; }

    /// <summary>
    /// Whether migration is required for this collection.
    /// </summary>
    public bool RequiresMigration => CurrentVersion < LatestVersion;

    /// <summary>
    /// The most severe change level between current and latest versions.
    /// </summary>
    public required SchemaChangeSeverity Severity { get; init; }
}
