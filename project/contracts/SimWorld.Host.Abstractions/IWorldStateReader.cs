using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;
using SimWorld.Abstractions;
using SimWorld.Spatial.Abstractions;
using SimWorld.Host.Abstractions.Models;

namespace SimWorld.Host.Abstractions;

/// <summary>
/// Read-only view of world state for UI consumption.
/// This interface is the only contract between Host.Avalonia and the core.
/// </summary>
public interface IWorldStateReader
{
    /// <summary>Get high-level world info.</summary>
    Task<WorldSummary> GetWorldSummaryAsync(string worldId, CancellationToken ct = default);

    /// <summary>Get all regions at a specific tick.</summary>
    Task<IReadOnlyList<RegionView>> GetRegionsAsync(string worldId, long tick, CancellationToken ct = default);

    /// <summary>Get events in a tick range.</summary>
    Task<IReadOnlyList<WorldEventView>> GetEventsAsync(
        string worldId,
        long fromTick,
        long toTick,
        EventFilter? filter = null,
        CancellationToken ct = default);

    /// <summary>Get details for a specific entity.</summary>
    Task<EntityDetails> GetEntityDetailsAsync(string entityId, long? atTick = null, CancellationToken ct = default);

    /// <summary>Get a causal chain starting from an event.</summary>
    Task<CausalChainView> GetCausalChainAsync(string eventId, CancellationToken ct = default);

    /// <summary>Get available snapshots for time travel.</summary>
    Task<IReadOnlyList<SnapshotInfo>> GetSnapshotsAsync(string worldId, CancellationToken ct = default);

    /// <summary>Subscribe to live events (for running simulation).</summary>
    IAsyncEnumerable<WorldEventView> SubscribeToEventsAsync(string worldId, CancellationToken ct = default);

    // ─────────────────────────────────────────────────────────
    // MULTI-WORLD ECS INTROSPECTION (RFC-012)
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Get the list of ECS domain worlds (Physical, Eco, Socio-Cultural).
    /// </summary>
    Task<IReadOnlyList<EcsDomainInfo>> GetEcsDomainsAsync(string worldId, CancellationToken ct = default);

    /// <summary>
    /// Get current tick for a specific ECS domain (domains may have different tick rates).
    /// </summary>
    Task<EcsDomainTick> GetEcsDomainTickAsync(string worldId, string domainName, CancellationToken ct = default);

    /// <summary>
    /// Get state slice for a specific ECS domain at a tick.
    /// </summary>
    Task<EcsDomainState> GetEcsDomainStateAsync(
        string worldId,
        string domainName,
        long? tick = null,
        CancellationToken ct = default);

    /// <summary>
    /// Get synchronization status across all ECS domains.
    /// </summary>
    Task<MultiWorldSyncStatus> GetMultiWorldSyncStatusAsync(string worldId, CancellationToken ct = default);

    // ─────────────────────────────────────────────────────────
    // SCALE & CONSTANTS (RFC-018)
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Get the canonical scale for coordinate/distance display.
    /// </summary>
    Task<CanonicalScale> GetWorldScaleAsync(string worldId, CancellationToken ct = default);

    /// <summary>
    /// Get current simulation phase for tick interpretation.
    /// </summary>
    Task<SimulationPhase> GetCurrentPhaseAsync(string worldId, CancellationToken ct = default);
}
