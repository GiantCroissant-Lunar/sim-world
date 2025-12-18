using System;
using System.Collections.Generic;
using System.Linq;
using SimWorld.Spatial.Abstractions;

namespace SimWorld.Core.Utilities;

/// <summary>
/// Bridge for converting build-world data to sim-world canonical units.
/// </summary>
public static class BuildWorldBridge
{
    /// <summary>
    /// Represents a point in 2D space from build-world.
    /// </summary>
    public record BuildWorldPoint2D(double X, double Y);

    /// <summary>
    /// Represents a hierarchical Voronoi cell from build-world.
    /// </summary>
    public record BuildWorldVoronoiCell(
        string HierarchicalId,
        BuildWorldPoint2D Site,
        IReadOnlyList<BuildWorldPoint2D> Vertices,
        double Area,
        int Level,
        string? ParentId
    );

    /// <summary>
    /// Represents region geometry in sim-world canonical units.
    /// </summary>
    public record RegionGeometry(
        string RegionId,
        Point2D<CanonicalLength> Site,
        IReadOnlyList<Point2D<CanonicalLength>> Vertices,
        CanonicalArea Area,
        int Level,
        string? ParentId
    );

    /// <summary>
    /// Represents a point in 2D space with canonical units.
    /// </summary>
    public record Point2D<T>(T X, T Y);

    /// <summary>
    /// Convert build-world double values to canonical length.
    /// Build-world coordinates are interpreted as canonical units.
    /// </summary>
    /// <param name="buildWorldValue">The build-world value.</param>
    /// <returns>Canonical length equivalent.</returns>
    public static CanonicalLength ToCanonicalLength(double buildWorldValue)
    {
        return new CanonicalLength(buildWorldValue);
    }

    /// <summary>
    /// Convert build-world area to canonical area.
    /// Build-world areas are interpreted as canonical square units.
    /// </summary>
    /// <param name="buildWorldArea">The build-world area.</param>
    /// <returns>Canonical area equivalent.</returns>
    public static CanonicalArea ToCanonicalArea(double buildWorldArea)
    {
        return new CanonicalArea(buildWorldArea);
    }

    /// <summary>
    /// Convert HierarchicalVoronoiCell to sim-world RegionGeometry.
    /// All spatial values become canonical units.
    /// </summary>
    /// <param name="cell">The build-world Voronoi cell.</param>
    /// <param name="worldId">The world ID.</param>
    /// <returns>Region geometry with canonical units.</returns>
    public static RegionGeometry ToRegionGeometry(
        BuildWorldVoronoiCell cell,
        string worldId)
    {
        if (cell == null)
            throw new ArgumentNullException(nameof(cell));
        if (string.IsNullOrEmpty(worldId))
            throw new ArgumentException("World ID cannot be null or empty.", nameof(worldId));

        var regionId = $"region_{worldId}_{cell.HierarchicalId}";

        return new RegionGeometry(
            regionId,
            new Point2D<CanonicalLength>(
                ToCanonicalLength(cell.Site.X),
                ToCanonicalLength(cell.Site.Y)
            ),
            cell.Vertices
                .Select(v => new Point2D<CanonicalLength>(
                    ToCanonicalLength(v.X),
                    ToCanonicalLength(v.Y)
                ))
                .ToList(),
            ToCanonicalArea(cell.Area),
            cell.Level,
            !string.IsNullOrEmpty(cell.ParentId)
                ? $"region_{worldId}_{cell.ParentId}"
                : null
        );
    }

    /// <summary>
    /// Convert a collection of build-world Voronoi cells to region geometries.
    /// </summary>
    /// <param name="cells">The build-world Voronoi cells.</param>
    /// <param name="worldId">The world ID.</param>
    /// <returns>Collection of region geometries with canonical units.</returns>
    public static IReadOnlyList<RegionGeometry> ToRegionGeometries(
        IEnumerable<BuildWorldVoronoiCell> cells,
        string worldId)
    {
        if (cells == null)
            throw new ArgumentNullException(nameof(cells));
        if (string.IsNullOrEmpty(worldId))
            throw new ArgumentException("World ID cannot be null or empty.", nameof(worldId));

        return cells
            .Select(cell => ToRegionGeometry(cell, worldId))
            .ToList();
    }

    /// <summary>
    /// Convert build-world point to canonical point.
    /// </summary>
    /// <param name="point">The build-world point.</param>
    /// <returns>Point with canonical units.</returns>
    public static Point2D<CanonicalLength> ToCanonicalPoint(BuildWorldPoint2D point)
    {
        if (point == null)
            throw new ArgumentNullException(nameof(point));

        return new Point2D<CanonicalLength>(
            ToCanonicalLength(point.X),
            ToCanonicalLength(point.Y)
        );
    }

    /// <summary>
    /// Convert build-world points to canonical points.
    /// </summary>
    /// <param name="points">The build-world points.</param>
    /// <returns>Points with canonical units.</returns>
    public static IReadOnlyList<Point2D<CanonicalLength>> ToCanonicalPoints(
        IEnumerable<BuildWorldPoint2D> points)
    {
        if (points == null)
            throw new ArgumentNullException(nameof(points));

        return points
            .Select(ToCanonicalPoint)
            .ToList();
    }

    /// <summary>
    /// Compute polygon area from vertices (using Shoelace formula).
    /// </summary>
    /// <param name="vertices">The polygon vertices.</param>
    /// <returns>The polygon area.</returns>
    public static double ComputePolygonArea(IEnumerable<BuildWorldPoint2D> vertices)
    {
        if (vertices == null)
            throw new ArgumentNullException(nameof(vertices));

        var vertexList = vertices.ToList();
        if (vertexList.Count < 3)
            return 0; // Not a polygon

        double area = 0;
        for (int i = 0; i < vertexList.Count; i++)
        {
            var j = (i + 1) % vertexList.Count;
            area += vertexList[i].X * vertexList[j].Y;
            area -= vertexList[j].X * vertexList[i].Y;
        }

        return Math.Abs(area) / 2.0;
    }

    /// <summary>
    /// Validate that a Voronoi cell has valid geometry.
    /// </summary>
    /// <param name="cell">The cell to validate.</param>
    /// <returns>True if the cell has valid geometry.</returns>
    public static bool IsValidVoronoiCell(BuildWorldVoronoiCell cell)
    {
        if (cell == null)
            return false;

        // Check required fields
        if (string.IsNullOrEmpty(cell.HierarchicalId))
            return false;

        if (cell.Site == null)
            return false;

        if (cell.Vertices == null || cell.Vertices.Count < 3)
            return false; // Need at least 3 vertices for a polygon

        if (cell.Area <= 0)
            return false;

        if (cell.Level < 0)
            return false;

        // Check that vertices form a valid polygon
        var computedArea = ComputePolygonArea(cell.Vertices);
        var areaTolerance = 0.001; // Allow small floating point differences
        return Math.Abs(computedArea - cell.Area) < areaTolerance;
    }

    /// <summary>
    /// Validate that a region geometry has valid canonical units.
    /// </summary>
    /// <param name="region">The region to validate.</param>
    /// <returns>True if the region has valid canonical geometry.</returns>
    public static bool IsValidRegionGeometry(RegionGeometry region)
    {
        if (region == null)
            return false;

        // Check required fields
        if (string.IsNullOrEmpty(region.RegionId))
            return false;

        if (region.Site == null)
            return false;

        if (region.Vertices == null || region.Vertices.Count < 3)
            return false; // Need at least 3 vertices for a polygon

        if (region.Level < 0)
            return false;

        // Check that all values are finite
        if (!double.IsFinite(region.Site.X.Value) || !double.IsFinite(region.Site.Y.Value))
            return false;

        foreach (var vertex in region.Vertices)
        {
            if (!double.IsFinite(vertex.X.Value) || !double.IsFinite(vertex.Y.Value))
                return false;
        }

        if (!double.IsFinite(region.Area.Value))
            return false;

        return true;
    }
}
