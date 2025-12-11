using SettlementModel = SimWorld.Abstractions.Settlement.SettlementSummary;
using SimWorld.Abstractions.Settlement;

namespace SimWorld.Abstractions.Readers;

/// <summary>
/// Read-only access to settlement data in the world.
/// </summary>
public interface ISettlementReader
{
    /// <summary>
    /// Get a settlement by ID.
    /// </summary>
    Task<SettlementModel?> GetByIdAsync(string settlementId, CancellationToken ct = default);

    /// <summary>
    /// Get all active (non-abandoned) settlements.
    /// </summary>
    IAsyncEnumerable<SettlementModel> GetActiveAsync(CancellationToken ct = default);

    /// <summary>
    /// Get all abandoned settlements.
    /// </summary>
    IAsyncEnumerable<SettlementModel> GetAbandonedAsync(CancellationToken ct = default);

    /// <summary>
    /// Get settlements in a specific region.
    /// </summary>
    IAsyncEnumerable<SettlementModel> GetByRegionAsync(string regionId, CancellationToken ct = default);

    /// <summary>
    /// Get settlements belonging to a specific culture.
    /// </summary>
    IAsyncEnumerable<SettlementModel> GetByCultureAsync(string cultureId, CancellationToken ct = default);

    /// <summary>
    /// Get settlements belonging to a specific state.
    /// </summary>
    IAsyncEnumerable<SettlementModel> GetByStateAsync(string stateId, CancellationToken ct = default);

    /// <summary>
    /// Get settlements of a specific type.
    /// </summary>
    IAsyncEnumerable<SettlementModel> GetByTypeAsync(SettlementType type, CancellationToken ct = default);

    /// <summary>
    /// Get capital cities.
    /// </summary>
    IAsyncEnumerable<SettlementModel> GetCapitalsAsync(CancellationToken ct = default);

    /// <summary>
    /// Get settlements where a specific language is spoken.
    /// </summary>
    IAsyncEnumerable<SettlementModel> GetByLanguageAsync(string languageId, CancellationToken ct = default);

    /// <summary>
    /// Get settlements with population above a threshold.
    /// </summary>
    IAsyncEnumerable<SettlementModel> GetByMinPopulationAsync(long minPopulation, CancellationToken ct = default);

    /// <summary>
    /// Get total population across all active settlements.
    /// </summary>
    Task<long> GetTotalPopulationAsync(CancellationToken ct = default);

    /// <summary>
    /// Count total settlements (optionally filtered by status).
    /// </summary>
    Task<int> CountAsync(bool? activeOnly = null, CancellationToken ct = default);
}
