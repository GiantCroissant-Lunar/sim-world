using SimWorld.Settlement.Services;
using SimWorld.Abstractions.Readers;
using SettlementModel = SimWorld.Abstractions.Settlement.SettlementSummary;
using DomainSettlement = SimWorld.Settlement.Settlement;
using SimWorld.Ecs.Systems.Settlement;
using AbstractionsPopulationHistoryEntry = SimWorld.Abstractions.Settlement.PopulationHistoryEntry;
using AbstractionsSettlementType = SimWorld.Abstractions.Settlement.SettlementType;

namespace SimWorld.Settlement.Services;

public sealed class Service : IService
{
    private readonly ISettlementReader _settlementReader;
    private readonly SettlementLifecycleSystem _lifecycleSystem;
    private readonly PopulationDynamicsSystem _populationSystem;

    public Service(
        ISettlementReader settlementReader,
        SettlementLifecycleSystem lifecycleSystem,
        PopulationDynamicsSystem populationSystem)
    {
        _settlementReader = settlementReader ?? throw new ArgumentNullException(nameof(settlementReader));
        _lifecycleSystem = lifecycleSystem ?? throw new ArgumentNullException(nameof(lifecycleSystem));
        _populationSystem = populationSystem ?? throw new ArgumentNullException(nameof(populationSystem));
    }

    public Task<SettlementModel?> GetByIdAsync(string settlementId, CancellationToken ct = default)
    {
        return _settlementReader.GetByIdAsync(settlementId, ct);
    }

    public IAsyncEnumerable<SettlementModel> GetActiveAsync(CancellationToken ct = default)
    {
        return _settlementReader.GetActiveAsync(ct);
    }

    public IAsyncEnumerable<SettlementModel> GetAbandonedAsync(CancellationToken ct = default)
    {
        return _settlementReader.GetAbandonedAsync(ct);
    }

    public IAsyncEnumerable<SettlementModel> GetByRegionAsync(string regionId, CancellationToken ct = default)
    {
        return _settlementReader.GetByRegionAsync(regionId, ct);
    }

    public IAsyncEnumerable<SettlementModel> GetByCultureAsync(string cultureId, CancellationToken ct = default)
    {
        return _settlementReader.GetByCultureAsync(cultureId, ct);
    }

    public IAsyncEnumerable<SettlementModel> GetByStateAsync(string stateId, CancellationToken ct = default)
    {
        return _settlementReader.GetByStateAsync(stateId, ct);
    }

    public IAsyncEnumerable<SettlementModel> GetByTypeAsync(SimWorld.Settlement.SettlementType type, CancellationToken ct = default)
    {
        return _settlementReader.GetByTypeAsync((AbstractionsSettlementType)type, ct);
    }

    public IAsyncEnumerable<SettlementModel> GetCapitalsAsync(CancellationToken ct = default)
    {
        return _settlementReader.GetCapitalsAsync(ct);
    }

    public IAsyncEnumerable<SettlementModel> GetByLanguageAsync(string languageId, CancellationToken ct = default)
    {
        return _settlementReader.GetByLanguageAsync(languageId, ct);
    }

    public IAsyncEnumerable<SettlementModel> GetByMinPopulationAsync(long minPopulation, CancellationToken ct = default)
    {
        return _settlementReader.GetByMinPopulationAsync(minPopulation, ct);
    }

    public Task<long> GetTotalPopulationAsync(CancellationToken ct = default)
    {
        return _settlementReader.GetTotalPopulationAsync(ct);
    }

    public Task<int> CountAsync(bool? activeOnly = null, CancellationToken ct = default)
    {
        return _settlementReader.CountAsync(activeOnly, ct);
    }

    public async Task<SettlementModel> FoundSettlementAsync(
        string settlementName,
        SimWorld.Settlement.SettlementType settlementType,
        string regionId,
        string dominantCultureId,
        double latitude,
        double longitude,
        double elevation,
        string foundingCause,
        long? initialPopulation = null,
        string? controllingStateId = null,
        CancellationToken ct = default)
    {
        var settlement = await _lifecycleSystem.FoundSettlementAsync(
            settlementName,
            (SimWorld.Settlement.SettlementType)settlementType,
            regionId,
            dominantCultureId,
            latitude,
            longitude,
            elevation,
            foundingCause,
            initialPopulation,
            controllingStateId,
            ct).ConfigureAwait(false);

        return ToSummary(settlement);
    }

    public async Task<SettlementModel> DestroySettlementAsync(
        string settlementId,
        string destructionCause,
        string? destroyingStateId = null,
        long? finalPopulation = null,
        CancellationToken ct = default)
    {
        var settlement = await _lifecycleSystem.DestroySettlementAsync(
            settlementId,
            destructionCause,
            destroyingStateId,
            finalPopulation,
            ct).ConfigureAwait(false);

        return ToSummary(settlement);
    }

    public async Task<SettlementModel> RebuildSettlementAsync(
        string originalSettlementId,
        string newSettlementName,
        string rebuildingCause,
        string rebuildingCultureId,
        string? rebuildingStateId = null,
        long? initialPopulation = null,
        CancellationToken ct = default)
    {
        var settlement = await _lifecycleSystem.RebuildSettlementAsync(
            originalSettlementId,
            newSettlementName,
            rebuildingCause,
            rebuildingCultureId,
            rebuildingStateId,
            initialPopulation,
            ct).ConfigureAwait(false);

        return ToSummary(settlement);
    }

    public async Task<SettlementModel> ProcessPopulationGrowthAsync(
        string settlementId,
        long growthAmount,
        string growthCause,
        long? migrationIn = null,
        long? births = null,
        CancellationToken ct = default)
    {
        var settlement = await _populationSystem.ProcessPopulationGrowthAsync(
            settlementId,
            growthAmount,
            growthCause,
            migrationIn,
            births,
            ct).ConfigureAwait(false);

        return ToSummary(settlement);
    }

    public async Task<SettlementModel> ProcessPopulationDeclineAsync(
        string settlementId,
        long declineAmount,
        string declineCause,
        long? migrationOut = null,
        long? deaths = null,
        CancellationToken ct = default)
    {
        var settlement = await _populationSystem.ProcessPopulationDeclineAsync(
            settlementId,
            declineAmount,
            declineCause,
            migrationOut,
            deaths,
            ct).ConfigureAwait(false);

        return ToSummary(settlement);
    }

    public async Task<SettlementModel> ProcessNaturalGrowthAsync(
        string settlementId,
        long ticksElapsed,
        CancellationToken ct = default)
    {
        var settlement = await _populationSystem.ProcessNaturalGrowthAsync(
            settlementId,
            ticksElapsed,
            ct).ConfigureAwait(false);

        return ToSummary(settlement);
    }

    private static SettlementModel ToSummary(DomainSettlement settlement)
    {
        return new SettlementModel
        {
            Id = settlement.Id,
            Name = settlement.Name,
            Type = (AbstractionsSettlementType)settlement.Type,
            RegionId = settlement.RegionId,
            DominantCultureId = settlement.DominantCultureId,
            ControllingStateId = settlement.ControllingStateId,
            Population = settlement.Population,
            Latitude = settlement.Latitude,
            Longitude = settlement.Longitude,
            Elevation = settlement.Elevation,
            FoundedTick = settlement.FoundedTick,
            EndTick = settlement.EndTick,
            IsCapital = settlement.IsCapital,
            PopulationHistory = settlement.PopulationHistory
                .Select(e => new AbstractionsPopulationHistoryEntry
                {
                    Tick = e.Tick,
                    Population = e.Population,
                    Reason = e.Reason
                })
                .ToList(),
            CarryingCapacity = settlement.CarryingCapacity,
            GrowthRate = settlement.GrowthRate,
            Prosperity = settlement.Prosperity,
            TradeRouteIds = settlement.TradeRouteIds,
            Notes = settlement.Notes,
            SchemaVersion = settlement.SchemaVersion
        };
    }
}
