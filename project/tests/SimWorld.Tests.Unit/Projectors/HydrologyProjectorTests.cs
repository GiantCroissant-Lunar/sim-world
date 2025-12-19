using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Ecs;
using SimWorld.Abstractions.Events;
using SimWorld.Events.Materialization;
using SimWorld.Hydrology.Ecs.Views;
using SimWorld.Hydrology.Projectors;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Unit.Projectors;

public sealed class HydrologyProjectorTests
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
            DomainLayer = "Hydrology",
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
    public async Task ProjectionBackedHydrologyView_reads_state_from_HydrologyProjector_for_megaflood()
    {
        var worldId = "world_1";
        var regionId = "region_1";

        var store = new InMemoryHydrologyProjectionStore();
        var context = new InMemoryProjectionContext(worldId, 0, store);
        var projector = new HydrologyProjector();

        using var payload = JsonDocument.Parse(
            """
            {
              "source": "IceDamFailure",
              "peakDischarge": 2000000.0,
              "erosionImpact": "CanyonFormation"
            }
            """);

        var evt = CreateEvent(
            worldId,
            tick: 100,
            eventType: Rfc005EventTypes.HydrologyEvents.MegaFlood,
            entityId: regionId,
            payload: payload);

        await projector.ApplyAsync(evt, context, CancellationToken.None);

        var reader = new InMemoryHydrologyProjectionReader(store);
        var view = new ProjectionBackedHydrologyView(worldId, reader);

        var state = await view.GetHydrologyForRegionAsync(regionId, 150, CancellationToken.None);

        Assert.NotNull(state);
        Assert.Equal(regionId, state!.RegionId);
        Assert.Equal(100, state.Tick);
        Assert.Equal(2000000.0, state.LastMegaFloodPeakDischarge);
        Assert.Equal("IceDamFailure", state.LastMegaFloodSource);
        Assert.Equal("CanyonFormation", state.LastMegaFloodErosionImpact);
        Assert.Equal(100, state.LastMegaFloodTick);
    }

    [Fact]
    public async Task ProjectionBackedHydrologyView_filters_regions_with_significant_flooding()
    {
        var worldId = "world_1";
        var store = new InMemoryHydrologyProjectionStore();
        var context = new InMemoryProjectionContext(worldId, 0, store);
        var projector = new HydrologyProjector();

        using var highPayload = JsonDocument.Parse(
            """
            {
              "source": "IceDamFailure",
              "peakDischarge": 2000000.0,
              "erosionImpact": "CanyonFormation"
            }
            """);
        var highEvt = CreateEvent(
            worldId,
            tick: 50,
            eventType: Rfc005EventTypes.HydrologyEvents.MegaFlood,
            entityId: "region_high",
            payload: highPayload);
        await projector.ApplyAsync(highEvt, context, CancellationToken.None);

        using var lowPayload = JsonDocument.Parse(
            """
            {
              "source": "GlacialLakeBurst",
              "peakDischarge": 100000.0,
              "erosionImpact": "MinorErosion"
            }
            """);
        var lowEvt = CreateEvent(
            worldId,
            tick: 60,
            eventType: Rfc005EventTypes.HydrologyEvents.MegaFlood,
            entityId: "region_low",
            payload: lowPayload);
        await projector.ApplyAsync(lowEvt, context, CancellationToken.None);

        var reader = new InMemoryHydrologyProjectionReader(store);
        var view = new ProjectionBackedHydrologyView(worldId, reader);

        var regions = await view.GetRegionsWithSignificantFloodingAsync(100, minPeakDischarge: 1000000.0, CancellationToken.None);

        Assert.Contains("region_high", regions);
        Assert.DoesNotContain("region_low", regions);
    }

    [Fact]
    public async Task ProjectionBackedHydrologyView_filters_regions_with_frequent_megaflooding()
    {
        var worldId = "world_1";
        var store = new InMemoryHydrologyProjectionStore();
        var context = new InMemoryProjectionContext(worldId, 0, store);
        var projector = new HydrologyProjector();

        using var frequentPayload1 = JsonDocument.Parse(
            """
            {
              "source": "IceDamFailure",
              "peakDischarge": 1500000.0,
              "erosionImpact": "CanyonFormation"
            }
            """);
        var frequentEvt1 = CreateEvent(
            worldId,
            tick: 10,
            eventType: Rfc005EventTypes.HydrologyEvents.MegaFlood,
            entityId: "region_frequent",
            payload: frequentPayload1);
        await projector.ApplyAsync(frequentEvt1, context, CancellationToken.None);

        using var frequentPayload2 = JsonDocument.Parse(
            """
            {
              "source": "IceDamFailure",
              "peakDischarge": 1800000.0,
              "erosionImpact": "CanyonDeepening"
            }
            """);
        var frequentEvt2 = CreateEvent(
            worldId,
            tick: 20,
            eventType: Rfc005EventTypes.HydrologyEvents.MegaFlood,
            entityId: "region_frequent",
            payload: frequentPayload2);
        await projector.ApplyAsync(frequentEvt2, context, CancellationToken.None);

        using var rarePayload = JsonDocument.Parse(
            """
            {
              "source": "GlacialLakeBurst",
              "peakDischarge": 1200000.0,
              "erosionImpact": "MinorErosion"
            }
            """);
        var rareEvt = CreateEvent(
            worldId,
            tick: 15,
            eventType: Rfc005EventTypes.HydrologyEvents.MegaFlood,
            entityId: "region_rare",
            payload: rarePayload);
        await projector.ApplyAsync(rareEvt, context, CancellationToken.None);

        var reader = new InMemoryHydrologyProjectionReader(store);
        var view = new ProjectionBackedHydrologyView(worldId, reader);

        var regions = await view.GetRegionsWithFrequentMegaFloodingAsync(
            tick: 100,
            minMegaFloodCount: 2,
            CancellationToken.None);

        Assert.Contains("region_frequent", regions);
        Assert.DoesNotContain("region_rare", regions);
    }

    private sealed class InMemoryHydrologyProjectionStore
    {
        private readonly List<MaterializedHydrologyRegionState> _states = new();

        public void Upsert(MaterializedHydrologyRegionState state)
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

        public IReadOnlyList<MaterializedHydrologyRegionState> GetAll() => _states;
    }

    private sealed class InMemoryProjectionContext : IProjectionContext
    {
        private readonly InMemoryHydrologyProjectionStore _store;

        public InMemoryProjectionContext(string worldId, long tick, InMemoryHydrologyProjectionStore store)
        {
            WorldId = worldId;
            CurrentTick = CanonicalTick.FromLong(tick);
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public string WorldId { get; }

        public CanonicalTick CurrentTick { get; }

        public Task<T?> GetAsync<T>(string collection, string id, CancellationToken cancellationToken = default)
        {
            if (collection == HydrologyProjector.CollectionName && typeof(T) == typeof(MaterializedHydrologyRegionState))
            {
                var state = _store.GetAll().FirstOrDefault(s => s.Id == id);
                return Task.FromResult((T?)(object?)state);
            }

            return Task.FromResult<T?>(default);
        }

        public Task UpsertAsync<T>(string collection, T document, CancellationToken cancellationToken = default)
        {
            if (document is null) throw new ArgumentNullException(nameof(document));

            if (collection == HydrologyProjector.CollectionName && document is MaterializedHydrologyRegionState state)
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

    private sealed class InMemoryHydrologyProjectionReader : IHydrologyProjectionReader
    {
        private readonly InMemoryHydrologyProjectionStore _store;

        public InMemoryHydrologyProjectionReader(InMemoryHydrologyProjectionStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public Task<MaterializedHydrologyRegionState?> GetLatestRegionStateAsync(
            string worldId,
            string regionId,
            long tick,
            CancellationToken cancellationToken = default)
        {
            var state = _store.GetAll()
                .Where(s => s.WorldId == worldId && s.RegionId == regionId && s.Tick <= tick)
                .OrderByDescending(s => s.Tick)
                .FirstOrDefault();

            return Task.FromResult<MaterializedHydrologyRegionState?>(state);
        }

        public Task<IReadOnlyList<MaterializedHydrologyRegionState>> GetLatestRegionStatesAsync(
            string worldId,
            long tick,
            CancellationToken cancellationToken = default)
        {
            var states = _store.GetAll()
                .Where(s => s.WorldId == worldId && s.Tick <= tick)
                .GroupBy(s => s.RegionId)
                .Select(g => g.OrderByDescending(s => s.Tick).First())
                .ToArray();

            return Task.FromResult<IReadOnlyList<MaterializedHydrologyRegionState>>(states);
        }
    }
}
