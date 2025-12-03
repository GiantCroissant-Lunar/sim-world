using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Storage;

/// <summary>
/// Defines the contract for persisting and retrieving world state snapshots
/// used to accelerate event replay.
/// </summary>
public interface ISnapshotStore
{
    /// <summary>
    /// Persists the specified snapshot to the underlying storage.
    /// Implementations should treat snapshots as immutable once stored.
    /// </summary>
    /// <param name="snapshot">The snapshot to persist.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task SaveSnapshotAsync(WorldSnapshot snapshot, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the snapshot whose tick is less than or equal to the specified
    /// target tick and is closest to it. Returns <c>null</c> if no snapshot
    /// exists for the given world.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="tick">Target simulation tick.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The nearest snapshot at or before the target tick, or <c>null</c> if none exist.</returns>
    Task<WorldSnapshot?> GetNearestSnapshotAsync(string worldId, long tick, CancellationToken cancellationToken = default);
}
