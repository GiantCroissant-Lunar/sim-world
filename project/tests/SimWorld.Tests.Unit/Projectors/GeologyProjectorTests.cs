using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Events.Materialization;
using SimWorld.Geology.Ecs.Views;
using SimWorld.Geology.Projectors;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Unit.Projectors;

public sealed class GeologyProjectorTests
{
    private static WorldEvent CreateEvent(
        string worldId,
        long tick,
        string eventType,
        string entityId,
        JsonDocument payload)
    {
        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UnixEpoch,
            EventType = eventType,
            DomainLayer = "Geology",
            EntityType = "Region",
            EntityId = entityId,
            Payload = payload,
            PreviousHash = null,
            Hash = new string('0', 64),
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };
    }

    [Fact]
    public async Task ProjectionBackedGeologyView_reads_state_from_GeologyProjector_for_external_heightfield()
    {
        var worldId = "world_1";
        var regionId = "region_1";

        var store = new InMemoryGeologyProjectionStore();
        var context = new InMemoryProjectionContext(worldId, 0, store);
        var projector = new GeologyProjector();

        using var payload = JsonDocument.Parse(
            """
            {
              "sourceId": "SRTM-1arcsec",
              "sourceVersion": "2020.01.01",
              "regionId": "region_1",
              "resolutionMeters": 30.0,
              "crs": "EPSG:4326",
              "importMode": "Fixed",
              "checksum": "sha256:0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"
            }
            """);

        var evt = CreateEvent(
            worldId,
            tick: 100,
            eventType: Rfc005EventTypes.GeologyEvents.ExternalHeightfieldImported,
            entityId: regionId,
            payload: payload);

        await projector.ApplyAsync(evt, context, CancellationToken.None);

        var reader = new InMemoryGeologyProjectionReader(store);
        var view = new ProjectionBackedGeologyView(worldId, reader);

        var state = await view.GetRegionStateAsync(regionId, 150, CancellationToken.None);

        Assert.NotNull(state);
        Assert.Equal(worldId, state!.WorldId);
        Assert.Equal(regionId, state.RegionId);
        Assert.Equal(100, state.Tick);
        Assert.Equal("ExternalHeightfield", state.TerrainSourceKind);
        Assert.Equal("SRTM-1arcsec", state.ExternalSourceId);
        Assert.Equal("2020.01.01", state.ExternalSourceVersion);
        Assert.Equal("Fixed", state.ExternalImportMode);
        Assert.Equal(30.0, state.ResolutionMeters);
        Assert.Equal("sha256:0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef", state.Checksum);
    }

    [Fact]
    public async Task ProjectionBackedGeologyView_filters_regions_with_significant_uplift()
    {
        var worldId = "world_1";
        var store = new InMemoryGeologyProjectionStore();
        var context = new InMemoryProjectionContext(worldId, 0, store);
        var projector = new GeologyProjector();

        using var highPayload = JsonDocument.Parse(
            """
            {
              "upliftAmount": 2.5
            }
            """);
        var highEvt = CreateEvent(
            worldId,
            tick: 50,
            eventType: Rfc005EventTypes.GeologyEvents.PlateUplift,
            entityId: "region_high",
            payload: highPayload);
        await projector.ApplyAsync(highEvt, context, CancellationToken.None);

        using var lowPayload = JsonDocument.Parse(
            """
            {
              "upliftAmount": 0.1
            }
            """);
        var lowEvt = CreateEvent(
            worldId,
            tick: 60,
            eventType: Rfc005EventTypes.GeologyEvents.PlateUplift,
            entityId: "region_low",
            payload: lowPayload);
        await projector.ApplyAsync(lowEvt, context, CancellationToken.None);

        var reader = new InMemoryGeologyProjectionReader(store);
        var view = new ProjectionBackedGeologyView(worldId, reader);

        var regions = await view.GetRegionsWithSignificantUpliftAsync(100, minCumulativeUplift: 1.0, CancellationToken.None);

        Assert.Contains("region_high", regions);
        Assert.DoesNotContain("region_low", regions);
    }

    private sealed class InMemoryGeologyProjectionStore
    {
        private readonly List<MaterializedGeologyRegionState> _states = new();

        public void Upsert(MaterializedGeologyRegionState state)
        {
            var index = _states.FindIndex(s => s.Id == state.Id);
            if (index >= 0)
            {
                _states[index] = state;
            }
            else
            {
                _states.Add(state);
            }
        }

        public IReadOnlyList<MaterializedGeologyRegionState> GetAll() => _states;
    }

    private sealed class InMemoryProjectionContext : IProjectionContext
    {
        private readonly InMemoryGeologyProjectionStore _store;

        public InMemoryProjectionContext(string worldId, long tick, InMemoryGeologyProjectionStore store)
        {
            WorldId = worldId;
            CurrentTick = CanonicalTick.FromLong(tick);
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public string WorldId { get; }

        public CanonicalTick CurrentTick { get; }

        public Task<T?> GetAsync<T>(string collection, string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<T?>(default);
        }

        public Task UpsertAsync<T>(string collection, T document, CancellationToken cancellationToken = default)
        {
            if (document is null) throw new ArgumentNullException(nameof(document));

            if (collection == GeologyProjector.CollectionName && document is MaterializedGeologyRegionState state)
            {
                _store.Upsert(state);
            }

            return Task.CompletedTask;
        }

        public Task DeleteAsync<T>(string collection, string id, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryGeologyProjectionReader : IGeologyProjectionReader
    {
        private readonly InMemoryGeologyProjectionStore _store;

        public InMemoryGeologyProjectionReader(InMemoryGeologyProjectionStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public Task<MaterializedGeologyRegionState?> GetLatestRegionStateAsync(
            string worldId,
            string regionId,
            long tick,
            CancellationToken cancellationToken = default)
        {
            var state = _store.GetAll()
                .Where(s => s.WorldId == worldId && s.RegionId == regionId && s.Tick <= tick)
                .OrderByDescending(s => s.Tick)
                .FirstOrDefault();

            return Task.FromResult<MaterializedGeologyRegionState?>(state);
        }

        public Task<IReadOnlyList<MaterializedGeologyRegionState>> GetLatestRegionStatesAsync(
            string worldId,
            long tick,
            CancellationToken cancellationToken = default)
        {
            var states = _store.GetAll()
                .Where(s => s.WorldId == worldId && s.Tick <= tick)
                .GroupBy(s => s.RegionId)
                .Select(g => g.OrderByDescending(s => s.Tick).First())
                .ToArray();

            return Task.FromResult<IReadOnlyList<MaterializedGeologyRegionState>>(states);
        }
    }
}
