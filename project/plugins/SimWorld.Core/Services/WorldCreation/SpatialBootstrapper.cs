using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Spatial.Abstractions;
using SimWorld.WorldCreation;
using Plate.TimeDete.Time.Primitives;
using System.Text.Json;
using SimWorld.Geology.Abstractions;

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
        var rng = new Random(checked((int)config.Seed));
        var formedTick = new CanonicalTick(1); // First post-genesis tick for L0 plates

        var extent = config.Scale.WorldExtent;

        // Build a world-extent parent region polygon for subdivision
        var parentVerticesRaw = new List<Point2>
        {
            new(extent.MinX, extent.MinY),
            new(extent.MaxX, extent.MinY),
            new(extent.MaxX, extent.MaxY),
            new(extent.MinX, extent.MaxY)
        };

        var parentVertices = RegionPolygonValidator
            .EnsureCounterClockwise(parentVerticesRaw)
            .ToList();

        if (!RegionPolygonValidator.IsValid(parentVertices, out var parentError))
        {
            throw new InvalidOperationException($"World extent polygon is invalid: {parentError}");
        }

        var parentRegion = new Region
        {
            Id = RegionId.Create(worldId, 0), // synthetic parent id
            WorldId = worldId,
            Level = -1,
            ParentId = null,
            ChildIds = Array.Empty<RegionId>(),
            NeighborIds = Array.Empty<RegionId>(),
            Site = new Point2(
                (extent.MinX + extent.MaxX) / 2.0,
                (extent.MinY + extent.MaxY) / 2.0),
            Vertices = parentVertices,
            Area = new CanonicalArea(RegionPolygonValidator.CalculatePolygonArea(parentVertices)),
            VoronoiCellIds = null,
            FormedTick = formedTick,
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = RegionType.VoronoiCell,
            Biome = null,
            SchemaVersion = 1
        };

        // Use hierarchical Voronoi subdivider as a geometry engine to get L0 cells
        var subdivision = _subdivider.Subdivide(
            parentRegion,
            config.PlateCount,
            new SubdivisionParams
            {
                MinChildArea = RegionPolygonValidator.MinAreaClu2,
                SitePlacement = SitePlacementStrategy.PoissonDisk,
                UseLloydRelaxation = true,
                LloydIterations = 3
            },
            rng);

        var regions = new List<Region>();

        // Convert subdivision cells into L0 tectonic plate regions
        for (var index = 0; index < subdivision.ChildRegions.Count; index++)
        {
            var cell = subdivision.ChildRegions[index];

            var vertices = RegionPolygonValidator.RemoveCollinearPoints(cell.Vertices);

            if (!RegionPolygonValidator.IsValid(vertices, out var error))
            {
                throw new InvalidOperationException(
                    $"Invalid L0 region polygon produced during spatial bootstrap: {error}");
            }

            var regionId = RegionId.Create(worldId, index);

            var region = new Region
            {
                Id = regionId,
                WorldId = worldId,
                Level = 0,
                ParentId = null,
                ChildIds = Array.Empty<RegionId>(),
                NeighborIds = Array.Empty<RegionId>(),
                Site = cell.Site,
                Vertices = vertices,
                Area = new CanonicalArea(RegionPolygonValidator.CalculatePolygonArea(vertices)),
                VoronoiCellIds = cell.VoronoiCellIds,
                FormedTick = formedTick,
                DissolvedTick = null,
                Status = RegionStatus.Active,
                Type = RegionType.TectonicPlate,
                Biome = null,
                SchemaVersion = 1
            };

            regions.Add(region);
        }

        // Build neighbor graph based on shared polygon edges
        var updatedRegions = new List<Region>(regions.Count);
        foreach (var region in regions)
        {
            var neighborIds = ComputeNeighbors(region, regions);
            updatedRegions.Add(region with { NeighborIds = neighborIds });
        }

        // Persist regions and emit RegionFormed events
        foreach (var region in updatedRegions)
        {
            await _regions.SaveAsync(region, ct).ConfigureAwait(false);

            var payload = new
            {
                regionId = region.Id.Value,
                level = region.Level,
                type = region.Type.ToString(),
                site = new { x = region.Site.X, y = region.Site.Y },
                vertices = region.Vertices.Select(v => new { x = v.X, y = v.Y }).ToList(),
                area = region.Area.Value,
                neighborIds = region.NeighborIds.Select(id => id.Value).ToList()
            };

            using var payloadJson = JsonSerializer.SerializeToDocument(payload);

            var worldEvent = new WorldEvent
            {
                Id = Guid.NewGuid().ToString("N"),
                WorldId = worldId,
                SchemaVersion = 1,
                Tick = formedTick.Value,
                RecordedAt = DateTimeOffset.UtcNow,
                EventType = Rfc008EventTypes.SpatialDomain.RegionFormed,
                DomainLayer = "Spatial",
                EntityType = "Region",
                EntityId = region.Id.Value,
                Payload = payloadJson,
                PreviousHash = null,
                Hash = string.Empty,
                CausalEventId = null,
                CausalChainId = null,
                Description = "L0 tectonic plate formed during spatial bootstrap",
                SignificanceScore = 8
            };

            await _events.AppendEvent(worldEvent, ct).ConfigureAwait(false);
        }

        // TODO: Implement border edge creation and associated events when RegionBoundary model is wired
        await CreateBorderEdgesAsync(worldId, updatedRegions, formedTick.Value, ct).ConfigureAwait(false);

        return new SpatialBootstrapResult
        {
            RegionCount = updatedRegions.Count,
            EdgeCount = updatedRegions.Sum(r => r.NeighborIds.Count) / 2
        };
    }
    private static List<RegionId> ComputeNeighbors(Region region, IReadOnlyList<Region> allRegions)
    {
        var neighbors = new List<RegionId>();

        foreach (var other in allRegions)
        {
            if (other.Id == region.Id)
            {
                continue;
            }

            // Simple polygon adjacency check
            if (PolygonsAreAdjacent(region.Vertices, other.Vertices))
            {
                neighbors.Add(other.Id);
            }
        }

        return neighbors;
    }

    private static bool PolygonsAreAdjacent(IReadOnlyList<Point2> poly1, IReadOnlyList<Point2> poly2)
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
