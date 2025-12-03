using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.EventSourcing;
using Xunit;

namespace SimWorld.Tests.Unit.EventSourcing;

public sealed class EventSourcedAggregateTests
{
    private sealed class TestAggregate : EventSourcedAggregate
    {
        private readonly List<WorldEvent> _applied = new();

        public TestAggregate(string worldId, string id)
        {
            WorldId = worldId;
            Id = id;
        }

        public IReadOnlyList<WorldEvent> AppliedEvents => _applied.AsReadOnly();

        public void Raise(WorldEvent evt) => RaiseEvent(evt);

        protected override void ApplyEvent(WorldEvent evt)
        {
            _applied.Add(evt);
        }
    }

    private static WorldEvent CreateEvent(string worldId, string entityId, long tick)
    {
        var payload = JsonDocument.Parse("{\"value\":42}");

        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UnixEpoch.AddSeconds(tick),
            EventType = "TestEvent",
            DomainLayer = "World",
            EntityType = "World",
            EntityId = entityId,
            Payload = payload,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };
    }

    [Fact]
    public void RaiseEvent_StagesEventAndAppliesToState()
    {
        var aggregate = new TestAggregate("world-001", "agg-001");
        var evt = CreateEvent("world-001", "agg-001", 1);

        aggregate.Raise(evt);

        Assert.Single(aggregate.PendingEvents);
        Assert.Same(evt, aggregate.PendingEvents[0]);

        Assert.Single(aggregate.AppliedEvents);
        Assert.Same(evt, aggregate.AppliedEvents[0]);
    }

    [Fact]
    public async Task RaiseEvent_Throws_WhenEventIsNull()
    {
        var aggregate = new TestAggregate("world-001", "agg-001");

        await Assert.ThrowsAsync<ArgumentNullException>(() => Task.Run(() => aggregate.Raise(null!)));
    }

    [Fact]
    public void ClearPendingEvents_RemovesAllStagedEvents()
    {
        var aggregate = new TestAggregate("world-001", "agg-001");

        aggregate.Raise(CreateEvent("world-001", "agg-001", 1));
        aggregate.Raise(CreateEvent("world-001", "agg-001", 2));

        Assert.Equal(2, aggregate.PendingEvents.Count);

        aggregate.ClearPendingEvents();

        Assert.Empty(aggregate.PendingEvents);
        Assert.Equal(2, aggregate.AppliedEvents.Count);
    }

    [Fact]
    public void WorldIdAndId_AreSetByDerivedClass()
    {
        var aggregate = new TestAggregate("world-xyz", "agg-xyz");

        Assert.Equal("world-xyz", aggregate.WorldId);
        Assert.Equal("agg-xyz", aggregate.Id);
    }
}
