using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Settlement;
using SettlementModel = SimWorld.Abstractions.Settlement.SettlementSummary;

namespace SimWorld.Settlement.Services;

public partial class ProxyService : IService
{
    private IService Inner => _registry.Get<IService>();

    public Task<SettlementModel?> GetByIdAsync(string settlementId, CancellationToken ct = default) =>
        Inner.GetByIdAsync(settlementId, ct);

    public IAsyncEnumerable<SettlementModel> GetActiveAsync(CancellationToken ct = default) =>
        Inner.GetActiveAsync(ct);

    public IAsyncEnumerable<SettlementModel> GetAbandonedAsync(CancellationToken ct = default) =>
        Inner.GetAbandonedAsync(ct);

    public IAsyncEnumerable<SettlementModel> GetByRegionAsync(string regionId, CancellationToken ct = default) =>
        Inner.GetByRegionAsync(regionId, ct);

    public IAsyncEnumerable<SettlementModel> GetByCultureAsync(string cultureId, CancellationToken ct = default) =>
        Inner.GetByCultureAsync(cultureId, ct);

    public IAsyncEnumerable<SettlementModel> GetByStateAsync(string stateId, CancellationToken ct = default) =>
        Inner.GetByStateAsync(stateId, ct);

    public IAsyncEnumerable<SettlementModel> GetByTypeAsync(SettlementType type, CancellationToken ct = default) =>
        Inner.GetByTypeAsync(type, ct);

    public IAsyncEnumerable<SettlementModel> GetCapitalsAsync(CancellationToken ct = default) =>
        Inner.GetCapitalsAsync(ct);

    public IAsyncEnumerable<SettlementModel> GetByLanguageAsync(string languageId, CancellationToken ct = default) =>
        Inner.GetByLanguageAsync(languageId, ct);

    public IAsyncEnumerable<SettlementModel> GetByMinPopulationAsync(long minPopulation, CancellationToken ct = default) =>
        Inner.GetByMinPopulationAsync(minPopulation, ct);

    public Task<long> GetTotalPopulationAsync(CancellationToken ct = default) =>
        Inner.GetTotalPopulationAsync(ct);

    public Task<int> CountAsync(bool? activeOnly = null, CancellationToken ct = default) =>
        Inner.CountAsync(activeOnly, ct);

    public Task<SettlementModel> FoundSettlementAsync(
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
        CancellationToken ct = default) =>
        Inner.FoundSettlementAsync(
            settlementName,
            settlementType,
            regionId,
            dominantCultureId,
            latitude,
            longitude,
            elevation,
            foundingCause,
            initialPopulation,
            controllingStateId,
            ct);

    public Task<SettlementModel> DestroySettlementAsync(
        string settlementId,
        string destructionCause,
        string? destroyingStateId = null,
        long? finalPopulation = null,
        CancellationToken ct = default) =>
        Inner.DestroySettlementAsync(settlementId, destructionCause, destroyingStateId, finalPopulation, ct);

    public Task<SettlementModel> RebuildSettlementAsync(
        string originalSettlementId,
        string newSettlementName,
        string rebuildingCause,
        string rebuildingCultureId,
        string? rebuildingStateId = null,
        long? initialPopulation = null,
        CancellationToken ct = default) =>
        Inner.RebuildSettlementAsync(
            originalSettlementId,
            newSettlementName,
            rebuildingCause,
            rebuildingCultureId,
            rebuildingStateId,
            initialPopulation,
            ct);

    public Task<SettlementModel> ProcessPopulationGrowthAsync(
        string settlementId,
        long growthAmount,
        string growthCause,
        long? migrationIn = null,
        long? births = null,
        CancellationToken ct = default) =>
        Inner.ProcessPopulationGrowthAsync(settlementId, growthAmount, growthCause, migrationIn, births, ct);

    public Task<SettlementModel> ProcessPopulationDeclineAsync(
        string settlementId,
        long declineAmount,
        string declineCause,
        long? migrationOut = null,
        long? deaths = null,
        CancellationToken ct = default) =>
        Inner.ProcessPopulationDeclineAsync(settlementId, declineAmount, declineCause, migrationOut, deaths, ct);

    public Task<SettlementModel> ProcessNaturalGrowthAsync(
        string settlementId,
        long ticksElapsed,
        CancellationToken ct = default) =>
        Inner.ProcessNaturalGrowthAsync(settlementId, ticksElapsed, ct);
}
