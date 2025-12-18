using System;
using System.Collections.Generic;

namespace SimWorld.Events.Versioning;

/// <summary>
/// Records a migration that was applied to a world.
/// </summary>
public sealed record MigrationRecord
{
    /// <summary>
    /// When this migration was applied.
    /// </summary>
    public required DateTimeOffset MigratedAt { get; init; }

    /// <summary>
    /// The Sim-World version before migration.
    /// </summary>
    public required string FromVersion { get; init; }

    /// <summary>
    /// The Sim-World version after migration.
    /// </summary>
    public required string ToVersion { get; init; }

    /// <summary>
    /// Event types that were migrated.
    /// </summary>
    public required IReadOnlyList<string> MigratedEventTypes { get; init; }

    /// <summary>
    /// Total number of events migrated.
    /// </summary>
    public required int EventsMigrated { get; init; }
}
