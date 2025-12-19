using System;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Events.Materialization.Models;

/// <summary>
/// Tracks projection progress for a specific projector and world.
/// </summary>
public sealed record ProjectionCheckpoint
{
    /// <summary>
    /// Identifier of the projector (for example, "SettlementProjector").
    /// </summary>
    public required string ProjectorId { get; init; }

    /// <summary>
    /// Identifier of the world this checkpoint belongs to.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Last canonical tick successfully processed by this projector.
    /// </summary>
    public required CanonicalTick LastProcessedTick { get; init; }

    /// <summary>
    /// Hash of the last event processed by this projector.
    /// </summary>
    public required string LastProcessedEventHash { get; init; }

    /// <summary>
    /// Real-world timestamp when this checkpoint was updated.
    /// </summary>
    public required DateTimeOffset UpdatedAt { get; init; }
}
