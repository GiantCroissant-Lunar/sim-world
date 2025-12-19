using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Ecs;
using SimWorld.Abstractions.Events;
using SimWorld.Climate.Ecs.Views;
using SimWorld.Climate.Projectors;
using SimWorld.Events.Materialization;
using SimWorld.Time;
using Plate.TimeDete.Time.Primitives;
using Xunit;

namespace SimWorld.Climate.Tests;

public sealed class ClimateProjectionTests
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
            DomainLayer = "Climate",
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
    public async Task ProjectionBackedClimateView_reads_state_from_ClimateProjector()
    {
        var worldId = "world_1";
        var regionId = "region_1";

        var store = new InMemoryClimateProjectionStore();
        var context = new InMemoryProjectionContext(worldId, 0, store);
        var projector = new ClimateProjector();

        using var payload = JsonDocument.Parse(@"{
  ""regionId"": ""region_1"",
  ""temperature"": 30.0,
  ""moisture"": 0.1,
  ""precipitation"": 50.0,
  ""isDrought"": true,
  ""koppenClass"": ""BWh""
}");

        var evt = CreateEvent(
            worldId,
            tick: 100,
            eventType: Rfc005EventTypes.ClimateEvents.Desertification,
            entityId: regionId,
            payload: payload);

        await projector.ApplyAsync(evt, context, CancellationToken.None);

        var reader = new InMemoryClimateProjectionReader(store);
        var view = new ProjectionBackedClimateView(worldId, reader);

        var climate = await view.GetClimateForRegionAsync(regionId, 150, CancellationToken.None);

        Assert.NotNull(climate);
        Assert.Equal(regionId, climate!.RegionId);
        Assert.Equal(100, climate.Tick);
        Assert.Equal(30.0, climate.Temperature);
        Assert.Equal(0.1, climate.Moisture);
        Assert.Equal(50.0, climate.Precipitation);
        Assert.True(climate.IsDrought);
        Assert.Equal("BWh", climate.KoppenClass);
    }

    [Fact]
    public async Task ProjectionBackedClimateView_filters_regions_in_drought()
    {
        var worldId = "world_1";
        var store = new InMemoryClimateProjectionStore();
        var context = new InMemoryProjectionContext(worldId, 0, store);
        var projector = new ClimateProjector();

        // region in drought
        using var droughtPayload = JsonDocument.Parse(@"{
  ""regionId"": ""region_dry"",
  ""temperature"": 35.0,
  ""moisture"": 0.05,
  ""precipitation"": 20.0,
  ""isDrought"": true
}");
        var droughtEvt = CreateEvent(
            worldId,
            tick: 50,
            eventType: Rfc005EventTypes.ClimateEvents.Desertification,
            entityId: "region_dry",
            payload: droughtPayload);
        await projector.ApplyAsync(droughtEvt, context, CancellationToken.None);

        // region not in drought
        using var wetPayload = JsonDocument.Parse(@"{
  ""regionId"": ""region_wet"",
  ""temperature"": 22.0,
  ""moisture"": 0.6,
  ""precipitation"": 200.0,
  ""isDrought"": false
}");
        var wetEvt = CreateEvent(
            worldId,
            tick: 60,
            eventType: Rfc005EventTypes.ClimateEvents.Desertification,
            entityId: "region_wet",
            payload: wetPayload);
        await projector.ApplyAsync(wetEvt, context, CancellationToken.None);

        var reader = new InMemoryClimateProjectionReader(store);
        var view = new ProjectionBackedClimateView(worldId, reader);

        var regions = await view.GetRegionsInDroughtAsync(100, CancellationToken.None);

        Assert.Contains("region_dry", regions);
        Assert.DoesNotContain("region_wet", regions);
    }

    private sealed class InMemoryClimateProjectionStore
    {
        private readonly List<MaterializedClimateState> _states = new();

        public void Upsert(MaterializedClimateState state)
        {
            if (state is null) throw new ArgumentNullException(nameof(state));

            var existingIndex = _states.FindIndex(s => s.Id == state.Id);
            if (existingIndex >= 0)
            {
                _states[existingIndex] = state;
            }
            else
            {
                _states.Add(state);
            }
        }

        public IReadOnlyList<MaterializedClimateState> GetAll() => _states;
    }

    private sealed class InMemoryProjectionContext : IProjectionContext
    {
        private readonly InMemoryClimateProjectionStore _store;

        public InMemoryProjectionContext(string worldId, long tick, InMemoryClimateProjectionStore store)
        {
            WorldId = worldId;
            CurrentTick = CanonicalTick.FromLong(tick);
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public string WorldId { get; }

        public CanonicalTick CurrentTick { get; }

        public Task<T?> GetAsync<T>(string collection, string id, CancellationToken cancellationToken = default)
        {
            // Not needed for these tests
            return Task.FromResult<T?>(default);
        }

        public Task UpsertAsync<T>(string collection, T document, CancellationToken cancellationToken = default)
        {
            if (document is null) throw new ArgumentNullException(nameof(document));

            if (collection == ClimateProjector.CollectionName && document is MaterializedClimateState state)
            {
                _store.Upsert(state);
            }

            return Task.CompletedTask;
        }

        public Task DeleteAsync<T>(string collection, string id, CancellationToken cancellationToken = default)
        {
            // Not needed for these tests
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryClimateProjectionReader : IClimateProjectionReader
    {
        private readonly InMemoryClimateProjectionStore _store;

        public InMemoryClimateProjectionReader(InMemoryClimateProjectionStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public Task<MaterializedClimateState?> GetLatestStateAsync(
            string worldId,
            string regionId,
            long tick,
            CancellationToken cancellationToken = default)
        {
            var state = _store.GetAll()
                .Where(s => s.WorldId == worldId && s.Data.RegionId == regionId && s.Data.Tick <= tick)
                .OrderByDescending(s => s.Data.Tick)
                .FirstOrDefault();

            return Task.FromResult<MaterializedClimateState?>(state);
        }

        public Task<IReadOnlyList<MaterializedClimateState>> GetLatestStatesAsync(
            string worldId,
            long tick,
            CancellationToken cancellationToken = default)
        {
            var states = _store.GetAll()
                .Where(s => s.WorldId == worldId && s.Data.Tick <= tick)
                .GroupBy(s => s.Data.RegionId)
                .Select(g => g.OrderByDescending(s => s.Data.Tick).First())
                .ToArray();

            return Task.FromResult<IReadOnlyList<MaterializedClimateState>>(states);
        }
    }
}
