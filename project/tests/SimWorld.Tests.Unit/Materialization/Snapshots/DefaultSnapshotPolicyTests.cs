using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Text.Json;
using SimWorld.Abstractions;
using SimWorld.Events.Materialization.Models;
using SimWorld.Infrastructure.Materialization.Snapshots;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Unit.Materialization.Snapshots;

public sealed class DefaultSnapshotPolicyTests
{
    private static WorldEvent CreateEvent(string eventType, long tick)
    {
        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = "world_policy_test",
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = eventType,
            DomainLayer = "World",
            EntityType = "World",
            EntityId = "world_policy_test",
            Payload = JsonDocument.Parse("{}"),
            PreviousHash = null,
            Hash = "hash_" + tick,
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };
    }

    private static SnapshotContext CreateContext(int eventsSinceLast, long lastSnapshotTick)
    {
        return new SnapshotContext
        {
            EventsSinceLastSnapshot = eventsSinceLast,
            LastSnapshotTick = CanonicalTick.FromLong(lastSnapshotTick),
            TimeSinceLastSnapshot = TimeSpan.FromMinutes(5)
        };
    }

    [Fact]
    public void ShouldSnapshot_ReturnsTrue_ForForceSnapshotEvents()
    {
        var policy = new DefaultSnapshotPolicy();
        var ctx = CreateContext(eventsSinceLast: 0, lastSnapshotTick: 0);

        foreach (var evtType in policy.ForceSnapshotEvents)
        {
            var evt = CreateEvent(evtType, tick: 1_000_000);
            Assert.True(policy.ShouldSnapshot(evt, ctx));
        }
    }

    [Fact]
    public void ShouldSnapshot_ReturnsTrue_WhenEventIntervalExceeded()
    {
        var policy = new DefaultSnapshotPolicy { EventInterval = 10 };
        var ctx = CreateContext(eventsSinceLast: 10, lastSnapshotTick: 0);
        var evt = CreateEvent("SomeEvent", tick: 5);

        Assert.True(policy.ShouldSnapshot(evt, ctx));
    }

    [Fact]
    public void ShouldSnapshot_ReturnsTrue_WhenTickIntervalExceeded()
    {
        var policy = new DefaultSnapshotPolicy { TickInterval = 100 };
        var ctx = CreateContext(eventsSinceLast: 0, lastSnapshotTick: 0);
        var evt = CreateEvent("SomeEvent", tick: 150);

        Assert.True(policy.ShouldSnapshot(evt, ctx));
    }

    [Fact]
    public void ShouldSnapshot_ReturnsFalse_WhenNoConditionsMet()
    {
        var policy = new DefaultSnapshotPolicy
        {
            EventInterval = 100,
            TickInterval = 1_000_000,
            ForceSnapshotEvents = new HashSet<string>()
        };

        var ctx = CreateContext(eventsSinceLast: 10, lastSnapshotTick: 1_000);
        var evt = CreateEvent("RegularEvent", tick: 1_050);

        Assert.False(policy.ShouldSnapshot(evt, ctx));
    }
}
