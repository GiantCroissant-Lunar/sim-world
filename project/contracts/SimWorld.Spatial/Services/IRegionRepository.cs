using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Repository for managing region entities.
/// </summary>
public interface IRegionRepository
{
    /// <summary>
    /// Gets a region by its ID.
    /// </summary>
    Task<Region?> GetByIdAsync(string regionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all regions for a world.
    /// </summary>
    Task<List<Region>> GetByWorldIdAsync(string worldId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets regions by type.
    /// </summary>
    Task<List<Region>> GetByTypeAsync(RegionType regionType, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets child regions of a parent.
    /// </summary>
    Task<List<Region>> GetChildrenAsync(string parentRegionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a region.
    /// </summary>
    Task SaveAsync(Region region, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a region.
    /// </summary>
    Task DeleteAsync(string regionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all regions at a specific hierarchy level.
    /// </summary>
    Task<List<Region>> GetByLevelAsync(int level, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all regions in the repository.
    /// </summary>
    Task<List<Region>> GetAllAsync(CancellationToken cancellationToken = default);
}
