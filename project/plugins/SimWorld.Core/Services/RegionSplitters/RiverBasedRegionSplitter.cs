using System;
using System.Collections.Generic;
using System.Linq;
using SimWorld.Spatial.Abstractions;

namespace SimWorld.Core.Services.RegionSplitters;

/// <summary>
/// River-based region splitter implementation.
/// </summary>
public class RiverBasedRegionSplitter : IRegionSplitter
{
    /// <inheritdoc />
    public SplitResult Split(Region parent, int childCount, SplitStrategy strategy, Random rng)
    {
        // For river-based splitting, we'll split along river boundaries
        var childRegions = new List<Region>();
        var newBoundaries = new List<RegionBoundary>();

        // Simulate river paths (in a real implementation, this would use actual river data)
        var riverPaths = GenerateSimulatedRiverPaths(parent, childCount, rng);

        for (int i = 0; i < childCount; i++)
        {
            var childRegionId = RegionId.Create(parent.WorldId, parent.Level + 1, i);
            var childVertices = GenerateRiverBasedChildVertices(parent, riverPaths[i]);

            var childRegion = new Region
            {
                Id = childRegionId,
                WorldId = parent.WorldId,
                Level = parent.Level + 1,
                ParentId = parent.Id,
                ChildIds = new List<RegionId>(),
                NeighborIds = new List<RegionId>(),
                Site = CalculateChildSite(childVertices),
                Vertices = childVertices,
                Area = new CanonicalArea(RegionPolygonValidator.CalculatePolygonArea(childVertices)),
                VoronoiCellIds = null,
                FormedTick = parent.FormedTick,
                DissolvedTick = null,
                Status = RegionStatus.Active,
                Type = DetermineChildRegionType(parent.Type),
                Biome = parent.Biome,
                SchemaVersion = 1
            };

            childRegions.Add(childRegion);

            // Create boundary between parent and child
            var boundary = CreateBoundary(parent, childRegion, childVertices);
            newBoundaries.Add(boundary);
        }

        // Update parent region
        var updatedParent = parent with
        {
            ChildIds = childRegions.Select(r => r.Id).ToList(),
            Status = RegionStatus.Split
        };

        return new SplitResult
        {
            ChildRegions = childRegions,
            NewBoundaries = newBoundaries,
            UpdatedParent = updatedParent,
            Metadata = $"Split {parent.Id.Value} into {childCount} children using river-based strategy"
        };
    }

    /// <summary>
    /// Generates simulated river paths for splitting.
    /// </summary>
    private List<List<Point2>> GenerateSimulatedRiverPaths(Region parent, int childCount, Random rng)
    {
        var riverPaths = new List<List<Point2>>();

        for (int i = 0; i < childCount; i++)
        {
            var riverPath = new List<Point2>();

            // Create a simple river path (simplified)
            var startX = parent.Vertices.Min(v => v.X) + (parent.Vertices.Max(v => v.X) - parent.Vertices.Min(v => v.X)) * rng.NextDouble();
            var startY = parent.Vertices.Min(v => v.Y) + (parent.Vertices.Max(v => v.Y) - parent.Vertices.Min(v => v.Y)) * rng.NextDouble();

            var endX = parent.Vertices.Min(v => v.X) + (parent.Vertices.Max(v => v.X) - parent.Vertices.Min(v => v.X)) * rng.NextDouble();
            var endY = parent.Vertices.Min(v => v.Y) + (parent.Vertices.Max(v => v.Y) - parent.Vertices.Min(v => v.Y)) * rng.NextDouble();

            // Add start and end points
            riverPath.Add(new Point2(startX, startY));
            riverPath.Add(new Point2(endX, endY));

            riverPaths.Add(riverPath);
        }

        return riverPaths;
    }

    /// <summary>
    /// Generates child vertices based on river paths.
    /// </summary>
    private List<Point2> GenerateRiverBasedChildVertices(Region parent, List<Point2> riverPath)
    {
        var childVertices = new List<Point2>();

        // For now, create a polygon that follows the river path (simplified)
        // In a real implementation, this would use proper watershed algorithms

        // Create a polygon that's offset from the river path
        var offset = Math.Sqrt(parent.Area.Value / 4) * 0.5;

        // Create vertices around the river path
        childVertices.Add(new Point2(riverPath[0].X - offset, riverPath[0].Y - offset));
        childVertices.Add(new Point2(riverPath[1].X - offset, riverPath[1].Y - offset));
        childVertices.Add(new Point2(riverPath[1].X + offset, riverPath[1].Y + offset));
        childVertices.Add(new Point2(riverPath[0].X + offset, riverPath[0].Y + offset));

        // Ensure CCW winding
        if (!RegionPolygonValidator.IsCounterClockwise(childVertices))
        {
            childVertices.Reverse();
        }

        return childVertices;
    }

    /// <summary>
    /// Calculates child site (centroid) from vertices.
    /// </summary>
    private Point2 CalculateChildSite(List<Point2> vertices)
    {
        double sumX = 0, sumY = 0;
        foreach (var vertex in vertices)
        {
            sumX += vertex.X;
            sumY += vertex.Y;
        }

        return new Point2(sumX / vertices.Count, sumY / vertices.Count);
    }

    /// <summary>
    /// Creates a boundary between parent and child regions.
    /// </summary>
    private RegionBoundary CreateBoundary(Region parent, Region child, List<Point2> childVertices)
    {
        // Find shared edge vertices (simplified)
        var sharedVertices = FindSharedVertices(parent.Vertices, childVertices);

        return new RegionBoundary
        {
            Id = $"boundary_{parent.Id.Value}_{child.Id.Value}",
            FromRegionId = parent.Id,
            ToRegionId = child.Id,
            EdgeVertices = sharedVertices,
            Length = new CanonicalLength(CalculateEdgeLength(sharedVertices)),
            Type = BoundaryType.Natural, // River-based boundaries are natural
            FormedTick = parent.FormedTick,
            DissolvedTick = null
        };
    }

    /// <summary>
    /// Determines child region type based on parent type.
    /// </summary>
    private RegionType DetermineChildRegionType(RegionType parentType)
    {
        return parentType switch
        {
            RegionType.TectonicPlate => RegionType.Realm,
            RegionType.Realm => RegionType.Province,
            RegionType.Province => RegionType.District,
            _ => RegionType.District
        };
    }

    /// <summary>
    /// Finds shared vertices between two polygons (simplified).
    /// </summary>
    private List<Point2> FindSharedVertices(IReadOnlyList<Point2> parentVertices, IReadOnlyList<Point2> childVertices)
    {
        // This is a placeholder - real implementation would use proper geometric algorithms
        var sharedVertices = new List<Point2>();

        // For now, return a simple edge between the centroids
        sharedVertices.Add(childVertices[0]);
        sharedVertices.Add(childVertices[1]);

        return sharedVertices;
    }

    /// <summary>
    /// Calculates edge length.
    /// </summary>
    private double CalculateEdgeLength(List<Point2> vertices)
    {
        if (vertices.Count < 2) return 0;

        double length = 0;
        for (int i = 1; i < vertices.Count; i++)
        {
            var dx = vertices[i].X - vertices[i - 1].X;
            var dy = vertices[i].Y - vertices[i - 1].Y;
            length += Math.Sqrt(dx * dx + dy * dy);
        }

        return length;
    }
}
