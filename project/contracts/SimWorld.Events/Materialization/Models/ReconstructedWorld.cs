using System;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Events.Materialization.Models;

/// <summary>
/// Describes the result of reconstructing world state at a specific tick.
/// </summary>
public sealed record ReconstructedWorld
{
    /// <summary>
    /// Identifier of the world that was reconstructed.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Canonical tick the reconstructed state represents.
    /// </summary>
    public required CanonicalTick Tick { get; init; }

    /// <summary>
    /// Canonical tick of the snapshot used as the reconstruction starting point.
    /// </summary>
    public required CanonicalTick SnapshotSourceTick { get; init; }

    /// <summary>
    /// Number of events replayed after loading the snapshot.
    /// </summary>
    public required int EventsReplayed { get; init; }

    /// <summary>
    /// Total time taken to reconstruct the world state.
    /// </summary>
    public required TimeSpan ReconstructionTime { get; init; }

    /// <summary>
    /// Read-only accessor for the reconstructed world state.
    /// </summary>
    public required IWorldStateReader State { get; init; }
}
