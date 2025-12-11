using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Settlement;
using SettlementModel = SimWorld.Settlement.Settlement;

namespace SimWorld.Window.Avalonia.Services.InMemory;

public sealed class InMemorySettlementRepository : ISettlementRepository
{
    private readonly ConcurrentDictionary<string, SettlementModel> _settlements = new();

    public Task<SettlementModel?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        _settlements.TryGetValue(id, out var settlement);
        return Task.FromResult(settlement);
    }

    public Task<IReadOnlyList<SettlementModel>> GetByRegionAsync(string regionId, CancellationToken cancellationToken = default)
    {
        var result = _settlements.Values
            .Where(s => s.RegionId == regionId)
            .ToList()
            .AsReadOnly();
        return Task.FromResult((IReadOnlyList<SettlementModel>)result);
    }

    public Task<IReadOnlyList<SettlementModel>> GetByCultureAsync(string cultureId, CancellationToken cancellationToken = default)
    {
        var result = _settlements.Values
            .Where(s => s.DominantCultureId == cultureId)
            .ToList()
            .AsReadOnly();
        return Task.FromResult((IReadOnlyList<SettlementModel>)result);
    }

    public Task<IReadOnlyList<SettlementModel>> GetByStateAsync(string stateId, CancellationToken cancellationToken = default)
    {
        var result = _settlements.Values
            .Where(s => s.ControllingStateId == stateId)
            .ToList()
            .AsReadOnly();
        return Task.FromResult((IReadOnlyList<SettlementModel>)result);
    }

    public Task<IReadOnlyList<SettlementModel>> GetCapitalsAsync(CancellationToken cancellationToken = default)
    {
        var result = _settlements.Values
            .Where(s => s.IsCapital)
            .ToList()
            .AsReadOnly();
        return Task.FromResult((IReadOnlyList<SettlementModel>)result);
    }

    public Task<IReadOnlyList<SettlementModel>> GetByMinPopulationAsync(long minPopulation, CancellationToken cancellationToken = default)
    {
        var result = _settlements.Values
            .Where(s => s.Population >= minPopulation)
            .ToList()
            .AsReadOnly();
        return Task.FromResult((IReadOnlyList<SettlementModel>)result);
    }

    public Task<SettlementModel> CreateAsync(SettlementModel settlement, CancellationToken cancellationToken = default)
    {
        _settlements[settlement.Id] = settlement;
        return Task.FromResult(settlement);
    }

    public Task UpdateAsync(SettlementModel settlement, CancellationToken cancellationToken = default)
    {
        _settlements[settlement.Id] = settlement;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<SettlementModel>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var result = _settlements.Values.ToList().AsReadOnly();
        return Task.FromResult((IReadOnlyList<SettlementModel>)result);
    }
}
