using System;

namespace SimWorld.Core.Events.Versioning;

/// <summary>
/// Records a world rebase operation (complete reconstruction with new schema).
/// This is a last-resort operation for extreme schema changes.
/// </summary>
public sealed record WorldRebaseRecord
{
    /// <summary>
    /// The original world identifier.
    /// </summary>
    public required string OldWorldId { get; init; }

    /// <summary>
    /// The new world identifier after rebase.
    /// </summary>
    public required string NewWorldId { get; init; }

    /// <summary>
    /// Genesis hash of the old world.
    /// </summary>
    public required string OldGenesisHash { get; init; }

    /// <summary>
    /// Genesis hash of the new world (after rebase).
    /// </summary>
    public required string NewGenesisHash { get; init; }

    /// <summary>
    /// When the rebase was performed.
    /// </summary>
    public required DateTimeOffset RebasedAt { get; init; }

    /// <summary>
    /// Reason for the rebase operation.
    /// </summary>
    public required string Reason { get; init; }
}
