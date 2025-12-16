using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Ecs;
using SimWorld.Climate.Projectors;

namespace SimWorld.Climate.Ecs.Views;

public sealed class ProjectionBackedClimateView : IClimateView
{
    private readonly string _worldId;
    private readonly IClimateProjectionReader _reader;

    public ProjectionBackedClimateView(string worldId, IClimateProjectionReader reader)
    {
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
    }

    public async Task<ClimateData?> GetClimateForRegionAsync(
        string regionId,
        long tick,
        CancellationToken ct = default)
    {
        if (regionId is null) throw new ArgumentNullException(nameof(regionId));

        var state = await _reader.GetLatestStateAsync(_worldId, regionId, tick, ct).ConfigureAwait(false);
        return state?.Data;
    }

    public async Task<IReadOnlyList<string>> GetRegionsInDroughtAsync(
        long tick,
        CancellationToken ct = default)
    {
        var states = await _reader.GetLatestStatesAsync(_worldId, tick, ct).ConfigureAwait(false);

        var regions = states
            .Where(s => s.Data.IsDrought)
            .Select(s => s.Data.RegionId)
            .ToArray();

        return regions;
    }

    public async Task<IReadOnlyList<string>> GetRegionsWithExtremeTempsAsync(
        long tick,
        double? minTemp,
        double? maxTemp,
        CancellationToken ct = default)
    {
        var states = await _reader.GetLatestStatesAsync(_worldId, tick, ct).ConfigureAwait(false);

        IEnumerable<MaterializedClimateState> query = states;

        if (minTemp is not null)
        {
            query = query.Where(s => s.Data.Temperature >= minTemp.Value);
        }

        if (maxTemp is not null)
        {
            query = query.Where(s => s.Data.Temperature <= maxTemp.Value);
        }

        var regions = query
            .Select(s => s.Data.RegionId)
            .ToArray();

        return regions;
    }
}
