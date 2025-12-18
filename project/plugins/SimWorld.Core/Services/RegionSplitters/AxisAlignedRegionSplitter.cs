using System;
using System.Collections.Generic;
using System.Linq;
using SimWorld.Spatial.Abstractions;

namespace SimWorld.Core.Services.RegionSplitters;

/// <summary>
/// Axis-aligned region splitter implementation.
/// </summary>
public class AxisAlignedRegionSplitter : IRegionSplitter
{
    /// <inheritdoc />
    public SplitResult Split(Region parent, int childCount, SplitStrategy strategy, Random rng)
    {
        // For axis-aligned splitting, we'll split along major/minor axes
        var childRegions = new List<Region>();
        var newBoundaries = new List<RegionBoundary>();

        // Determine split axis (alternate between X and Y for variety)
        bool splitAlongX = childCount % 2 == 0;

        // Calculate split positions
        var splitPositions = CalculateSplitPositions(parent, childCount, splitAlongX);

        for (int i = 0; i < childCount; i++)
        {
            var childRegionId = RegionId.Create(parent.WorldId, parent.Level + 1, i);
            var childVertices = GenerateAxisAlignedChildVertices(parent, splitPositions[i], i, childCount, splitAlongX);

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
            Metadata = $"Split {parent.Id.Value} into {childCount} children using axis-aligned strategy"
        };
    }

    /// <summary>
    /// Calculates split positions for axis-aligned splitting.
    /// </summary>
    private List<double> CalculateSplitPositions(Region parent, int childCount, bool splitAlongX)
    {
        var positions = new List<double>();

        if (splitAlongX)
        {
            // Split along X-axis (vertical splits)
            var minX = parent.Vertices.Min(v => v.X);
            var maxX = parent.Vertices.Max(v => v.X);
            var width = maxX - minX;

            for (int i = 1; i <= childCount; i++)
            {
                positions.Add(minX + (width * i) / (childCount + 1));
            }
        }
        else
        {
            // Split along Y-axis (horizontal splits)
            var minY = parent.Vertices.Min(v => v.Y);
            var maxY = parent.Vertices.Max(v => v.Y);
            var height = maxY - minY;

            for (int i = 1; i <= childCount; i++)
            {
                positions.Add(minY + (height * i) / (childCount + 1));
            }
        }

        return positions;
    }

    /// <summary>
    /// Generates child vertices for axis-aligned splitting.
    /// </summary>
    private List<Point2> GenerateAxisAlignedChildVertices(Region parent, double splitPosition, int childIndex, int childCount, bool splitAlongX)
    {
        var childVertices = new List<Point2>();

        if (splitAlongX)
        {
            // Vertical split - create rectangles
            var minX = parent.Vertices.Min(v => v.X);
            var maxX = parent.Vertices.Max(v => v.X);
            var minY = parent.Vertices.Min(v => v.Y);
            var maxY = parent.Vertices.Max(v => v.Y);

            var childWidth = (maxX - minX) / (childCount + 1);
            var childX = minX + (childIndex * childWidth);
            var nextChildX = childX + childWidth;

            // Create rectangle for this child
            childVertices.Add(new Point2(childX, minY));
            childVertices.Add(new Point2(nextChildX, minY));
            childVertices.Add(new Point2(nextChildX, maxY));
            childVertices.Add(new Point2(childX, maxY));
        }
        else
        {
            // Horizontal split - create rectangles
            var minX = parent.Vertices.Min(v => v.X);
            var maxX = parent.Vertices.Max(v => v.X);
            var minY = parent.Vertices.Min(v => v.Y);
            var maxY = parent.Vertices.Max(v => v.Y);

            var childHeight = (maxY - minY) / (childCount + 1);
            var childY = minY + (childIndex * childHeight);
            var nextChildY = childY + childHeight;

            // Create rectangle for this child
            childVertices.Add(new Point2(minX, childY));
            childVertices.Add(new Point2(maxX, childY));
            childVertices.Add(new Point2(maxX, nextChildY));
            childVertices.Add(new Point2(minX, nextChildY));
        }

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
            Type = BoundaryType.Internal,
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
        // Note: In a real implementation, we would have access to parent region
        // For this simplified version, we'll just use the first vertex of each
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
