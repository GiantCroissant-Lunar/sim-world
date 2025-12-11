using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Geology.Abstractions;

/// <summary>
/// Defines the contract for persisting and retrieving geology-related records.
/// Owned by the Geology domain to avoid cross-domain dependencies from SimWorld.Abstractions.
/// </summary>
public interface IGeologyRepository
{
    /// <summary>
    /// Persists a tectonic plate record.
    /// </summary>
    Task SavePlate(Plate plate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a plate by its identifier.
    /// </summary>
    Task<Plate?> GetPlateById(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all plates for a given world.
    /// </summary>
    Task<IEnumerable<Plate>> GetPlatesByWorldId(string worldId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists geology data for a region.
    /// </summary>
    Task SaveRegionData(GeologyRegionData regionData, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves geology data for a region.
    /// </summary>
    Task<GeologyRegionData?> GetRegionData(string regionId, CancellationToken cancellationToken = default);
}
