using System;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Events.Materialization.Models;

/// <summary>
/// Provides snapshot policy evaluation context.
/// </summary>
public sealed record SnapshotContext
{
    /// <summary>
    /// Number of events processed since the last snapshot was taken.
    /// </summary>
    public required int EventsSinceLastSnapshot { get; init; }

    /// <summary>
    /// Canonical tick of the last snapshot taken for this world.
    /// </summary>
    public required CanonicalTick LastSnapshotTick { get; init; }

    /// <summary>
    /// Elapsed real-world time since the last snapshot was taken.
    /// </summary>
    public required TimeSpan TimeSinceLastSnapshot { get; init; }
}
