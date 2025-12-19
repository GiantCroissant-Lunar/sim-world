using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Spatial region service for managing region topology and mutations.
/// </summary>
public interface ISpatialRegionService
{
    /// <summary>
    /// Creates a new region with the specified parameters.
    /// </summary>
    /// <param name="worldId">The world ID.</param>
    /// <param name="parentId">Optional parent region ID.</param>
    /// <param name="level">Hierarchy level.</param>
    /// <param name="site">Generator/centroid point.</param>
    /// <param name="vertices">Polygon boundary vertices.</param>
    /// <param name="regionType">Type of region.</param>
    /// <param name="formedTick">Tick when region was formed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created region.</returns>
    Task<Region> CreateRegionAsync(
        string worldId,
        RegionId? parentId,
        int level,
        Point2 site,
        IReadOnlyList<Point2> vertices,
        RegionType regionType,
        CanonicalTick formedTick,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Splits a region into child regions using the specified strategy.
    /// </summary>
    /// <param name="regionId">The region ID to split.</param>
    /// <param name="childCount">Number of child regions to create.</param>
    /// <param name="strategy">Splitting strategy.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Split result containing child regions and updated boundaries.</returns>
    Task<SplitResult> SplitRegionAsync(
        RegionId regionId,
        int childCount,
        SplitStrategy strategy,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Merges multiple regions into a single region.
    /// </summary>
    /// <param name="regionIds">Region IDs to merge.</param>
    /// <param name="resultRegionId">ID for the resulting merged region.</param>
    /// <param name="cause">Cause of the merge.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Merge result containing the merged region.</returns>
    Task<MergeResult> MergeRegionsAsync(
        IReadOnlyList<RegionId> regionIds,
        RegionId resultRegionId,
        string cause,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes a boundary between two regions.
    /// </summary>
    /// <param name="boundaryId">The boundary ID to change.</param>
    /// <param name="newEdgeVertices">New edge vertices for the boundary.</param>
    /// <param name="cause">Cause of the boundary change.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Boundary change result.</returns>
    Task<BoundaryChangeResult> ChangeBoundaryAsync(
        string boundaryId,
        IReadOnlyList<Point2> newEdgeVertices,
        string cause,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all regions that share a boundary with the specified region.
    /// </summary>
    /// <param name="regionId">The region ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of neighboring region IDs.</returns>
    Task<IReadOnlyList<RegionId>> GetNeighborsAsync(
        RegionId regionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the complete ancestry of a region (parent, grandparent, etc.).
    /// </summary>
    /// <param name="regionId">The region ID.</param>
    /// <param name="maxDepth">Maximum depth to traverse.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of ancestor region IDs.</returns>
    Task<IReadOnlyList<RegionId>> GetAncestryAsync(
        RegionId regionId,
        int maxDepth = 10,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all child regions of a parent region.
    /// </summary>
    /// <param name="parentRegionId">The parent region ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of child region IDs.</returns>
    Task<IReadOnlyList<RegionId>> GetChildrenAsync(
        RegionId parentRegionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates that a region polygon meets all invariants.
    /// </summary>
    /// <param name="regionId">The region ID to validate.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the region polygon is valid.</returns>
    Task<bool> ValidateRegionPolygonAsync(
        RegionId regionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the Voronoi cell mapping for a region.
    /// </summary>
    /// <param name="regionId">The region ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The Voronoi cell mapping.</returns>
    Task<RegionVoronoiMapping?> GetVoronoiMappingAsync(
        RegionId regionId,
        CancellationToken cancellationToken = default);
}
