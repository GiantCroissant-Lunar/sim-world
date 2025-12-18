namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Hybrid grid overlay system for tactical scale (L3+).
/// Generates regular grid cells over the world with automatic assignment to containing Voronoi regions.
/// See RFC-008 §2.3 for hierarchy levels and §10.3 for GridCell mapping.
/// </summary>
public interface IHybridGridOverlay
{
    /// <summary>
    /// Generates a grid overlay for a viewport or bounding box.
    /// Each grid cell is assigned to its containing Voronoi region.
    /// </summary>
    /// <param name="extent">The bounding box to generate grid for.</param>
    /// <param name="cellSize">Size of each grid cell in CLU.</param>
    /// <param name="gridType">Type of grid (square or hex).</param>
    /// <returns>Grid overlay result with cells and their containment mapping.</returns>
    GridOverlayResult GenerateGrid(
        CanonicalExtent extent,
        double cellSize,
        GridType gridType = GridType.Square);

    /// <summary>
    /// Gets the grid cell at a specific coordinate.
    /// </summary>
    /// <param name="point">Point in CLU.</param>
    /// <param name="cellSize">Size of grid cells in CLU.</param>
    /// <param name="gridType">Type of grid.</param>
    /// <returns>Grid cell coordinate.</returns>
    GridCoord GetGridCoordAt(Point2 point, double cellSize, GridType gridType = GridType.Square);

    /// <summary>
    /// Gets the containing Voronoi region for a grid cell.
    /// </summary>
    /// <param name="coord">Grid coordinate.</param>
    /// <param name="cellSize">Size of grid cells in CLU.</param>
    /// <returns>The containing region ID, or null if outside all regions.</returns>
    RegionId? GetContainingRegion(GridCoord coord, double cellSize);

    /// <summary>
    /// Gets all grid cells within a region.
    /// </summary>
    /// <param name="regionId">The region to query.</param>
    /// <param name="cellSize">Size of grid cells in CLU.</param>
    /// <param name="gridType">Type of grid.</param>
    /// <returns>All grid coordinates within the region.</returns>
    IReadOnlyList<GridCoord> GetGridCellsInRegion(
        RegionId regionId,
        double cellSize,
        GridType gridType = GridType.Square);
}

/// <summary>
/// Type of grid overlay.
/// See RFC-008 §2.1 for cell graph abstraction.
/// </summary>
public enum GridType
{
    /// <summary>
    /// Square grid with D4 (4) or D8 (8) connectivity.
    /// </summary>
    Square,

    /// <summary>
    /// Hexagonal grid with D6 (6) connectivity.
    /// </summary>
    Hex
}

/// <summary>
/// Grid coordinate for tactical scale cells.
/// </summary>
/// <param name="X">X coordinate (column).</param>
/// <param name="Y">Y coordinate (row).</param>
public readonly record struct GridCoord(int X, int Y)
{
    /// <summary>
    /// Gets the 4-connected neighbors (north, south, east, west).
    /// </summary>
#pragma warning disable CA1024
    public IEnumerable<GridCoord> GetNeighborsD4()
    {
        yield return new GridCoord(X, Y - 1);
        yield return new GridCoord(X, Y + 1);
        yield return new GridCoord(X - 1, Y);
        yield return new GridCoord(X + 1, Y);
    }
#pragma warning restore CA1024

    /// <summary>
    /// Gets the 8-connected neighbors (including diagonals).
    /// </summary>
#pragma warning disable CA1024 // Use properties where appropriate
    public IEnumerable<GridCoord> GetNeighborsD8()
    {
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                yield return new GridCoord(X + dx, Y + dy);
            }
        }
    }
#pragma warning restore CA1024

    /// <summary>
    /// Gets the 6-connected neighbors for hex grid (axial coordinates).
    /// </summary>
#pragma warning disable CA1024
    public IEnumerable<GridCoord> GetNeighborsD6()
    {
        // Axial coordinate hex neighbors
        yield return new GridCoord(X + 1, Y);
        yield return new GridCoord(X - 1, Y);
        yield return new GridCoord(X, Y + 1);
        yield return new GridCoord(X, Y - 1);
        yield return new GridCoord(X + 1, Y - 1);
        yield return new GridCoord(X - 1, Y + 1);
    }
#pragma warning restore CA1024

    /// <inheritdoc />
    public override string ToString() => $"({X}, {Y})";
}

/// <summary>
/// Result of generating a grid overlay.
/// </summary>
public sealed record GridOverlayResult
{
    /// <summary>
    /// The generated grid cells.
    /// </summary>
    public required IReadOnlyList<GridCell> Cells { get; init; }

    /// <summary>
    /// The extent covered by the grid.
    /// </summary>
    public required CanonicalExtent Extent { get; init; }

    /// <summary>
    /// Cell size in CLU.
    /// </summary>
    public required double CellSize { get; init; }

    /// <summary>
    /// Grid type used.
    /// </summary>
    public required GridType GridType { get; init; }

    /// <summary>
    /// Number of columns in the grid.
    /// </summary>
    public required int Columns { get; init; }

    /// <summary>
    /// Number of rows in the grid.
    /// </summary>
    public required int Rows { get; init; }
}

/// <summary>
/// A grid cell in the tactical overlay (L3+).
/// See RFC-008 §10.3 for GridCell specification.
/// </summary>
public sealed record GridCell
{
    /// <summary>
    /// Grid coordinate.
    /// </summary>
    public required GridCoord Coord { get; init; }

    /// <summary>
    /// Center point of the cell in CLU.
    /// </summary>
    public required Point2 Center { get; init; }

    /// <summary>
    /// The Voronoi region(s) containing this cell.
    /// Most cells have one containing region; edge cells may have multiple.
    /// </summary>
    public required IReadOnlyList<RegionId> ContainingRegionIds { get; init; }

    /// <summary>
    /// Cell vertices in CLU (4 for square, 6 for hex).
    /// </summary>
    public required IReadOnlyList<Point2> Vertices { get; init; }

    /// <summary>
    /// Cell area in CLU².
    /// </summary>
    public required double Area { get; init; }

    /// <summary>
    /// Optional properties inherited from containing region.
    /// </summary>
    public IDictionary<string, object>? Properties { get; init; }
}
