using SettlementModel = SimWorld.Abstractions.Settlement.SettlementSummary;
using SimWorld.Abstractions.Settlement;

namespace SimWorld.Settlement.Services;

[global::Plate.SCG.Resilience.Decorator.Attributes.Resilient("simworld.settlement.service")]
public interface IService
{
    Task<SettlementModel?> GetByIdAsync(string settlementId, CancellationToken ct = default);

    IAsyncEnumerable<SettlementModel> GetActiveAsync(CancellationToken ct = default);

    IAsyncEnumerable<SettlementModel> GetAbandonedAsync(CancellationToken ct = default);

    IAsyncEnumerable<SettlementModel> GetByRegionAsync(string regionId, CancellationToken ct = default);

    IAsyncEnumerable<SettlementModel> GetByCultureAsync(string cultureId, CancellationToken ct = default);

    IAsyncEnumerable<SettlementModel> GetByStateAsync(string stateId, CancellationToken ct = default);

    IAsyncEnumerable<SettlementModel> GetByTypeAsync(SettlementType type, CancellationToken ct = default);

    IAsyncEnumerable<SettlementModel> GetCapitalsAsync(CancellationToken ct = default);

    IAsyncEnumerable<SettlementModel> GetByLanguageAsync(string languageId, CancellationToken ct = default);

    IAsyncEnumerable<SettlementModel> GetByMinPopulationAsync(long minPopulation, CancellationToken ct = default);

    Task<long> GetTotalPopulationAsync(CancellationToken ct = default);

    Task<int> CountAsync(bool? activeOnly = null, CancellationToken ct = default);

    Task<SettlementModel> FoundSettlementAsync(
        string settlementName,
        SettlementType settlementType,
        string regionId,
        string dominantCultureId,
        double latitude,
        double longitude,
        double elevation,
        string foundingCause,
        long? initialPopulation = null,
        string? controllingStateId = null,
        CancellationToken ct = default);

    Task<SettlementModel> DestroySettlementAsync(
        string settlementId,
        string destructionCause,
        string? destroyingStateId = null,
        long? finalPopulation = null,
        CancellationToken ct = default);

    Task<SettlementModel> RebuildSettlementAsync(
        string originalSettlementId,
        string newSettlementName,
        string rebuildingCause,
        string rebuildingCultureId,
        string? rebuildingStateId = null,
        long? initialPopulation = null,
        CancellationToken ct = default);

    Task<SettlementModel> ProcessPopulationGrowthAsync(
        string settlementId,
        long growthAmount,
        string growthCause,
        long? migrationIn = null,
        long? births = null,
        CancellationToken ct = default);

    Task<SettlementModel> ProcessPopulationDeclineAsync(
        string settlementId,
        long declineAmount,
        string declineCause,
        long? migrationOut = null,
        long? deaths = null,
        CancellationToken ct = default);

    Task<SettlementModel> ProcessNaturalGrowthAsync(
        string settlementId,
        long ticksElapsed,
        CancellationToken ct = default);
}
