using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Abstractions;

/// <summary>
/// Defines the contract for an append-only event store that maintains a hash-chained
/// log of <see cref="WorldEvent"/> instances for each world.
/// </summary>
public interface IEventStore
{
    /// <summary>
    /// Appends a new world event to the store, computing and setting its hash and previous hash
    /// as part of the operation.
    /// </summary>
    /// <param name="event">The event to append. The implementation is responsible for populating the <see cref="WorldEvent.Hash"/> and <see cref="WorldEvent.PreviousHash"/> values.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The persisted event, including computed hash information.</returns>
    Task<WorldEvent> AppendEvent(WorldEvent @event, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the last event appended for the specified world, if any.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The most recently appended event for the world, or <c>null</c> if none exist.</returns>
    Task<WorldEvent?> GetLastEvent(string worldId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Queries events for a world using the specified filter criteria.
    /// </summary>
    /// <param name="query">Query parameters describing which events to return.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A read-only list of events matching the query, ordered by tick and then by recorded time.</returns>
    Task<IReadOnlyList<WorldEvent>> QueryEvents(EventQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies the hash chain integrity for all events in the specified world.
    /// </summary>
    /// <param name="worldId">Identifier of the world whose chain should be verified.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A <see cref="HashChainVerificationResult"/> describing the outcome of verification.</returns>
    Task<HashChainVerificationResult> VerifyIntegrity(string worldId, CancellationToken cancellationToken = default);
}
