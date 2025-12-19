using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Events.Materialization.Models;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Events.Materialization;

/// <summary>
/// Computes hashes over materialized state collections and verifies
/// consistency between snapshots and replayed events.
/// </summary>
public interface IStateVerifier
{
    /// <summary>
    /// Computes a deterministic hash for the specified collection's current state.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="collection">Collection name.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<string> ComputeCollectionHashAsync(
        string worldId,
        string collection,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies that replaying events up to the specified tick produces the
    /// expected collection hashes.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="tick">Canonical tick to verify at.</param>
    /// <param name="expectedHashes">Expected collection hashes keyed by collection name.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<VerificationResult> VerifyReplayConsistencyAsync(
        string worldId,
        CanonicalTick tick,
        Dictionary<string, string> expectedHashes,
        CancellationToken cancellationToken = default);
}
