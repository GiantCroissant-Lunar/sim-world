using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Factory for creating sim-world Region entities from build-world hierarchical Voronoi cells.
/// See RFC-008 §10.4 for workflow specification.
/// </summary>
public interface IRegionFactory
{
    /// <summary>
    /// Creates a region from a hierarchical Voronoi cell.
    /// </summary>
    /// <param name="worldId">The world identifier.</param>
    /// <param name="hierarchicalId">The hierarchical ID path (e.g., "0.3.2").</param>
    /// <param name="site">Generator/centroid point in CLU.</param>
    /// <param name="vertices">Polygon boundary vertices in CLU.</param>
    /// <param name="parentId">Optional parent region ID.</param>
    /// <param name="formedTick">Tick when region was formed.</param>
    /// <returns>A new Region entity.</returns>
    Region CreateFromVoronoiCell(
        string worldId,
        string hierarchicalId,
        Point2 site,
        IReadOnlyList<Point2> vertices,
        RegionId? parentId,
        CanonicalTick formedTick);

    /// <summary>
    /// Imports a complete hierarchical level into sim-world regions.
    /// </summary>
    /// <param name="worldId">The world identifier.</param>
    /// <param name="level">The hierarchy level being imported.</param>
    /// <param name="cells">The hierarchical Voronoi cells to import.</param>
    /// <param name="formedTick">Tick when regions were formed.</param>
    /// <returns>List of created Region entities.</returns>
    IReadOnlyList<Region> ImportLevel(
        string worldId,
        int level,
        IReadOnlyList<HierarchicalVoronoiCell> cells,
        CanonicalTick formedTick);

    /// <summary>
    /// Creates a grid cell for tactical scale (L3+).
    /// </summary>
    /// <param name="worldId">The world identifier.</param>
    /// <param name="gridCoord">Grid coordinate (x, y).</param>
    /// <param name="containingRegionId">The Voronoi region containing this grid cell.</param>
    /// <param name="cellSize">Size of the grid cell in CLU.</param>
    /// <param name="formedTick">Tick when grid cell was formed.</param>
    /// <returns>A new grid cell Region entity.</returns>
    Region CreateGridCell(
        string worldId,
        (int X, int Y) gridCoord,
        RegionId containingRegionId,
        double cellSize,
        CanonicalTick formedTick);
}

/// <summary>
/// Represents a hierarchical Voronoi cell from build-world.
/// This is the input format for importing into sim-world.
/// See RFC-008 §10.1 for mapping specification.
/// </summary>
public sealed record HierarchicalVoronoiCell
{
    /// <summary>
    /// Hierarchical identifier (e.g., "0.3.2" for L0=0, L1=3, L2=2).
    /// </summary>
    public required string HierarchicalId { get; init; }

    /// <summary>
    /// Hierarchy level (0 for top-level).
    /// </summary>
    public required int Level { get; init; }

    /// <summary>
    /// Generator/centroid point in CLU.
    /// </summary>
    public required Point2 Site { get; init; }

    /// <summary>
    /// Polygon boundary vertices in CLU.
    /// </summary>
    public required IReadOnlyList<Point2> Vertices { get; init; }

    /// <summary>
    /// Parent cell's hierarchical ID (null for L0).
    /// </summary>
    public string? ParentId { get; init; }

    /// <summary>
    /// Child cell hierarchical IDs.
    /// </summary>
    public IReadOnlyList<string> ChildIds { get; init; } = Array.Empty<string>();
}
