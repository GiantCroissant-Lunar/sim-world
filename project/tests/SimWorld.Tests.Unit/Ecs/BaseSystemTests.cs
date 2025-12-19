using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Ecs;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs;

public sealed class BaseSystemTests
{
    private sealed class FakeEventStore : IEventStore
    {
        public List<WorldEvent> AppendedEvents { get; } = new();

        public Task<WorldEvent> AppendEvent(WorldEvent @event, CancellationToken cancellationToken = default)
        {
            AppendedEvents.Add(@event);
            return Task.FromResult(@event);
        }

        public Task<WorldEvent?> GetLastEvent(string worldId, CancellationToken cancellationToken = default)
        {
            var last = AppendedEvents.LastOrDefault(e => e.WorldId == worldId);
            return Task.FromResult<WorldEvent?>(last);
        }

        public Task<IReadOnlyList<WorldEvent>> QueryEvents(EventQuery query, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<WorldEvent> result = AppendedEvents
                .Where(e => e.WorldId == query.WorldId)
                .ToList()
                .AsReadOnly();

            return Task.FromResult(result);
        }

        public Task<HashChainVerificationResult> VerifyIntegrity(string worldId, CancellationToken cancellationToken = default)
        {
            var result = new HashChainVerificationResult
            {
                WorldId = worldId,
                IsValid = true,
                EventsChecked = AppendedEvents.LongCount(e => e.WorldId == worldId)
            };

            return Task.FromResult(result);
        }
    }

    private sealed class FakeClock : ICanonicalClock
    {
        public CanonicalTick CurrentTick { get; private set; } = new(0);

        public EpochMarker CurrentEpoch { get; private set; } = new()
        {
            Name = "Test",
            StartTick = new CanonicalTick(0),
            EndTickExclusive = null
        };

        public void Advance(long ticks = 1)
        {
            CurrentTick = CurrentTick + ticks;
        }
    }

    private readonly record struct Position(int Value);

    private sealed class TestSystem : BaseSystem
    {
        public bool Ran { get; private set; }

        public TestSystem(SimulationWorld world, IEventStore eventStore, ICanonicalClock clock)
            : base(world, eventStore, clock)
        {
        }

        public override Task UpdateAsync(CancellationToken cancellationToken = default)
        {
            Ran = true;

            // Interact with world: create an entity with a simple component.
            var entity = World.CreateEntity(new Position(1));

            // Interact with clock: advance by one tick.
            Clock.Advance();

            // Emit a simple test event.
            var @event = new WorldEvent
            {
                Id = Guid.NewGuid().ToString("N"),
                WorldId = "test-world",
                SchemaVersion = 1,
                Tick = Clock.CurrentTick.Value,
                RecordedAt = DateTimeOffset.UtcNow,
                EventType = "Test",
                DomainLayer = "Test",
                EntityType = "TestEntity",
                EntityId = entity.Id.ToString(),
                Payload = JsonDocument.Parse("{}"),
                PreviousHash = null,
                Hash = string.Empty,
                CausalEventId = null,
                CausalChainId = null,
                Description = "Test event",
                SignificanceScore = null
            };

            return EventStore.AppendEvent(@event, cancellationToken);
        }
    }

    [Fact]
    public async Task System_can_access_world_and_clock()
    {
        using var world = SimulationWorld.Create();
        var store = new FakeEventStore();
        var clock = new FakeClock();

        var system = new TestSystem(world, store, clock);

        var beforeTick = clock.CurrentTick;

        await system.UpdateAsync();

        Assert.True(system.Ran);
        Assert.True(clock.CurrentTick > beforeTick);
    }

    [Fact]
    public async Task System_can_emit_events()
    {
        using var world = SimulationWorld.Create();
        var store = new FakeEventStore();
        var clock = new FakeClock();

        var system = new TestSystem(world, store, clock);

        await system.UpdateAsync();

        Assert.Single(store.AppendedEvents);
        var evt = store.AppendedEvents[0];

        Assert.Equal("test-world", evt.WorldId);
        Assert.Equal(clock.CurrentTick.Value, evt.Tick);
    }
}
