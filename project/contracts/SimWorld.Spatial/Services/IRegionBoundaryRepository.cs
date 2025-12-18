using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Repository for managing region boundary entities.
/// </summary>
public interface IRegionBoundaryRepository
{
    /// <summary>
    /// Gets a boundary by its ID.
    /// </summary>
    Task<RegionBoundary?> GetByIdAsync(string boundaryId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets boundaries by region ID.
    /// </summary>
    Task<List<RegionBoundary>> GetByRegionIdAsync(string regionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets boundaries by type.
    /// </summary>
    Task<List<RegionBoundary>> GetByTypeAsync(BoundaryType boundaryType, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a boundary.
    /// </summary>
    Task SaveAsync(RegionBoundary boundary, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a boundary.
    /// </summary>
    Task DeleteAsync(string boundaryId, CancellationToken cancellationToken = default);
}
