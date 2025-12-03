using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Projectors;
using Xunit;

namespace SimWorld.Tests.Oracle;

[Trait("Category", "Oracle")]
public sealed class ReplayEngineTests
{
    private sealed class InMemoryEventStore : IEventStore
    {
        private readonly IReadOnlyList<WorldEvent> _events;

        public InMemoryEventStore(IReadOnlyList<WorldEvent> events)
        {
            _events = events ?? throw new ArgumentNullException(nameof(events));
        }

        public Task<WorldEvent> AppendEvent(WorldEvent @event, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<WorldEvent?> GetLastEvent(string worldId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<WorldEvent>> QueryEvents(EventQuery query, CancellationToken cancellationToken = default)
        {
            if (query is null)
            {
                throw new ArgumentNullException(nameof(query));
            }

            var result = new List<WorldEvent>(_events.Count);
            foreach (var evt in _events)
            {
                if (!string.Equals(evt.WorldId, query.WorldId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (query.FromTick.HasValue && evt.Tick < query.FromTick.Value)
                {
                    continue;
                }

                if (query.ToTick.HasValue && evt.Tick > query.ToTick.Value)
                {
                    continue;
                }

                result.Add(evt);
            }

            return Task.FromResult<IReadOnlyList<WorldEvent>>(result);
        }

        public Task<HashChainVerificationResult> VerifyIntegrity(string worldId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class CountingProjector : IProjector
    {
        public int AppliedCount { get; private set; }

        public List<long> AppliedTicks { get; } = new();

        public void Apply(WorldEvent @event)
        {
            if (@event is null)
            {
                throw new ArgumentNullException(nameof(@event));
            }

            AppliedCount++;
            AppliedTicks.Add(@event.Tick);
        }
    }

    private static WorldEvent CreateEvent(string worldId, long tick, string eventType, JsonDocument payload)
    {
        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UnixEpoch,
            EventType = eventType,
            DomainLayer = "World",
            EntityType = "World",
            EntityId = worldId,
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
    public async Task Same_events_produce_same_world_state()
    {
        const string worldId = "world_replay_1";

        using var genesisPayload = JsonDocument.Parse("{}");
        using var epochPayload = JsonDocument.Parse("{\"Name\":\"Biological\"}");
        using var phasePayload = JsonDocument.Parse("{\"NewPhase\":\"Cultural\"}");

        var events = new List<WorldEvent>
        {
            CreateEvent(worldId, 0, "Genesis", genesisPayload),
            CreateEvent(worldId, 10, "EpochStart", epochPayload),
            CreateEvent(worldId, 20, "PhaseTransition", phasePayload)
        };

        var store = new InMemoryEventStore(events);
        var engine = new ReplayEngine(store);

        var projector1 = new WorldStateProjector();
        var projector2 = new WorldStateProjector();

        await engine.RebuildAsync(worldId, projector1);
        await engine.RebuildAsync(worldId, projector2);

        Assert.Equal(projector1.WorldId, projector2.WorldId);
        Assert.Equal(projector1.CurrentTick, projector2.CurrentTick);
        Assert.Equal(projector1.CurrentPhase, projector2.CurrentPhase);
        Assert.Equal(projector1.CurrentEpochName, projector2.CurrentEpochName);
    }

    [Fact]
    public async Task Rebuild_with_tick_range_applies_only_events_in_range()
    {
        const string worldId = "world_replay_range";

        using var genesisPayload = JsonDocument.Parse("{}");
        using var epochPayload = JsonDocument.Parse("{\"Name\":\"Biological\"}");
        using var phasePayload = JsonDocument.Parse("{\"NewPhase\":\"Cultural\"}");

        var events = new List<WorldEvent>
        {
            CreateEvent(worldId, 0, "Genesis", genesisPayload),
            CreateEvent(worldId, 10, "EpochStart", epochPayload),
            CreateEvent(worldId, 20, "PhaseTransition", phasePayload)
        };

        var store = new InMemoryEventStore(events);
        var engine = new ReplayEngine(store);
        var projector = new WorldStateProjector();

        await engine.RebuildAsync(worldId, fromTick: 0, toTick: 10, projector);

        Assert.Equal(worldId, projector.WorldId);
        Assert.Equal(10, projector.CurrentTick);
        // Only Genesis and EpochStart should have been applied, so phase stays at the default
        // value established by Genesis while the epoch name reflects the EpochStart event.
        Assert.Equal("Geological", projector.CurrentPhase);
        Assert.Equal("Biological", projector.CurrentEpochName);
    }

    [Fact]
    public async Task Rebuild_with_no_events_does_not_change_projector_state()
    {
        const string worldId = "world_replay_empty";

        var events = new List<WorldEvent>();
        var store = new InMemoryEventStore(events);
        var engine = new ReplayEngine(store);

        var projector = new WorldStateProjector();

        await engine.RebuildAsync(worldId, projector);

        Assert.Null(projector.WorldId);
        Assert.Equal(0, projector.CurrentTick);
        Assert.Null(projector.CurrentPhase);
        Assert.Null(projector.CurrentEpochName);
    }

    [Fact]
    public async Task Rebuild_with_invalid_tick_range_throws_ArgumentException()
    {
        const string worldId = "world_replay_invalid_range";

        using var payload = JsonDocument.Parse("{}");

        var events = new List<WorldEvent>
        {
            CreateEvent(worldId, 0, "Genesis", payload)
        };

        var store = new InMemoryEventStore(events);
        var engine = new ReplayEngine(store);
        var projector = new WorldStateProjector();

        await Assert.ThrowsAsync<ArgumentException>(
            () => engine.RebuildAsync(worldId, fromTick: 10, toTick: 0, projector));
    }

    [Fact]
    public async Task Rebuild_with_multiple_projectors_updates_all_consistently()
    {
        const string worldId = "world_replay_multiprojector";

        using var genesisPayload = JsonDocument.Parse("{}");
        using var epochPayload = JsonDocument.Parse("{\"Name\":\"Biological\"}");
        using var phasePayload = JsonDocument.Parse("{\"NewPhase\":\"Cultural\"}");

        var events = new List<WorldEvent>
        {
            CreateEvent(worldId, 0, "Genesis", genesisPayload),
            CreateEvent(worldId, 10, "EpochStart", epochPayload),
            CreateEvent(worldId, 20, "PhaseTransition", phasePayload)
        };

        var store = new InMemoryEventStore(events);
        var engine = new ReplayEngine(store);

        var projector1 = new WorldStateProjector();
        var projector2 = new WorldStateProjector();
        var countingProjector = new CountingProjector();

        await engine.RebuildAsync(worldId, new IProjector[] { projector1, projector2, countingProjector });

        // World state projectors should agree on final state.
        Assert.Equal(projector1.WorldId, projector2.WorldId);
        Assert.Equal(projector1.CurrentTick, projector2.CurrentTick);
        Assert.Equal(projector1.CurrentPhase, projector2.CurrentPhase);
        Assert.Equal(projector1.CurrentEpochName, projector2.CurrentEpochName);

        // Counting projector should have seen every event exactly once, in order.
        Assert.Equal(events.Count, countingProjector.AppliedCount);
        Assert.Equal(events.Count, countingProjector.AppliedTicks.Count);
        for (var i = 0; i < events.Count; i++)
        {
            Assert.Equal(events[i].Tick, countingProjector.AppliedTicks[i]);
        }
    }
}
