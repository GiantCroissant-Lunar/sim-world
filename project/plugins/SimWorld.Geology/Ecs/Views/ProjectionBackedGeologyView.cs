using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Geology.Projectors;

namespace SimWorld.Geology.Ecs.Views;

/// <summary>
/// Simple projection-backed geology view over MaterializedGeologyRegionState
/// documents. This mirrors ProjectionBackedClimateView but focuses on
/// terrain source and uplift/erosion aggregates.
/// </summary>
public sealed class ProjectionBackedGeologyView
{
    private readonly string _worldId;
    private readonly IGeologyProjectionReader _reader;

    public ProjectionBackedGeologyView(string worldId, IGeologyProjectionReader reader)
    {
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
    }

    public Task<MaterializedGeologyRegionState?> GetRegionStateAsync(
        string regionId,
        long tick,
        CancellationToken ct = default)
    {
        if (regionId is null) throw new ArgumentNullException(nameof(regionId));
        return _reader.GetLatestRegionStateAsync(_worldId, regionId, tick, ct);
    }

    public async Task<IReadOnlyList<string>> GetRegionsWithSignificantUpliftAsync(
        long tick,
        double minCumulativeUplift,
        CancellationToken ct = default)
    {
        var states = await _reader.GetLatestRegionStatesAsync(_worldId, tick, ct).ConfigureAwait(false);

        var regions = states
            .Where(s => s.CumulativeUplift >= minCumulativeUplift)
            .Select(s => s.RegionId)
            .ToArray();

        return regions;
    }
}
