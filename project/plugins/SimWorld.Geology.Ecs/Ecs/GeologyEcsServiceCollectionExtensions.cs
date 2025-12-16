using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions.Ecs;
using SimWorld.Geology.Projectors;

namespace SimWorld.Geology.Ecs;

public static class GeologyEcsServiceCollectionExtensions
{
    public static IServiceCollection AddGeologyEcsProjectionView(
        this IServiceCollection services,
        string worldId)
    {
        services.AddSingleton<IGeologyView>(sp =>
        {
            var reader = sp.GetRequiredService<IGeologyProjectionReader>();
            return new ProjectionBackedGeologyViewAdapter(worldId, reader);
        });

        return services;
    }

    private sealed class ProjectionBackedGeologyViewAdapter : IGeologyView
    {
        private readonly string _worldId;
        private readonly IGeologyProjectionReader _reader;

        public ProjectionBackedGeologyViewAdapter(string worldId, IGeologyProjectionReader reader)
        {
            _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        }

        public async Task<GeologyRegionState?> GetGeologyForRegionAsync(
            string regionId,
            long tick,
            CancellationToken ct = default)
        {
            if (regionId is null) throw new ArgumentNullException(nameof(regionId));

            var materialized = await _reader.GetLatestRegionStateAsync(_worldId, regionId, tick, ct)
                .ConfigureAwait(false);

            if (materialized is null)
            {
                return null;
            }

            return new GeologyRegionState(
                RegionId: materialized.RegionId,
                Tick: materialized.Tick,
                TerrainSourceKind: materialized.TerrainSourceKind,
                ExternalSourceId: materialized.ExternalSourceId,
                ExternalSourceVersion: materialized.ExternalSourceVersion,
                ExternalImportMode: materialized.ExternalImportMode,
                ResolutionMeters: materialized.ResolutionMeters,
                Checksum: materialized.Checksum,
                CumulativeUplift: materialized.CumulativeUplift,
                CumulativeDeltaGrowth: materialized.CumulativeDeltaGrowth,
                LastUpliftTick: materialized.LastUpliftTick,
                LastErosionEpochTick: materialized.LastErosionEpochTick);
        }

        public async Task<IReadOnlyList<string>> GetRegionsWithSignificantUpliftAsync(
            long tick,
            double minCumulativeUplift,
            CancellationToken ct = default)
        {
            var states = await _reader.GetLatestRegionStatesAsync(_worldId, tick, ct)
                .ConfigureAwait(false);

            var regions = states
                .Where(s => s.CumulativeUplift >= minCumulativeUplift)
                .Select(s => s.RegionId)
                .ToArray();

            return regions;
        }
    }
}
