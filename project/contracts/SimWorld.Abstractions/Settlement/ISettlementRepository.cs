using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Abstractions.Settlement;

/// <summary>
/// Repository for managing settlement entities.
/// </summary>
public interface ISettlementRepository
{
    /// <summary>
    /// Gets a settlement by its ID.
    /// </summary>
    Task<Settlement?> GetAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets settlements in a specific region.
    /// </summary>
    Task<IReadOnlyList<Settlement>> GetByRegionAsync(string regionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets settlements with a specific dominant culture.
    /// </summary>
    Task<IReadOnlyList<Settlement>> GetByCultureAsync(string cultureId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets settlements controlled by a specific state.
    /// </summary>
    Task<IReadOnlyList<Settlement>> GetByStateAsync(string stateId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all capital settlements.
    /// </summary>
    Task<IReadOnlyList<Settlement>> GetCapitalsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets settlements with minimum population.
    /// </summary>
    Task<IReadOnlyList<Settlement>> GetByMinPopulationAsync(long minPopulation, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new settlement.
    /// </summary>
    Task<Settlement> CreateAsync(Settlement settlement, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing settlement.
    /// </summary>
    Task UpdateAsync(Settlement settlement, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all settlements.
    /// </summary>
    Task<IReadOnlyList<Settlement>> GetAllAsync(CancellationToken cancellationToken = default);
}
