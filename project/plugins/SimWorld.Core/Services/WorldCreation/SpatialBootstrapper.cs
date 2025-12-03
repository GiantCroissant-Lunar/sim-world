using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Abstractions.Space;
using SimWorld.Abstractions.WorldCreation;
using SimWorld.Abstractions.Time;
using System.Text.Json;
using SimWorld.Abstractions.Geology;

namespace SimWorld.Core.Services.WorldCreation;

/// <summary>
/// Initializes the L0 region graph (tectonic plates).
/// </summary>
public class SpatialBootstrapper
{
    private readonly IHierarchicalVoronoiSubdivider _subdivider;
    private readonly IRegionRepository _regions;
    private readonly IEventStore _events;

    public SpatialBootstrapper(
        IHierarchicalVoronoiSubdivider subdivider,
        IRegionRepository regions,
        IEventStore events)
    {
        _subdivider = subdivider;
        _regions = regions;
        _events = events;
    }

    public async Task<SpatialBootstrapResult> BootstrapAsync(
        string worldId,
        WorldCreationConfig config,
        CancellationToken ct)
    {
        var rng = new Random((int)config.Seed);
        var stageResults = new List<StageResult>();
        var tick = 1; // After genesis

        // Generate L0 sites (plate centers) using Poisson disk sampling
        var sites = GeneratePoissonDiskSites(
            config.Scale.WorldExtent,
            config.PlateCount,
            rng);

        // Create L0 Voronoi tessellation
        var l0Cells = _subdivider.Subdivide(
            new Region // Dummy parent for L0
            {
                Id = RegionId.Create(worldId, "l0_parent"),
                WorldId = worldId,
                Level = -1,
                Vertices = new List<Point2>
                {
                    new Point2(config.Scale.WorldExtent.MinX, config.Scale.WorldExtent.MinY),
                    new Point2(config.Scale.WorldExtent.MaxX, config.Scale.WorldExtent.MinY),
                    new Point2(config.Scale.WorldExtent.MaxX, config.Scale.WorldExtent.MaxY),
                    new Point2(config.Scale.WorldExtent.MinX, config.Scale.WorldExtent.MaxY)
                }
            },
            config.PlateCount,
            new SubdivisionParams
            {
                SitePlacement = SitePlacementStrategy.PoissonDisk,
                UseLloydRelaxation = true,
                LloydIterations = 3
            },
            rng);

        // Convert to Region entities
        var regions = new List<Region>();
        var regionEvents = new List<WorldEvent>();

        foreach (var cell in l0Cells.ChildRegions)
        {
            var region = new Region
            {
                Id = RegionId.Create(worldId, cell.VoronoiCellIds.First()),
                WorldId = worldId,
                Level = 0,
                ParentId = null,
                ChildIds = new List<RegionId>(),
                NeighborIds = new List<RegionId>(),
                Site = cell.Site,
                Vertices = PolygonWinding.EnsureCounterClockwise(cell.Vertices).ToList(),
                Area = new CanonicalArea(ComputePolygonArea(cell.Vertices)),
                VoronoiCellIds = cell.VoronoiCellIds,
                FormedTick = new CanonicalTick(tick),
                DissolvedTick = null,
                Status = RegionStatus.Active,
                Type = RegionType.TectonicPlate
            };

            regions.Add(region);

            // Emit RegionFormed event
            var regionFormedEvent = new WorldEvent
            {
                WorldId = worldId,
                Tick = tick,
                EventType = Rfc008EventTypes.Spatial.RegionFormed,
                DomainLayer = "Spatial",
                EntityType = "Region",
                EntityId = region.Id.Value,
                Payload = JsonSerializer.Serialize(new
                {
                    RegionId = region.Id.Value,
                    Level = region.Level,
                    Area = region.Area.Value,
                    Site = region.Site,
                    Type = region.Type.ToString()
                }),
                PreviousHash = null, // Will be set by event store
                Timestamp = DateTimeOffset.UtcNow
            };

            regionEvents.Add(regionFormedEvent);
        }

        // Build adjacency graph
        foreach (var region in regions)
        {
            var neighbors = ComputeNeighbors(region, regions);
            region.NeighborIds.AddRange(neighbors);
        }

        // Persist regions
        await _regions.BulkInsert(regions, ct);

        // Emit all region events
        foreach (var regionEvent in regionEvents)
        {
            await _events.AppendEvent(regionEvent, ct);
        }

        // Create border edges
        await CreateBorderEdgesAsync(worldId, regions, tick, ct);

        return new SpatialBootstrapResult
        {
            RegionCount = regions.Count,
            EdgeCount = regions.Sum(r => r.NeighborIds.Count) / 2
        };
    }

    private List<Point2> GeneratePoissonDiskSites(
        CanonicalExtent extent,
        int count,
        Random rng)
    {
        // Poisson disk sampling for even distribution
        var sites = new List<Point2>();
        var minDistance = Math.Min(extent.Width, extent.Height) / Math.Sqrt(count * 2);

        // Simplified: uniform random with rejection
        while (sites.Count < count)
        {
            var x = extent.MinX + rng.NextDouble() * extent.Width;
            var y = extent.MinY + rng.NextDouble() * extent.Height;
            var candidate = new Point2(x, y);

            if (sites.All(s => Distance(s, candidate) >= minDistance))
            {
                sites.Add(candidate);
            }
        }

        return sites;
    }

    private List<RegionId> ComputeNeighbors(Region region, List<Region> allRegions)
    {
        var neighbors = new List<RegionId>();

        foreach (var other in allRegions)
        {
            if (other.Id == region.Id) continue;

            // Simple polygon adjacency check
            if (PolygonsAreAdjacent(region.Vertices, other.Vertices))
            {
                neighbors.Add(other.Id);
            }
        }

        return neighbors;
    }

    private bool PolygonsAreAdjacent(List<Point2> poly1, List<Point2> poly2)
    {
        // Check if polygons share any edges
        for (int i = 0; i < poly1.Count; i++)
        {
            var edge1Start = poly1[i];
            var edge1End = poly1[(i + 1) % poly1.Count];

            for (int j = 0; j < poly2.Count; j++)
            {
                var edge2Start = poly2[j];
                var edge2End = poly2[(j + 1) % poly2.Count];

                if ((edge1Start == edge2Start && edge1End == edge2End) ||
                    (edge1Start == edge2End && edge1End == edge2Start))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private double Distance(Point2 a, Point2 b)
    {
        return Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));
    }

    private double ComputePolygonArea(List<Point2> vertices)
    {
        // Shoelace formula
        double area = 0;
        int n = vertices.Count;

        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            area += vertices[i].X * vertices[j].Y;
            area -= vertices[i].Y * vertices[j].X;
        }

        return Math.Abs(area) / 2.0;
    }

    private async Task CreateBorderEdgesAsync(
        string worldId,
        List<Region> regions,
        long tick,
        CancellationToken ct)
    {
        // TODO: Implement border edge creation
        // This would create RegionBoundary entities for each shared edge
    }
}

/// <summary>
/// Result of spatial bootstrap stage.
/// </summary>
public record SpatialBootstrapResult
{
    public required int RegionCount { get; init; }
    public required int EdgeCount { get; init; }
}
