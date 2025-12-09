using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Ecs;
using SimWorld.Hydrology.Projectors;

namespace SimWorld.Hydrology.Ecs.Views;

/// <summary>
/// Projection-backed implementation of <see cref="IHydrologyView"/> that
/// reads materialized hydrology state via an <see cref="IHydrologyProjectionReader"/>.
/// </summary>
public sealed class ProjectionBackedHydrologyView : IHydrologyView
{
    private readonly string _worldId;
    private readonly IHydrologyProjectionReader _reader;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectionBackedHydrologyView"/> class.
    /// </summary>
    public ProjectionBackedHydrologyView(string worldId, IHydrologyProjectionReader reader)
    {
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
    }

    /// <inheritdoc />
    public async Task<HydrologyRegionState?> GetHydrologyForRegionAsync(
        string regionId,
        long tick,
        CancellationToken ct = default)
    {
        if (regionId is null) throw new ArgumentNullException(nameof(regionId));

        var materialized = await _reader
            .GetLatestRegionStateAsync(_worldId, regionId, tick, ct)
            .ConfigureAwait(false);

        if (materialized is null)
        {
            return null;
        }

        return new HydrologyRegionState(
            RegionId: materialized.RegionId,
            Tick: materialized.Tick,
            LastMegaFloodPeakDischarge: materialized.LastMegaFloodPeakDischarge,
            MaxMegaFloodPeakDischarge: materialized.MaxMegaFloodPeakDischarge,
            MegaFloodCount: materialized.MegaFloodCount,
            LastMegaFloodSource: materialized.LastMegaFloodSource,
            LastMegaFloodErosionImpact: materialized.LastMegaFloodErosionImpact,
            LastMegaFloodTick: materialized.LastMegaFloodTick);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetRegionsWithSignificantFloodingAsync(
        long tick,
        double minPeakDischarge,
        CancellationToken ct = default)
    {
        var states = await _reader.GetLatestRegionStatesAsync(_worldId, tick, ct).ConfigureAwait(false);

        var regions = states
            .Where(s => s.LastMegaFloodPeakDischarge.HasValue && s.LastMegaFloodPeakDischarge.Value >= minPeakDischarge)
            .Select(s => s.RegionId)
            .ToArray();

        return regions;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetRegionsWithFrequentMegaFloodingAsync(
        long tick,
        int minMegaFloodCount,
        CancellationToken ct = default)
    {
        var states = await _reader.GetLatestRegionStatesAsync(_worldId, tick, ct).ConfigureAwait(false);

        var regions = states
            .Where(s => s.MegaFloodCount >= minMegaFloodCount)
            .Select(s => s.RegionId)
            .ToArray();

        return regions;
    }
}
