namespace SimWorld.Abstractions.Ecs;

/// <summary>
/// Region topology view, read by all worlds.
/// Built by RegionProjector from topology events.
/// </summary>
/// <remarks>
/// Per RFC-012 §5.3, shared read models provide data needed by multiple worlds.
/// These are read-only projections built from events.
/// </remarks>
public interface IRegionTopologyView
{
    /// <summary>
    /// Gets a region by its identifier.
    /// </summary>
    /// <param name="regionId">The region identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The region view, or null if not found.</returns>
    Task<RegionView?> GetRegionAsync(string regionId, CancellationToken ct = default);

    /// <summary>
    /// Gets the neighbors of a region.
    /// </summary>
    /// <param name="regionId">The region identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>List of neighboring region views.</returns>
    Task<IReadOnlyList<RegionView>> GetNeighborsAsync(string regionId, CancellationToken ct = default);

    /// <summary>
    /// Gets regions by biome type.
    /// </summary>
    /// <param name="biome">The biome to filter by.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>List of regions with the specified biome.</returns>
    Task<IReadOnlyList<RegionView>> GetRegionsByBiomeAsync(string biome, CancellationToken ct = default);

    /// <summary>
    /// Gets all regions in the world.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>All region views.</returns>
    Task<IReadOnlyList<RegionView>> GetAllRegionsAsync(CancellationToken ct = default);
}

/// <summary>
/// View of a region for cross-world queries.
/// </summary>
/// <param name="Id">Region identifier.</param>
/// <param name="Name">Region name.</param>
/// <param name="Biome">Biome classification.</param>
/// <param name="Elevation">Average elevation in meters.</param>
/// <param name="Area">Area in square kilometers.</param>
/// <param name="CenterLat">Center latitude.</param>
/// <param name="CenterLon">Center longitude.</param>
/// <param name="ParentId">Parent region identifier, if hierarchical.</param>
public record RegionView(
    string Id,
    string? Name,
    string? Biome,
    double Elevation,
    double Area,
    double CenterLat,
    double CenterLon,
    string? ParentId);
