using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Abstractions.Events;
using SimWorld.Storage.ArangoDB;

namespace SimWorld.Core.Services;

/// <summary>
/// Concrete implementation of ISpatialRegionService for managing region topology and mutations.
/// </summary>
public class SpatialRegionService : ISpatialRegionService
{
    private readonly IEventStore _eventStore;
    private readonly IRegionRepository _regionRepository;
    private readonly IRegionBoundaryRepository _boundaryRepository;
    private readonly IWorldStateContext _worldStateContext;

    /// <summary>
    /// Initializes a new instance of the SpatialRegionService.
    /// </summary>
    public SpatialRegionService(
        IEventStore eventStore,
        IRegionRepository regionRepository,
        IRegionBoundaryRepository boundaryRepository,
        IWorldStateContext worldStateContext)
    {
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
        _regionRepository = regionRepository ?? throw new ArgumentNullException(nameof(regionRepository));
        _boundaryRepository = boundaryRepository ?? throw new ArgumentNullException(nameof(boundaryRepository));
        _worldStateContext = worldStateContext ?? throw new ArgumentNullException(nameof(worldStateContext));
    }

    /// <inheritdoc />
    public async Task<Region> CreateRegionAsync(
        string worldId,
        RegionId? parentId,
        int level,
        Point2 site,
        IReadOnlyList<Point2> vertices,
        RegionType regionType,
        CanonicalTick formedTick,
        CancellationToken cancellationToken = default)
    {
        var simplifiedVertices = RegionPolygonValidator.RemoveCollinearPoints(vertices);

        // Validate polygon
        if (!RegionPolygonValidator.IsValid(simplifiedVertices, out var error))
        {
            throw new ArgumentException($"Invalid polygon: {error}");
        }

        var regionId = RegionId.Create(worldId, parentId?.Level + 1 ?? 0, level);

        var region = new Region
        {
            Id = regionId,
            WorldId = worldId,
            Level = level,
            ParentId = parentId,
            ChildIds = new List<RegionId>(),
            NeighborIds = new List<RegionId>(),
            Site = site,
            Vertices = simplifiedVertices,
            Area = new CanonicalArea(RegionPolygonValidator.CalculatePolygonArea(simplifiedVertices)),
            VoronoiCellIds = null,
            FormedTick = formedTick,
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = regionType,
            Biome = null,
            SchemaVersion = 1
        };

        // Save region
        await _regionRepository.SaveAsync(region, cancellationToken);

        // Emit RegionFormed event
        var @event = new WorldEvent
        {
            EventId = Guid.NewGuid().ToString(),
            WorldId = worldId,
            EventType = Rfc008EventTypes.SpatialDomain.RegionFormed,
            DomainLayer = "Spatial",
            EntityType = "Region",
            EntityId = region.Id.Value,
            Tick = formedTick.Value,
            Payload = new
            {
                regionId = region.Id.Value,
                parentId = parentId?.Value,
                level = region.Level,
                site = new { x = site.X, y = site.Y },
                vertices = simplifiedVertices.Select(v => new { x = v.X, y = v.Y }).ToList(),
                area = region.Area.Value,
                regionType = region.Type.ToString()
            }
        };

        await _eventStore.AppendEvent(@event, cancellationToken);

        return region;
    }

    /// <inheritdoc />
    public async Task<SplitResult> SplitRegionAsync(
        RegionId regionId,
        int childCount,
        SplitStrategy strategy,
        CancellationToken cancellationToken = default)
    {
        // Get parent region
        var parentRegion = await _regionRepository.GetByIdAsync(regionId.Value, cancellationToken);
        if (parentRegion == null)
        {
            throw new ArgumentException($"Region {regionId.Value} not found");
        }

        // Validate parent polygon
        if (!RegionPolygonValidator.IsValid(parentRegion.Vertices, out var error))
        {
            throw new InvalidOperationException($"Parent region has invalid polygon: {error}");
        }

        // Create splitter based on strategy
        IRegionSplitter splitter = strategy switch
        {
            SplitStrategy.VoronoiSubdivision => new VoronoiRegionSplitter(),
            SplitStrategy.AxisAligned => new AxisAlignedRegionSplitter(),
            SplitStrategy.RiverBased => new RiverBasedRegionSplitter(),
            SplitStrategy.CulturalCenters => new CulturalCentersRegionSplitter(),
            _ => throw new ArgumentOutOfRangeException(nameof(strategy), strategy, null)
        };

        // Perform split
        var result = splitter.Split(parentRegion, childCount, strategy, new Random());

        foreach (var childRegion in result.ChildRegions)
        {
            if (!RegionPolygonValidator.IsValid(childRegion.Vertices, out var childError))
            {
                throw new InvalidOperationException(
                    $"Child region {childRegion.Id.Value} produced by {strategy} split of {parentRegion.Id.Value} has invalid polygon: {childError}");
            }
        }

        if (!RegionPolygonValidator.IsValid(result.UpdatedParent.Vertices, out var updatedParentError))
        {
            throw new InvalidOperationException(
                $"Updated parent region {result.UpdatedParent.Id.Value} after {strategy} split has invalid polygon: {updatedParentError}");
        }

        // Save child regions
        foreach (var childRegion in result.ChildRegions)
        {
            await _regionRepository.SaveAsync(childRegion, cancellationToken);
        }

        // Save updated parent
        await _regionRepository.SaveAsync(result.UpdatedParent, cancellationToken);

        // Save new boundaries
        foreach (var boundary in result.NewBoundaries)
        {
            await _boundaryRepository.SaveAsync(boundary, cancellationToken);
        }

        // Emit RegionSplit event
        var @event = new WorldEvent
        {
            EventId = Guid.NewGuid().ToString(),
            WorldId = parentRegion.WorldId,
            EventType = Rfc008EventTypes.SpatialDomain.RegionSplit,
            DomainLayer = "Spatial",
            EntityType = "Region",
            EntityId = parentRegion.Id.Value,
            Tick = _worldStateContext.GetCurrentTick(parentRegion.WorldId) ?? parentRegion.FormedTick.Value,
            Payload = new
            {
                parentRegionId = parentRegion.Id.Value,
                childRegionIds = result.ChildRegions.Select(r => r.Id.Value).ToList(),
                strategy = strategy.ToString(),
                childCount = childCount
            }
        };

        await _eventStore.AppendEvent(@event, cancellationToken);

        return result;
    }

    /// <inheritdoc />
    public async Task<MergeResult> MergeRegionsAsync(
        IReadOnlyList<RegionId> regionIds,
        RegionId resultRegionId,
        string cause,
        CancellationToken cancellationToken = default)
    {
        // Get source regions
        var sourceRegions = new List<Region>();
        foreach (var regionId in regionIds)
        {
            var region = await _regionRepository.GetByIdAsync(regionId.Value, cancellationToken);
            if (region == null)
            {
                throw new ArgumentException($"Region {regionId.Value} not found");
            }
            sourceRegions.Add(region);
        }

        // Create merger
        var merger = new RegionMerger();

        // Perform merge
        var result = merger.Merge(sourceRegions, resultRegionId, cause);

        // Save result region
        await _regionRepository.SaveAsync(result.ResultRegion, cancellationToken);

        // Update dissolved regions
        foreach (var dissolvedRegionId in result.DissolvedRegions)
        {
            var dissolvedRegion = await _regionRepository.GetByIdAsync(dissolvedRegionId.Value, cancellationToken);
            if (dissolvedRegion != null)
            {
                // Create updated dissolved region with new status
                var updatedDissolvedRegion = dissolvedRegion with
                {
                    Status = RegionStatus.Merged,
                    DissolvedTick = _worldStateContext.GetCurrentTick(dissolvedRegion.WorldId)
                };
                await _regionRepository.SaveAsync(updatedDissolvedRegion, cancellationToken);
            }
        }

        // Save updated boundaries
        foreach (var boundary in result.UpdatedBoundaries)
        {
            await _boundaryRepository.SaveAsync(boundary, cancellationToken);
        }

        // Emit RegionMerge event
        var @event = new WorldEvent
        {
            EventId = Guid.NewGuid().ToString(),
            WorldId = sourceRegions[0].WorldId,
            EventType = Rfc008EventTypes.SpatialDomain.RegionMerge,
            DomainLayer = "Spatial",
            EntityType = "Region",
            EntityId = resultRegionId.Value,
            Tick = _worldStateContext.GetCurrentTick(sourceRegions[0].WorldId) ?? sourceRegions[0].FormedTick.Value,
            Payload = new
            {
                sourceRegionIds = regionIds.Select(r => r.Value).ToList(),
                resultRegionId = resultRegionId.Value,
                dissolvedRegionIds = result.DissolvedRegions.Select(r => r.Value).ToList(),
                cause = cause
            }
        };

        await _eventStore.AppendEvent(@event, cancellationToken);

        return result;
    }

    /// <inheritdoc />
    public async Task<BoundaryChangeResult> ChangeBoundaryAsync(
        string boundaryId,
        IReadOnlyList<Point2> newEdgeVertices,
        string cause,
        CancellationToken cancellationToken = default)
    {
        // Get existing boundary
        var existingBoundary = await _boundaryRepository.GetByIdAsync(boundaryId, cancellationToken);
        if (existingBoundary == null)
        {
            throw new ArgumentException($"Boundary {boundaryId} not found");
        }

        // Validate new edge
        if (newEdgeVertices.Count < 2)
        {
            throw new ArgumentException("New edge must have at least 2 vertices");
        }

        // Create boundary changer
        var boundaryChanger = new RegionBoundaryChanger();

        // Perform boundary change
        var result = boundaryChanger.ChangeBoundary(boundaryId, newEdgeVertices, cause);

        // Save updated boundary
        await _boundaryRepository.SaveAsync(result.UpdatedBoundary, cancellationToken);

        // Emit BoundaryChange event
        var @event = new WorldEvent
        {
            EventId = Guid.NewGuid().ToString(),
            WorldId = existingBoundary.FromRegionId.Value.Split('_')[1], // Extract worldId from regionId
            EventType = Rfc008EventTypes.SpatialDomain.BoundaryChange,
            DomainLayer = "Spatial",
            EntityType = "RegionBoundary",
            EntityId = boundaryId,
            Tick = _worldStateContext.GetCurrentTick(existingBoundary.FromRegionId.Value.Split('_')[1]) ?? existingBoundary.FormedTick.Value,
            Payload = new
            {
                boundaryId = boundaryId,
                fromRegionId = existingBoundary.FromRegionId.Value,
                toRegionId = existingBoundary.ToRegionId.Value,
                oldEdgeVertices = existingBoundary.EdgeVertices.Select(v => new { x = v.X, y = v.Y }).ToList(),
                newEdgeVertices = newEdgeVertices.Select(v => new { x = v.X, y = v.Y }).ToList(),
                areaTransferred = result.AreaTransferred,
                cause = cause
            }
        };

        await _eventStore.AppendEvent(@event, cancellationToken);

        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RegionId>> GetNeighborsAsync(RegionId regionId, CancellationToken cancellationToken = default)
    {
        var region = await _regionRepository.GetByIdAsync(regionId.Value, cancellationToken);
        if (region == null)
        {
            throw new ArgumentException($"Region {regionId.Value} not found");
        }

        return region.NeighborIds.ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RegionId>> GetAncestryAsync(RegionId regionId, int maxDepth = 10, CancellationToken cancellationToken = default)
    {
        var ancestry = new List<RegionId>();
        var currentRegionId = regionId;

        for (int depth = 0; depth < maxDepth; depth++)
        {
            var region = await _regionRepository.GetByIdAsync(currentRegionId.Value, cancellationToken);
            if (region == null || region.ParentId == null)
            {
                break;
            }

            ancestry.Add(region.ParentId.Value);
            currentRegionId = region.ParentId.Value;
        }

        return ancestry;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RegionId>> GetChildrenAsync(RegionId parentRegionId, CancellationToken cancellationToken = default)
    {
        var region = await _regionRepository.GetByIdAsync(parentRegionId.Value, cancellationToken);
        if (region == null)
        {
            throw new ArgumentException($"Region {parentRegionId.Value} not found");
        }

        return region.ChildIds.ToList();
    }

    /// <inheritdoc />
    public async Task<bool> ValidateRegionPolygonAsync(RegionId regionId, CancellationToken cancellationToken = default)
    {
        var region = await _regionRepository.GetByIdAsync(regionId.Value, cancellationToken);
        if (region == null)
        {
            throw new ArgumentException($"Region {regionId.Value} not found");
        }

        return RegionPolygonValidator.IsValid(region.Vertices, out _);
    }

    /// <inheritdoc />
    public async Task<RegionVoronoiMapping?> GetVoronoiMappingAsync(RegionId regionId, CancellationToken cancellationToken = default)
    {
        // This would be implemented with actual Voronoi mapping logic
        // For now, return null as placeholder
        return null;
    }
}
