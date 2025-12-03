using System;
using SimWorld.Abstractions;
using SimWorld.Core.Events.Materialization.Models;

namespace SimWorld.Core.Events.Materialization;

/// <summary>
/// Defines the policy for when snapshots should be taken during projection.
/// </summary>
public interface ISnapshotPolicy
{
    /// <summary>
    /// Determines whether a snapshot should be taken after the specified event.
    /// </summary>
    /// <param name="evt">The event that was just applied.</param>
    /// <param name="context">Snapshot policy context.</param>
    /// <returns><c>true</c> if a snapshot should be taken; otherwise, <c>false</c>.</returns>
    bool ShouldSnapshot(WorldEvent evt, SnapshotContext context);
}
