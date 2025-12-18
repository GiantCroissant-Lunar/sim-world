using SimWorld.Spatial.Abstractions;

namespace SimWorld.Abstractions.Readers;

/// <summary>
/// Read-only access to region/spatial data in the world.
/// </summary>
public interface IRegionReader
{
    /// <summary>
    /// Get a region by ID.
    /// </summary>
    Task<Region?> GetByIdAsync(string regionId, CancellationToken ct = default);

    /// <summary>
    /// Get all regions.
    /// </summary>
    IAsyncEnumerable<Region> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Get regions of a specific type.
    /// </summary>
    IAsyncEnumerable<Region> GetByTypeAsync(RegionType type, CancellationToken ct = default);

    /// <summary>
    /// Get child regions of a parent region.
    /// </summary>
    IAsyncEnumerable<Region> GetChildrenAsync(string parentRegionId, CancellationToken ct = default);

    /// <summary>
    /// Get the ancestry chain of a region (parent, grandparent, etc.).
    /// </summary>
    /// <param name="regionId">The region to get ancestry for.</param>
    /// <param name="maxDepth">Maximum levels to traverse (default 10).</param>
    /// <param name="ct">Cancellation token.</param>
    IAsyncEnumerable<Region> GetAncestryAsync(string regionId, int maxDepth = 10, CancellationToken ct = default);

    /// <summary>
    /// Get regions that border a specific region.
    /// </summary>
    IAsyncEnumerable<Region> GetNeighborsAsync(string regionId, CancellationToken ct = default);

    /// <summary>
    /// Get regions by biome type.
    /// </summary>
    IAsyncEnumerable<Region> GetByBiomeAsync(string biome, CancellationToken ct = default);

    /// <summary>
    /// Count total regions (optionally filtered by type).
    /// </summary>
    Task<int> CountAsync(RegionType? type = null, CancellationToken ct = default);
}
