using System.Collections.Concurrent;
using SimWorld.Abstractions.Ecs;

namespace SimWorld.Climate.Ecs.Views;

/// <summary>
/// In-memory implementation of IClimateView for ECS worlds.
/// </summary>
/// <remarks>
/// Per RFC-012 §5.3, this shared read model provides climate data
/// to Eco and Socio-Cultural worlds. The Eco world uses this to
/// determine habitat suitability; the Socio-Cultural world uses
/// this to detect droughts and resource stress.
/// </remarks>
public sealed class InMemoryClimateView : IClimateView
{
    private readonly ConcurrentDictionary<(string RegionId, long Tick), ClimateData> _climateData = new();
    private readonly ConcurrentDictionary<long, HashSet<string>> _droughtIndex = new();
    private long _latestTick;

    /// <summary>
    /// Gets the drought threshold for moisture level.
    /// Regions with moisture below this are considered in drought.
    /// </summary>
    public double DroughtThreshold { get; set; } = 0.2;

    /// <inheritdoc />
    public Task<ClimateData?> GetClimateForRegionAsync(string regionId, long tick, CancellationToken ct = default)
    {
        // Try exact tick first
        if (_climateData.TryGetValue((regionId, tick), out var data))
        {
            return Task.FromResult<ClimateData?>(data);
        }

        // Fall back to latest available tick for this region
        var latestData = _climateData
            .Where(kvp => kvp.Key.RegionId == regionId && kvp.Key.Tick <= tick)
            .OrderByDescending(kvp => kvp.Key.Tick)
            .Select(kvp => kvp.Value)
            .FirstOrDefault();

        return Task.FromResult(latestData);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> GetRegionsInDroughtAsync(long tick, CancellationToken ct = default)
    {
        // Try exact tick
        if (_droughtIndex.TryGetValue(tick, out var regions))
        {
            return Task.FromResult<IReadOnlyList<string>>(regions.ToList());
        }

        // Fall back to latest tick
        var latestDroughtTick = _droughtIndex.Keys
            .Where(t => t <= tick)
            .OrderByDescending(t => t)
            .FirstOrDefault();

        if (latestDroughtTick > 0 && _droughtIndex.TryGetValue(latestDroughtTick, out var latestRegions))
        {
            return Task.FromResult<IReadOnlyList<string>>(latestRegions.ToList());
        }

        return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> GetRegionsWithExtremeTempsAsync(
        long tick,
        double? minTemp,
        double? maxTemp,
        CancellationToken ct = default)
    {
        var extremeRegions = _climateData
            .Where(kvp => kvp.Key.Tick == tick || (kvp.Key.Tick <= tick && kvp.Key.Tick == GetLatestTickForRegion(kvp.Key.RegionId, tick)))
            .Where(kvp =>
            {
                var temp = kvp.Value.Temperature;
                if (minTemp.HasValue && temp < minTemp.Value) return true;
                if (maxTemp.HasValue && temp > maxTemp.Value) return true;
                return false;
            })
            .Select(kvp => kvp.Key.RegionId)
            .Distinct()
            .ToList();

        return Task.FromResult<IReadOnlyList<string>>(extremeRegions);
    }

    /// <summary>
    /// Updates climate data for a region at a specific tick.
    /// </summary>
    /// <param name="data">The climate data to store.</param>
    public void UpdateClimate(ClimateData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        _climateData[(data.RegionId, data.Tick)] = data;

        // Update latest tick tracking
        if (data.Tick > _latestTick)
        {
            _latestTick = data.Tick;
        }

        // Update drought index
        UpdateDroughtIndex(data);
    }

    /// <summary>
    /// Updates climate data for multiple regions at a specific tick.
    /// </summary>
    /// <param name="dataList">The climate data to store.</param>
    public void UpdateClimate(IEnumerable<ClimateData> dataList)
    {
        ArgumentNullException.ThrowIfNull(dataList);

        foreach (var data in dataList)
        {
            UpdateClimate(data);
        }
    }

    /// <summary>
    /// Removes climate data older than the specified tick.
    /// </summary>
    /// <param name="olderThanTick">Remove data from ticks before this value.</param>
    /// <returns>Number of entries removed.</returns>
    public int PruneOldData(long olderThanTick)
    {
        var keysToRemove = _climateData.Keys
            .Where(k => k.Tick < olderThanTick)
            .ToList();

        var removed = 0;
        foreach (var key in keysToRemove)
        {
            if (_climateData.TryRemove(key, out _))
            {
                removed++;
            }
        }

        // Prune drought index
        var droughtTicksToRemove = _droughtIndex.Keys
            .Where(t => t < olderThanTick)
            .ToList();

        foreach (var tick in droughtTicksToRemove)
        {
            _droughtIndex.TryRemove(tick, out _);
        }

        return removed;
    }

    /// <summary>
    /// Clears all climate data.
    /// </summary>
    public void Clear()
    {
        _climateData.Clear();
        _droughtIndex.Clear();
        _latestTick = 0;
    }

    /// <summary>
    /// Gets the total number of climate data entries.
    /// </summary>
    public int Count => _climateData.Count;

    /// <summary>
    /// Gets the latest tick with climate data.
    /// </summary>
    public long LatestTick => _latestTick;

    private void UpdateDroughtIndex(ClimateData data)
    {
        var droughtRegions = _droughtIndex.GetOrAdd(data.Tick, _ => new HashSet<string>());

        if (data.IsDrought || data.Moisture < DroughtThreshold)
        {
            droughtRegions.Add(data.RegionId);
        }
        else
        {
            droughtRegions.Remove(data.RegionId);
        }
    }

    private long GetLatestTickForRegion(string regionId, long maxTick)
    {
        return _climateData.Keys
            .Where(k => k.RegionId == regionId && k.Tick <= maxTick)
            .Select(k => k.Tick)
            .OrderByDescending(t => t)
            .FirstOrDefault();
    }
}
