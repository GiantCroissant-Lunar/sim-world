using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Settlement;

/// <summary>
/// Domain-specific repository for managing Settlement aggregates.
/// </summary>
public interface ISettlementRepository
{
    Task<Settlement?> GetAsync(string id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Settlement>> GetByRegionAsync(string regionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Settlement>> GetByCultureAsync(string cultureId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Settlement>> GetByStateAsync(string stateId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Settlement>> GetCapitalsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Settlement>> GetByMinPopulationAsync(long minPopulation, CancellationToken cancellationToken = default);
    Task<Settlement> CreateAsync(Settlement settlement, CancellationToken cancellationToken = default);
    Task UpdateAsync(Settlement settlement, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Settlement>> GetAllAsync(CancellationToken cancellationToken = default);
}
