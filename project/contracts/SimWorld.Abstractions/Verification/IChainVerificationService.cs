using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Abstractions.Verification;

/// <summary>
/// High-level service for verifying hash chains and computing proofs
/// over world event streams.
/// </summary>
public interface IChainVerificationService
{
    /// <summary>
    /// Verifies all domain hash chains for the specified world and returns
    /// an aggregate result describing the outcome.
    /// </summary>
    /// <param name="worldId">Identifier of the world to verify.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A <see cref="ChainVerificationResult"/> describing the outcome.</returns>
    Task<ChainVerificationResult> VerifyWorldAsync(
        string worldId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies a single event against its predecessor in the same world.
    /// </summary>
    /// <param name="worldId">Identifier of the world the event belongs to.</param>
    /// <param name="eventId">Identifier of the event to verify.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>
    /// <c>true</c> if the event's previous hash linkage and stored hash are
    /// consistent; otherwise, <c>false</c>.
    /// </returns>
    Task<bool> VerifyEventAsync(
        string worldId,
        string eventId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates a Merkle-style proof showing how the specified event's domain
    /// hash contributes to the world-level hash. The returned string is
    /// typically a JSON document.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="eventId">Identifier of the event to generate a proof for.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A string representation of the Merkle proof.</returns>
    Task<string> GetMerkleProofAsync(
        string worldId,
        string eventId,
        CancellationToken cancellationToken = default);
}
