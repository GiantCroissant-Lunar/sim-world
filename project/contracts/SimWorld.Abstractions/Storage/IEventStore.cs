using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;

namespace SimWorld.Storage;

/// <summary>
/// Defines the contract for an append-only event store that maintains
/// a hash-chained log of <see cref="WorldEvent"/> instances for each world.
/// </summary>
public interface IEventStore
{
    /// <summary>
    /// Appends a new event to the store for the specified world and entity.
    /// The implementation is responsible for computing the hash and previous
    /// hash values and setting them on the persisted event.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="eventType">Type of event being recorded.</param>
    /// <param name="domainLayer">Domain layer that owns the event.</param>
    /// <param name="entityType">Type of the affected entity.</param>
    /// <param name="entityId">Identifier of the affected entity.</param>
    /// <param name="payload">Event-specific payload data.</param>
    /// <param name="tick">Simulation tick when the event occurred.</param>
    /// <param name="causalEventId">Optional identifier of the immediate upstream event that caused this event.</param>
    /// <param name="causalChainId">Optional identifier of the causal chain this event belongs to.</param>
    /// <param name="description">Optional human-readable description of the event.</param>
    /// <param name="significanceScore">Optional significance score for prioritization or summarization.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The persisted <see cref="WorldEvent"/> including computed hash information.</returns>
    Task<WorldEvent> AppendAsync(
        string worldId,
        string eventType,
        string domainLayer,
        string entityType,
        string entityId,
        JsonDocument payload,
        long tick,
        string? causalEventId = null,
        string? causalChainId = null,
        string? description = null,
        int? significanceScore = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves events for a world that match the specified filter criteria.
    /// Implementations must return events ordered by tick ascending and then
    /// by recorded timestamp ascending.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="fromTick">Inclusive lower bound on tick, or <c>null</c> for no lower bound.</param>
    /// <param name="toTick">Inclusive upper bound on tick, or <c>null</c> for no upper bound.</param>
    /// <param name="domainLayer">Optional domain layer filter.</param>
    /// <param name="entityType">Optional entity type filter.</param>
    /// <param name="entityId">Optional entity identifier filter.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A read-only list of events matching the query.</returns>
    Task<IReadOnlyList<WorldEvent>> GetEventsAsync(
        string worldId,
        long? fromTick = null,
        long? toTick = null,
        string? domainLayer = null,
        string? entityType = null,
        string? entityId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the most recent event for the specified world, optionally scoped to a
    /// single domain layer, if any.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="domainLayer">Optional domain layer discriminator. When provided, the latest event for the specified (worldId, domainLayer) tuple is returned.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>
    /// The latest event for the world (or domain layer when specified), or <c>null</c>
    /// if no events exist.
    /// </returns>
    Task<WorldEvent?> GetLatestEventAsync(string worldId, string? domainLayer = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies the hash-chain integrity of events for the specified world.
    /// When a domain layer is specified, only that chain is verified; otherwise,
    /// all domain chains for the world are verified independently.
    /// </summary>
    /// <param name="worldId">Identifier of the world whose chain should be verified.</param>
    /// <param name="domainLayer">Optional domain layer discriminator.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns><c>true</c> if the relevant chain or chains are valid; otherwise, <c>false</c>.</returns>
    Task<bool> VerifyChainAsync(string worldId, string? domainLayer = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the latest event hash for each domain layer in the specified world.
    /// This provides a snapshot of the "chain heads" for all domain chains.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>
    /// A dictionary mapping domain layer names to their latest event hashes.
    /// Returns an empty dictionary if no events exist for the world.
    /// </returns>
    Task<IReadOnlyDictionary<string, string>> GetChainHeadsAsync(
        string worldId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DomainHead>> GetDomainHeadsAsync(
        string worldId,
        long canonicalTick,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Computes a world-level hash that summarizes the current state of all
    /// domain chains for the specified world. This is computed by taking the
    /// latest hash from each domain chain (via <see cref="GetChainHeadsAsync"/>),
    /// sorting by domain name, and combining them into a Merkle-style root.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A deterministic hash representing the aggregate state of the world.</returns>
    Task<string> ComputeWorldHashAsync(string worldId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates and appends a genesis event for the specified world using the
    /// provided seed and parameters. Implementations should enforce that only
    /// a single genesis event exists per world.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="seed">Deterministic seed used to initialize the world.</param>
    /// <param name="parameters">World generation parameters.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The created genesis <see cref="WorldEvent"/>.</returns>
    Task<WorldEvent> CreateGenesisAsync(
        string worldId,
        ulong seed,
        JsonDocument parameters,
        CancellationToken cancellationToken = default);
}
