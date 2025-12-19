using System;
using System.Collections.Generic;
using System.Linq;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Core.Services;

/// <summary>
/// Concrete implementation of IRegionMerger for merging regions.
/// </summary>
public class RegionMerger : IRegionMerger
{
    /// <inheritdoc />
    public MergeResult Merge(IReadOnlyList<Region> sourceRegions, RegionId resultRegionId, string cause)
    {
        if (sourceRegions == null || sourceRegions.Count == 0)
        {
            throw new ArgumentException("Source regions list cannot be null or empty");
        }

        if (sourceRegions.Count == 1)
        {
            throw new ArgumentException("Cannot merge a single region");
        }

        // Check that all regions are from the same world
        var worldId = sourceRegions[0].WorldId;
        if (sourceRegions.Any(r => r.WorldId != worldId))
        {
            throw new ArgumentException("All regions must be from the same world");
        }

        // Create merged region
        var mergedRegion = CreateMergedRegion(sourceRegions, resultRegionId);

        // Create result
        var result = new MergeResult
        {
            ResultRegion = mergedRegion,
            DissolvedRegions = sourceRegions.Select(r => r.Id).ToList(),
            UpdatedBoundaries = CreateUpdatedBoundaries(sourceRegions, mergedRegion),
            Metadata = $"Merged {sourceRegions.Count} regions into {resultRegionId.Value} due to {cause}"
        };

        return result;
    }

    /// <summary>
    /// Creates the merged region from source regions.
    /// </summary>
    private Region CreateMergedRegion(IReadOnlyList<Region> sourceRegions, RegionId resultRegionId)
    {
        // Find the bounding box of all source regions
        var minX = sourceRegions.Min(r => r.Vertices.Min(v => v.X));
        var maxX = sourceRegions.Max(r => r.Vertices.Max(v => v.X));
        var minY = sourceRegions.Min(r => r.Vertices.Min(v => v.Y));
        var maxY = sourceRegions.Max(r => r.Vertices.Max(v => v.Y));

        // Create a simple bounding polygon (simplified)
        var mergedVertices = new List<Point2>
        {
            new Point2(minX, minY),
            new Point2(maxX, minY),
            new Point2(maxX, maxY),
            new Point2(minX, maxY)
        };

        // Ensure CCW winding
        if (!RegionPolygonValidator.IsCounterClockwise(mergedVertices))
        {
            mergedVertices.Reverse();
        }

        if (!RegionPolygonValidator.IsValid(mergedVertices, out var error))
        {
            throw new InvalidOperationException($"Merged region {resultRegionId.Value} has invalid polygon: {error}");
        }

        // Calculate merged properties
        var mergedArea = RegionPolygonValidator.CalculatePolygonArea(mergedVertices);
        var mergedSite = CalculateMergedSite(sourceRegions);

        // Determine merged region type (use the most specific type from source regions)
        var mergedType = DetermineMergedRegionType(sourceRegions);

        return new Region
        {
            Id = resultRegionId,
            WorldId = sourceRegions[0].WorldId,
            Level = sourceRegions.Min(r => r.Level), // Use minimum level
            ParentId = sourceRegions[0].ParentId, // Use first region's parent
            ChildIds = new List<RegionId>(),
            NeighborIds = GetMergedNeighbors(sourceRegions),
            Site = mergedSite,
            Vertices = mergedVertices,
            Area = new CanonicalArea(mergedArea),
            VoronoiCellIds = null,
            FormedTick = new CanonicalTick(DateTime.UtcNow.Ticks),
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = mergedType,
            Biome = sourceRegions[0].Biome,
            SchemaVersion = 1
        };
    }

    /// <summary>
    /// Calculates the merged site (centroid) from source regions.
    /// </summary>
    private Point2 CalculateMergedSite(IReadOnlyList<Region> sourceRegions)
    {
        double sumX = 0, sumY = 0;
        double totalArea = 0;

        foreach (var region in sourceRegions)
        {
            // Weight by area
            sumX += region.Site.X * region.Area.Value;
            sumY += region.Site.Y * region.Area.Value;
            totalArea += region.Area.Value;
        }

        return new Point2(sumX / totalArea, sumY / totalArea);
    }

    /// <summary>
    /// Determines the merged region type.
    /// </summary>
    private RegionType DetermineMergedRegionType(IReadOnlyList<Region> sourceRegions)
    {
        // Use the most "specific" type (highest in hierarchy)
        // Order: District < Province < Realm < TectonicPlate
        var typePriority = new Dictionary<RegionType, int>
        {
            { RegionType.District, 1 },
            { RegionType.Province, 2 },
            { RegionType.Realm, 3 },
            { RegionType.TectonicPlate, 4 },
            { RegionType.Biome, 5 },
            { RegionType.ClimateZone, 6 },
            { RegionType.Watershed, 7 },
            { RegionType.GridCell, 8 },
            { RegionType.VoronoiCell, 9 }
        };

        var highestPriority = sourceRegions.Max(r => typePriority.GetValueOrDefault(r.Type, 0));
        return sourceRegions.First(r => typePriority.GetValueOrDefault(r.Type, 0) == highestPriority).Type;
    }

    /// <summary>
    /// Gets merged neighbors from source regions.
    /// </summary>
    private List<RegionId> GetMergedNeighbors(IReadOnlyList<Region> sourceRegions)
    {
        // Collect all unique neighbors from source regions
        var neighbors = new HashSet<RegionId>();

        foreach (var region in sourceRegions)
        {
            foreach (var neighborId in region.NeighborIds)
            {
                // Don't include regions that are being merged
                if (!sourceRegions.Any(r => r.Id == neighborId))
                {
                    neighbors.Add(neighborId);
                }
            }
        }

        return neighbors.ToList();
    }

    /// <summary>
    /// Creates updated boundaries after merge.
    /// </summary>
    private List<RegionBoundary> CreateUpdatedBoundaries(IReadOnlyList<Region> sourceRegions, Region mergedRegion)
    {
        var updatedBoundaries = new List<RegionBoundary>();

        // For each source region, update its boundaries to point to the merged region
        foreach (var sourceRegion in sourceRegions)
        {
            // This is simplified - in a real implementation, we would:
            // 1. Find all boundaries involving the source region
            // 2. Update them to involve the merged region
            // 3. Handle boundary consolidation

            // For now, create a simple boundary for each source region
            var boundary = new RegionBoundary
            {
                Id = $"boundary_{sourceRegion.Id.Value}_{mergedRegion.Id.Value}",
                FromRegionId = sourceRegion.Id,
                ToRegionId = mergedRegion.Id,
                EdgeVertices = new List<Point2> { sourceRegion.Site, mergedRegion.Site },
                Length = new CanonicalLength(CalculateDistance(sourceRegion.Site, mergedRegion.Site)),
                Type = BoundaryType.Internal,
                FormedTick = mergedRegion.FormedTick,
                DissolvedTick = null
            };

            updatedBoundaries.Add(boundary);
        }

        return updatedBoundaries;
    }

    /// <summary>
    /// Calculates distance between two points.
    /// </summary>
    private double CalculateDistance(Point2 a, Point2 b)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
