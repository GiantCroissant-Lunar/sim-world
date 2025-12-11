using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Space;

namespace SimWorld.Window.Avalonia.Services.InMemory;

/// <summary>
/// In-memory implementation of <see cref="IRegionRepository"/> for development/testing.
/// </summary>
public sealed class InMemoryRegionRepository : IRegionRepository
{
    private readonly Dictionary<string, Region> _regions = new();
    private readonly object _lock = new();

    public Task<Region?> GetByIdAsync(string regionId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult(_regions.TryGetValue(regionId, out var region) ? region : null);
        }
    }

    public Task<List<Region>> GetByWorldIdAsync(string worldId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            System.Diagnostics.Debug.WriteLine($"InMemoryRegionRepository.GetByWorldIdAsync: Looking for world {worldId}, total regions in repo: {_regions.Count}");
            var regions = _regions.Values
                .Where(r => r.WorldId == worldId)
                .ToList();
            System.Diagnostics.Debug.WriteLine($"InMemoryRegionRepository.GetByWorldIdAsync: Found {regions.Count} regions for world {worldId}");
            return Task.FromResult(regions);
        }
    }

    public Task<List<Region>> GetByTypeAsync(RegionType regionType, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var regions = _regions.Values
                .Where(r => r.Type == regionType)
                .ToList();
            return Task.FromResult(regions);
        }
    }

    public Task<List<Region>> GetChildrenAsync(string parentRegionId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var regions = _regions.Values
                .Where(r => r.ParentId?.Value == parentRegionId)
                .ToList();
            return Task.FromResult(regions);
        }
    }

    public Task SaveAsync(Region region, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _regions[region.Id.Value] = region;
            System.Diagnostics.Debug.WriteLine($"InMemoryRegionRepository: Saved region {region.Id.Value} for world {region.WorldId}, total regions: {_regions.Count}");
            return Task.CompletedTask;
        }
    }

    public Task DeleteAsync(string regionId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _regions.Remove(regionId);
            return Task.CompletedTask;
        }
    }

    public Task<List<Region>> GetByLevelAsync(int level, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var regions = _regions.Values
                .Where(r => r.Level == level)
                .ToList();
            return Task.FromResult(regions);
        }
    }

    public Task<List<Region>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult(_regions.Values.ToList());
        }
    }

    /// <summary>
    /// Gets all regions (for debugging/inspection).
    /// </summary>
    public IReadOnlyCollection<Region> Regions
    {
        get
        {
            lock (_lock)
            {
                return _regions.Values.ToList().AsReadOnly();
            }
        }
    }

    /// <summary>
    /// Clears all regions.
    /// </summary>
    public void Clear()
    {
        lock (_lock)
        {
            _regions.Clear();
        }
    }
}
