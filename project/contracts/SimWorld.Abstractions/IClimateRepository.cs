using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Climate;

namespace SimWorld.Abstractions;

/// <summary>
/// Defines the contract for persisting and retrieving climate-related records.
/// </summary>
public interface IClimateRepository
{
    /// <summary>
    /// Persists a climate zone record.
    /// </summary>
    Task SaveClimateZone(ClimateZone climateZone, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a climate zone by its identifier.
    /// </summary>
    Task<ClimateZone?> GetClimateZoneById(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all climate zones for a given region.
    /// </summary>
    Task<IEnumerable<ClimateZone>> GetClimateZonesByRegionId(string regionId, CancellationToken cancellationToken = default);
}
