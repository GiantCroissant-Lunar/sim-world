namespace SimWorld.Core.Events.Versioning;

/// <summary>
/// Service for migrating world events and entities to the latest schema versions.
/// See RFC-011 for versioning and migration strategy.
/// </summary>
public interface IWorldMigrationService
{
    /// <summary>
    /// Previews the migration without applying changes (dry run).
    /// </summary>
    /// <param name="worldId">The world to preview migration for.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Preview of what would be migrated.</returns>
    Task<MigrationPreview> PreviewMigrationAsync(string worldId, CancellationToken ct = default);

    /// <summary>
    /// Executes the migration for a world.
    /// Note: Per RFC-011 §7, events are immutable. Migration is done at read-time
    /// by projectors. This method migrates materialized views and snapshots.
    /// </summary>
    /// <param name="worldId">The world to migrate.</param>
    /// <param name="options">Migration options.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Result of the migration operation.</returns>
    Task<MigrationResult> MigrateAsync(string worldId, MigrationOptions options, CancellationToken ct = default);

    /// <summary>
    /// Validates a world after migration to ensure integrity.
    /// </summary>
    /// <param name="worldId">The world to validate.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Validation result.</returns>
    Task<MigrationValidationResult> ValidateAsync(string worldId, CancellationToken ct = default);
}

/// <summary>
/// Options for migration execution.
/// </summary>
public sealed record MigrationOptions
{
    /// <summary>
    /// Whether to create a backup before migration.
    /// </summary>
    public bool CreateBackup { get; init; } = true;

    /// <summary>
    /// Whether to validate after migration.
    /// </summary>
    public bool ValidateAfterMigration { get; init; } = true;

    /// <summary>
    /// Specific event types to migrate. If null, migrates all.
    /// </summary>
    public IReadOnlyList<string>? EventTypes { get; init; }

    /// <summary>
    /// Specific entity collections to migrate. If null, migrates all.
    /// </summary>
    public IReadOnlyList<string>? EntityCollections { get; init; }

    /// <summary>
    /// Target version to migrate to. If null, migrates to latest.
    /// </summary>
    public string? TargetVersion { get; init; }
}

/// <summary>
/// Preview of what a migration would do.
/// </summary>
public sealed record MigrationPreview
{
    /// <summary>
    /// The world ID being migrated.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Whether any migration is needed.
    /// </summary>
    public required bool MigrationNeeded { get; init; }

    /// <summary>
    /// Event types that would be affected by projection updates.
    /// </summary>
    public required IReadOnlyList<MigrationPreviewItem> EventTypes { get; init; }

    /// <summary>
    /// Entity collections that would be migrated.
    /// </summary>
    public required IReadOnlyList<MigrationPreviewItem> EntityCollections { get; init; }

    /// <summary>
    /// Estimated time to complete the migration.
    /// </summary>
    public TimeSpan? EstimatedDuration { get; init; }

    /// <summary>
    /// Warnings or notes about the migration.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];
}

/// <summary>
/// Preview item for a single event type or entity collection.
/// </summary>
public sealed record MigrationPreviewItem
{
    /// <summary>
    /// The name of the event type or collection.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Current schema version.
    /// </summary>
    public required int FromVersion { get; init; }

    /// <summary>
    /// Target schema version.
    /// </summary>
    public required int ToVersion { get; init; }

    /// <summary>
    /// Estimated number of items affected.
    /// </summary>
    public long? EstimatedItemCount { get; init; }

    /// <summary>
    /// Severity of the change.
    /// </summary>
    public required SchemaChangeSeverity Severity { get; init; }
}

/// <summary>
/// Result of a migration operation.
/// </summary>
public sealed record MigrationResult
{
    /// <summary>
    /// Whether the migration succeeded.
    /// </summary>
    public required bool Success { get; init; }

    /// <summary>
    /// The world ID that was migrated.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// The migration record documenting what was done.
    /// </summary>
    public MigrationRecord? MigrationRecord { get; init; }

    /// <summary>
    /// Number of events affected by projection updates.
    /// </summary>
    public int EventsReprocessed { get; init; }

    /// <summary>
    /// Number of entities migrated.
    /// </summary>
    public int EntitiesMigrated { get; init; }

    /// <summary>
    /// Time taken to complete the migration.
    /// </summary>
    public TimeSpan Duration { get; init; }

    /// <summary>
    /// Error message if the migration failed.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Path to backup if one was created.
    /// </summary>
    public string? BackupPath { get; init; }
}

/// <summary>
/// Result of post-migration validation.
/// </summary>
public sealed record MigrationValidationResult
{
    /// <summary>
    /// Whether validation passed.
    /// </summary>
    public required bool IsValid { get; init; }

    /// <summary>
    /// The world ID that was validated.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Whether the hash chain is intact.
    /// </summary>
    public required bool HashChainValid { get; init; }

    /// <summary>
    /// Whether all projections are consistent.
    /// </summary>
    public required bool ProjectionsConsistent { get; init; }

    /// <summary>
    /// Whether all entity references are valid.
    /// </summary>
    public required bool ReferencesValid { get; init; }

    /// <summary>
    /// List of validation errors, if any.
    /// </summary>
    public IReadOnlyList<string> Errors { get; init; } = [];

    /// <summary>
    /// List of validation warnings.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];
}
