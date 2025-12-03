using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Core.Events.Materialization;
using SimWorld.Core.Events.Materialization.Models;
using SimWorld.Time;

namespace SimWorld.Infrastructure.Materialization.Snapshots;

/// <summary>
/// Default implementation of <see cref="ISnapshotPolicy"/> based on
/// RFC-009. Triggers snapshots based on event count, tick interval,
/// or specific high-significance event types.
/// </summary>
public sealed class DefaultSnapshotPolicy : ISnapshotPolicy
{
    /// <summary>
    /// Take a snapshot after this many events since the last snapshot.
    /// </summary>
    public int EventInterval { get; init; } = 10_000;

    /// <summary>
    /// Take a snapshot when the tick difference from the last snapshot
    /// reaches this value.
    /// </summary>
    public long TickInterval { get; init; } = 1_000_000;

    /// <summary>
    /// Event types that always force a snapshot regardless of intervals.
    /// </summary>
    public HashSet<string> ForceSnapshotEvents { get; init; } = new(StringComparer.Ordinal)
    {
        "EpochEnd",
        "PhaseTransition",
        "Cataclysm"
    };

    /// <inheritdoc />
    public bool ShouldSnapshot(WorldEvent evt, SnapshotContext context)
    {
        if (evt is null) throw new ArgumentNullException(nameof(evt));
        if (context is null) throw new ArgumentNullException(nameof(context));

        // Always snapshot on key lifecycle events.
        if (ForceSnapshotEvents.Contains(evt.EventType))
        {
            return true;
        }

        // Snapshot based on number of events since the last snapshot.
        if (context.EventsSinceLastSnapshot >= EventInterval)
        {
            return true;
        }

        // Snapshot based on tick distance from the last snapshot.
        var deltaTicks = evt.Tick - context.LastSnapshotTick.Value;
        if (deltaTicks >= TickInterval)
        {
            return true;
        }

        return false;
    }
}
