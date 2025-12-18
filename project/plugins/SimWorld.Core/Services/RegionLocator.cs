using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Spatial.Abstractions;

namespace SimWorld.Core.Services;

/// <summary>
/// Service for locating regions containing specific points.
/// Provides point-in-polygon queries and spatial lookups.
/// See RFC-008 §10.5 for spatial query delegation.
/// </summary>
public sealed class RegionLocator : IRegionLocator
{
    private readonly IRegionRepository _regionRepository;

    public RegionLocator(IRegionRepository regionRepository)
    {
        _regionRepository = regionRepository ?? throw new ArgumentNullException(nameof(regionRepository));
    }

    /// <inheritdoc />
    public async Task<Region?> FindRegionContainingPointAsync(
        Point2 point,
        int level,
        CancellationToken cancellationToken = default)
    {
        var regions = await _regionRepository.GetByLevelAsync(level, cancellationToken);

        foreach (var region in regions)
        {
            if (region.Status != RegionStatus.Active)
                continue;

            if (PointInPolygon.IsInside(point, region.Vertices))
                return region;
        }

        return null;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Region>> FindAllRegionsContainingPointAsync(
        Point2 point,
        CancellationToken cancellationToken = default)
    {
        var result = new List<Region>();

        // Query each level from 0 upward
        for (int level = 0; level <= 3; level++)
        {
            var region = await FindRegionContainingPointAsync(point, level, cancellationToken);
            if (region != null)
            {
                result.Add(region);
            }
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Region>> FindRegionsInExtentAsync(
        CanonicalExtent extent,
        int? level = null,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<Region> regions;

        if (level.HasValue)
        {
            regions = await _regionRepository.GetByLevelAsync(level.Value, cancellationToken);
        }
        else
        {
            regions = await _regionRepository.GetAllAsync(cancellationToken);
        }

        var result = new List<Region>();

        foreach (var region in regions)
        {
            if (region.Status != RegionStatus.Active)
                continue;

            if (RegionIntersectsExtent(region, extent))
            {
                result.Add(region);
            }
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<(Region Region, double Distance)?> FindNearestRegionAsync(
        Point2 point,
        int level,
        double maxDistance,
        CancellationToken cancellationToken = default)
    {
        var regions = await _regionRepository.GetByLevelAsync(level, cancellationToken);

        Region? nearestRegion = null;
        double nearestDistance = double.MaxValue;

        foreach (var region in regions)
        {
            if (region.Status != RegionStatus.Active)
                continue;

            var distance = DistanceToRegion(point, region);

            if (distance < nearestDistance && distance <= maxDistance)
            {
                nearestDistance = distance;
                nearestRegion = region;
            }
        }

        if (nearestRegion == null)
            return null;

        return (nearestRegion, nearestDistance);
    }

    /// <inheritdoc />
    public async Task<bool> IsPointInRegionAsync(
        Point2 point,
        RegionId regionId,
        CancellationToken cancellationToken = default)
    {
        var region = await _regionRepository.GetByIdAsync(regionId.Value, cancellationToken);

        if (region == null)
            return false;

        return PointInPolygon.IsInside(point, region.Vertices);
    }

    private static bool RegionIntersectsExtent(Region region, CanonicalExtent extent)
    {
        // Quick bounding box check first
        var regionBounds = GetRegionBounds(region.Vertices);

        // Check if bounding boxes overlap
        if (regionBounds.MaxX < extent.MinX || regionBounds.MinX > extent.MaxX ||
            regionBounds.MaxY < extent.MinY || regionBounds.MinY > extent.MaxY)
        {
            return false;
        }

        // Check if any region vertex is inside extent
        foreach (var vertex in region.Vertices)
        {
            if (vertex.X >= extent.MinX && vertex.X <= extent.MaxX &&
                vertex.Y >= extent.MinY && vertex.Y <= extent.MaxY)
            {
                return true;
            }
        }

        // Check if any extent corner is inside region
        var corners = new[]
        {
            new Point2(extent.MinX, extent.MinY),
            new Point2(extent.MaxX, extent.MinY),
            new Point2(extent.MaxX, extent.MaxY),
            new Point2(extent.MinX, extent.MaxY)
        };

        foreach (var corner in corners)
        {
            if (PointInPolygon.IsInside(corner, region.Vertices))
            {
                return true;
            }
        }

        // For more complex cases, we'd need edge intersection tests
        // This is a reasonable approximation for most use cases
        return false;
    }

    private static (double MinX, double MinY, double MaxX, double MaxY) GetRegionBounds(
        IReadOnlyList<Point2> vertices)
    {
        if (vertices.Count == 0)
            return (0, 0, 0, 0);

        var minX = vertices[0].X;
        var minY = vertices[0].Y;
        var maxX = vertices[0].X;
        var maxY = vertices[0].Y;

        for (int i = 1; i < vertices.Count; i++)
        {
            var v = vertices[i];
            if (v.X < minX) minX = v.X;
            if (v.Y < minY) minY = v.Y;
            if (v.X > maxX) maxX = v.X;
            if (v.Y > maxY) maxY = v.Y;
        }

        return (minX, minY, maxX, maxY);
    }

    private static double DistanceToRegion(Point2 point, Region region)
    {
        // If inside, return 0
        if (PointInPolygon.IsInside(point, region.Vertices))
            return 0;

        // Otherwise, find distance to nearest edge
        return Math.Abs(PointInPolygon.SignedDistanceToPolygon(point, region.Vertices));
    }
}
