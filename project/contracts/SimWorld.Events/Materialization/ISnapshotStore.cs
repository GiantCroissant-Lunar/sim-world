using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Events.Materialization.Models;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Events.Materialization;

/// <summary>
/// Abstraction for persisting and loading world state snapshots.
/// </summary>
public interface ISnapshotStore
{
    /// <summary>
    /// Saves a compressed snapshot of world state at the specified tick.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="tick">Canonical tick the snapshot represents.</param>
    /// <param name="compressedState">Compressed snapshot payload.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task SaveSnapshotAsync(
        string worldId,
        CanonicalTick tick,
        Stream compressedState,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the nearest snapshot at or before the specified tick.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="targetTick">Target tick for reconstruction.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<WorldSnapshot?> GetNearestSnapshotAsync(
        string worldId,
        CanonicalTick targetTick,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads the compressed snapshot payload for the specified snapshot.
    /// </summary>
    /// <param name="snapshotId">Identifier of the snapshot.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<Stream> LoadSnapshotAsync(
        string snapshotId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists metadata for all snapshots associated with the specified world.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<IReadOnlyList<WorldSnapshot>> ListSnapshotsAsync(
        string worldId,
        CancellationToken cancellationToken = default);
}
