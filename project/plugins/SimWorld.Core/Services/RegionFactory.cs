using System;
using System.Collections.Generic;
using System.Linq;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Core.Services;

/// <summary>
/// Factory for creating sim-world Region entities from build-world hierarchical Voronoi cells.
/// See RFC-008 §10.4 for workflow specification.
/// </summary>
public sealed class RegionFactory : IRegionFactory
{
    /// <inheritdoc />
    public Region CreateFromVoronoiCell(
        string worldId,
        string hierarchicalId,
        Point2 site,
        IReadOnlyList<Point2> vertices,
        RegionId? parentId,
        CanonicalTick formedTick)
    {
        if (string.IsNullOrWhiteSpace(worldId))
            throw new ArgumentException("World ID cannot be null or empty", nameof(worldId));
        if (string.IsNullOrWhiteSpace(hierarchicalId))
            throw new ArgumentException("Hierarchical ID cannot be null or empty", nameof(hierarchicalId));
        if (vertices is null || vertices.Count < 3)
            throw new ArgumentException("Vertices must contain at least 3 points", nameof(vertices));

        var simplifiedVertices = RegionPolygonValidator.RemoveCollinearPoints(vertices);
        var ccwVertices = RegionPolygonValidator.EnsureCounterClockwise(simplifiedVertices);

        if (!RegionPolygonValidator.IsValid(ccwVertices, out var error))
        {
            throw new ArgumentException($"Invalid Voronoi cell polygon for {hierarchicalId}: {error}", nameof(vertices));
        }

        var hierarchyPath = ParseHierarchyPath(hierarchicalId);
        var level = hierarchyPath.Length - 1;
        var regionId = RegionId.Create(worldId, hierarchyPath);

        var area = RegionPolygonValidator.CalculatePolygonArea(ccwVertices);

        return new Region
        {
            Id = regionId,
            WorldId = worldId,
            Level = level,
            ParentId = parentId,
            ChildIds = Array.Empty<RegionId>(),
            NeighborIds = Array.Empty<RegionId>(),
            Site = site,
            Vertices = ccwVertices.ToList(),
            Area = new CanonicalArea(area),
            VoronoiCellIds = null,
            FormedTick = formedTick,
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = LevelToRegionType(level),
            Biome = null,
            SchemaVersion = 1
        };
    }

    /// <inheritdoc />
    public IReadOnlyList<Region> ImportLevel(
        string worldId,
        int level,
        IReadOnlyList<HierarchicalVoronoiCell> cells,
        CanonicalTick formedTick)
    {
        if (string.IsNullOrWhiteSpace(worldId))
            throw new ArgumentException("World ID cannot be null or empty", nameof(worldId));
        if (cells is null)
            throw new ArgumentNullException(nameof(cells));

        var regions = new List<Region>(cells.Count);
        var cellLookup = cells.ToDictionary(c => c.HierarchicalId);

        foreach (var cell in cells)
        {
            if (cell.Level != level)
                continue;

            RegionId? parentId = null;
            if (cell.ParentId != null && cellLookup.TryGetValue(cell.ParentId, out _))
            {
                var parentPath = ParseHierarchyPath(cell.ParentId);
                parentId = RegionId.Create(worldId, parentPath);
            }

            var region = CreateFromVoronoiCell(
                worldId,
                cell.HierarchicalId,
                cell.Site,
                cell.Vertices,
                parentId,
                formedTick);

            regions.Add(region);
        }

        // Build neighbor relationships based on shared edges
        BuildNeighborRelationships(regions);

        return regions;
    }

    /// <inheritdoc />
    public Region CreateGridCell(
        string worldId,
        (int X, int Y) gridCoord,
        RegionId containingRegionId,
        double cellSize,
        CanonicalTick formedTick)
    {
        if (string.IsNullOrWhiteSpace(worldId))
            throw new ArgumentException("World ID cannot be null or empty", nameof(worldId));
        if (cellSize <= 0)
            throw new ArgumentException("Cell size must be positive", nameof(cellSize));

        var gridId = $"grid_{gridCoord.X}_{gridCoord.Y}";
        var regionId = new RegionId($"region_{worldId}_{gridId}");

        var minX = gridCoord.X * cellSize;
        var minY = gridCoord.Y * cellSize;
        var maxX = minX + cellSize;
        var maxY = minY + cellSize;

        var site = new Point2(minX + cellSize / 2, minY + cellSize / 2);
        var vertices = new List<Point2>
        {
            new(minX, minY),
            new(maxX, minY),
            new(maxX, maxY),
            new(minX, maxY)
        };

        var simplifiedVertices = RegionPolygonValidator.RemoveCollinearPoints(vertices);

        if (!RegionPolygonValidator.IsValid(simplifiedVertices, out var error))
        {
            throw new InvalidOperationException($"Generated grid cell polygon is invalid: {error}");
        }

        var area = RegionPolygonValidator.CalculatePolygonArea(simplifiedVertices);

        return new Region
        {
            Id = regionId,
            WorldId = worldId,
            Level = 3, // Grid cells are L3+
            ParentId = containingRegionId,
            ChildIds = Array.Empty<RegionId>(),
            NeighborIds = Array.Empty<RegionId>(),
            Site = site,
            Vertices = simplifiedVertices,
            Area = new CanonicalArea(area),
            VoronoiCellIds = null,
            FormedTick = formedTick,
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = RegionType.GridCell,
            Biome = null,
            SchemaVersion = 1
        };
    }

    private static int[] ParseHierarchyPath(string hierarchicalId)
    {
        if (string.IsNullOrWhiteSpace(hierarchicalId))
            return Array.Empty<int>();

        return hierarchicalId.Split('.')
            .Select(int.Parse)
            .ToArray();
    }

    private static RegionType LevelToRegionType(int level) => level switch
    {
        0 => RegionType.TectonicPlate,
        1 => RegionType.Realm,
        2 => RegionType.Province,
        _ => RegionType.District
    };

    private static void BuildNeighborRelationships(List<Region> regions)
    {
        // Build an edge-to-region index for efficient neighbor detection
        var edgeToRegions = new Dictionary<(Point2, Point2), List<Region>>();

        foreach (var region in regions)
        {
            var vertices = region.Vertices;
            for (int i = 0; i < vertices.Count; i++)
            {
                var p1 = vertices[i];
                var p2 = vertices[(i + 1) % vertices.Count];

                // Normalize edge direction for consistent lookup
                var edge = NormalizeEdge(p1, p2);

                if (!edgeToRegions.TryGetValue(edge, out var edgeRegions))
                {
                    edgeRegions = new List<Region>();
                    edgeToRegions[edge] = edgeRegions;
                }
                edgeRegions.Add(region);
            }
        }

        // Build neighbor sets
        var neighborSets = regions.ToDictionary(r => r.Id, _ => new HashSet<RegionId>());

        foreach (var (_, sharedRegions) in edgeToRegions)
        {
            if (sharedRegions.Count == 2)
            {
                var r1 = sharedRegions[0];
                var r2 = sharedRegions[1];
                neighborSets[r1.Id].Add(r2.Id);
                neighborSets[r2.Id].Add(r1.Id);
            }
        }

        // Update regions with neighbor IDs (regions are immutable, so we replace in-place in the list)
        for (int i = 0; i < regions.Count; i++)
        {
            var region = regions[i];
            var neighbors = neighborSets[region.Id].ToList();
            regions[i] = region with { NeighborIds = neighbors };
        }
    }

    private static (Point2, Point2) NormalizeEdge(Point2 p1, Point2 p2)
    {
        // Ensure consistent ordering for edge lookup
        if (p1.X < p2.X || (Math.Abs(p1.X - p2.X) < RegionPolygonValidator.Epsilon && p1.Y < p2.Y))
            return (p1, p2);
        return (p2, p1);
    }
}
