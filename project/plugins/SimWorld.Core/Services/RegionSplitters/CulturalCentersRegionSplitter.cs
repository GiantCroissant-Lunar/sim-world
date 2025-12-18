using System;
using System.Collections.Generic;
using System.Linq;
using SimWorld.Spatial.Abstractions;

namespace SimWorld.Core.Services.RegionSplitters;

/// <summary>
/// Cultural centers-based region splitter implementation.
/// </summary>
public class CulturalCentersRegionSplitter : IRegionSplitter
{
    /// <inheritdoc />
    public SplitResult Split(Region parent, int childCount, SplitStrategy strategy, Random rng)
    {
        // For cultural centers splitting, we'll split around settlement locations
        var childRegions = new List<Region>();
        var newBoundaries = new List<RegionBoundary>();

        // Simulate cultural centers (in a real implementation, this would use actual settlement data)
        var culturalCenters = GenerateSimulatedCulturalCenters(parent, childCount, rng);

        for (int i = 0; i < childCount; i++)
        {
            var childRegionId = RegionId.Create(parent.WorldId, parent.Level + 1, i);
            var childVertices = GenerateCulturalCenterChildVertices(parent, culturalCenters[i]);

            var childRegion = new Region
            {
                Id = childRegionId,
                WorldId = parent.WorldId,
                Level = parent.Level + 1,
                ParentId = parent.Id,
                ChildIds = new List<RegionId>(),
                NeighborIds = new List<RegionId>(),
                Site = culturalCenters[i],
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
            Metadata = $"Split {parent.Id.Value} into {childCount} children using cultural centers strategy"
        };
    }

    /// <summary>
    /// Generates simulated cultural centers for splitting.
    /// </summary>
    private List<Point2> GenerateSimulatedCulturalCenters(Region parent, int childCount, Random rng)
    {
        var culturalCenters = new List<Point2>();

        for (int i = 0; i < childCount; i++)
        {
            // Generate cultural center within parent bounds
            var x = parent.Vertices.Min(v => v.X) + (parent.Vertices.Max(v => v.X) - parent.Vertices.Min(v => v.X)) * rng.NextDouble();
            var y = parent.Vertices.Min(v => v.Y) + (parent.Vertices.Max(v => v.Y) - parent.Vertices.Min(v => v.Y)) * rng.NextDouble();

            culturalCenters.Add(new Point2(x, y));
        }

        return culturalCenters;
    }

    /// <summary>
    /// Generates child vertices based on cultural centers.
    /// </summary>
    private List<Point2> GenerateCulturalCenterChildVertices(Region parent, Point2 culturalCenter)
    {
        var childVertices = new List<Point2>();

        // Create a polygon centered around the cultural center
        var size = Math.Sqrt(parent.Area.Value / 4) * 0.7;

        // Create vertices around the cultural center
        childVertices.Add(new Point2(culturalCenter.X - size, culturalCenter.Y - size));
        childVertices.Add(new Point2(culturalCenter.X + size, culturalCenter.Y - size));
        childVertices.Add(new Point2(culturalCenter.X + size, culturalCenter.Y + size));
        childVertices.Add(new Point2(culturalCenter.X - size, culturalCenter.Y + size));

        // Ensure CCW winding
        if (!RegionPolygonValidator.IsCounterClockwise(childVertices))
        {
            childVertices.Reverse();
        }

        return childVertices;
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
            Type = BoundaryType.Political, // Cultural boundaries are political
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
