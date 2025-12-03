using System.Collections.Concurrent;
using SimWorld.Abstractions.Ecs;

namespace SimWorld.Ecs.Views;

/// <summary>
/// In-memory implementation of IRegionTopologyView for ECS worlds.
/// </summary>
/// <remarks>
/// Per RFC-012 §5.3, this shared read model provides region topology data
/// to all worlds without requiring direct database access. Data is projected
/// from events by the orchestrator or projectors.
/// </remarks>
public sealed class InMemoryRegionTopologyView : IRegionTopologyView
{
    private readonly ConcurrentDictionary<string, RegionView> _regions = new();
    private readonly ConcurrentDictionary<string, HashSet<string>> _neighbors = new();
    private readonly ConcurrentDictionary<string, HashSet<string>> _biomeIndex = new();

    /// <inheritdoc />
    public Task<RegionView?> GetRegionAsync(string regionId, CancellationToken ct = default)
    {
        _regions.TryGetValue(regionId, out var region);
        return Task.FromResult(region);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<RegionView>> GetNeighborsAsync(string regionId, CancellationToken ct = default)
    {
        if (!_neighbors.TryGetValue(regionId, out var neighborIds))
        {
            return Task.FromResult<IReadOnlyList<RegionView>>(Array.Empty<RegionView>());
        }

        var neighbors = neighborIds
            .Where(id => _regions.ContainsKey(id))
            .Select(id => _regions[id])
            .ToList();

        return Task.FromResult<IReadOnlyList<RegionView>>(neighbors);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<RegionView>> GetRegionsByBiomeAsync(string biome, CancellationToken ct = default)
    {
        if (!_biomeIndex.TryGetValue(biome, out var regionIds))
        {
            return Task.FromResult<IReadOnlyList<RegionView>>(Array.Empty<RegionView>());
        }

        var regions = regionIds
            .Where(id => _regions.ContainsKey(id))
            .Select(id => _regions[id])
            .ToList();

        return Task.FromResult<IReadOnlyList<RegionView>>(regions);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<RegionView>> GetAllRegionsAsync(CancellationToken ct = default)
    {
        return Task.FromResult<IReadOnlyList<RegionView>>(_regions.Values.ToList());
    }

    /// <summary>
    /// Adds or updates a region in the view.
    /// </summary>
    /// <param name="region">The region to add or update.</param>
    public void UpsertRegion(RegionView region)
    {
        ArgumentNullException.ThrowIfNull(region);

        // Remove from old biome index if updating
        if (_regions.TryGetValue(region.Id, out var existing) && existing.Biome != null)
        {
            if (_biomeIndex.TryGetValue(existing.Biome, out var oldBiomeRegions))
            {
                oldBiomeRegions.Remove(region.Id);
            }
        }

        // Add/update region
        _regions[region.Id] = region;

        // Update biome index
        if (region.Biome != null)
        {
            var biomeRegions = _biomeIndex.GetOrAdd(region.Biome, _ => new HashSet<string>());
            biomeRegions.Add(region.Id);
        }
    }

    /// <summary>
    /// Removes a region from the view.
    /// </summary>
    /// <param name="regionId">The region identifier to remove.</param>
    /// <returns>True if the region was removed; otherwise, false.</returns>
    public bool RemoveRegion(string regionId)
    {
        if (!_regions.TryRemove(regionId, out var removed))
        {
            return false;
        }

        // Remove from biome index
        if (removed.Biome != null && _biomeIndex.TryGetValue(removed.Biome, out var biomeRegions))
        {
            biomeRegions.Remove(regionId);
        }

        // Remove from neighbor lists
        _neighbors.TryRemove(regionId, out _);
        foreach (var neighborSet in _neighbors.Values)
        {
            neighborSet.Remove(regionId);
        }

        return true;
    }

    /// <summary>
    /// Sets the neighbors for a region.
    /// </summary>
    /// <param name="regionId">The region identifier.</param>
    /// <param name="neighborIds">The neighbor region identifiers.</param>
    public void SetNeighbors(string regionId, IEnumerable<string> neighborIds)
    {
        ArgumentNullException.ThrowIfNull(neighborIds);

        var neighborSet = new HashSet<string>(neighborIds);
        _neighbors[regionId] = neighborSet;

        // Ensure bidirectional relationship
        foreach (var neighborId in neighborSet)
        {
            var otherNeighbors = _neighbors.GetOrAdd(neighborId, _ => new HashSet<string>());
            otherNeighbors.Add(regionId);
        }
    }

    /// <summary>
    /// Adds a neighbor relationship between two regions.
    /// </summary>
    /// <param name="regionId1">First region identifier.</param>
    /// <param name="regionId2">Second region identifier.</param>
    public void AddNeighborRelationship(string regionId1, string regionId2)
    {
        var neighbors1 = _neighbors.GetOrAdd(regionId1, _ => new HashSet<string>());
        neighbors1.Add(regionId2);

        var neighbors2 = _neighbors.GetOrAdd(regionId2, _ => new HashSet<string>());
        neighbors2.Add(regionId1);
    }

    /// <summary>
    /// Clears all data from the view.
    /// </summary>
    public void Clear()
    {
        _regions.Clear();
        _neighbors.Clear();
        _biomeIndex.Clear();
    }

    /// <summary>
    /// Gets the total number of regions in the view.
    /// </summary>
    public int Count => _regions.Count;
}
