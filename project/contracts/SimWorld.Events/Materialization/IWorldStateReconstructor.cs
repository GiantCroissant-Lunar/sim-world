using System.Threading;
using System.Threading.Tasks;
using SimWorld.Events.Materialization.Models;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Events.Materialization;

/// <summary>
/// Service responsible for reconstructing world state at arbitrary ticks
/// using snapshots and event replay.
/// </summary>
public interface IWorldStateReconstructor
{
    /// <summary>
    /// Reconstructs world state at the specified canonical tick.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="targetTick">Target tick to reconstruct.</param>
    /// <param name="options">Optional reconstruction options.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<ReconstructedWorld> ReconstructAtTickAsync(
        string worldId,
        CanonicalTick targetTick,
        ReconstructionOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies that the materialized state for a world matches replayed events
    /// at the latest snapshot or head of the event stream.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<VerificationResult> VerifyStateIntegrityAsync(
        string worldId,
        CancellationToken cancellationToken = default);
}
