using System;
using System.Text.Json;
using SimWorld.Abstractions;
using SimWorld.Core.Services;
using Xunit;

namespace SimWorld.Tests.Unit.Services;

public sealed class DefaultEventSignificancePolicyTests
{
    private static WorldEvent CreateEvent(
        string eventType,
        string domainLayer,
        string entityId,
        long tick,
        int? significanceScore = null)
    {
        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = "world_1",
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = eventType,
            DomainLayer = domainLayer,
            EntityType = "Entity",
            EntityId = entityId,
            Payload = JsonDocument.Parse("{}"),
            PreviousHash = null,
            Hash = new string('0', 64),
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = significanceScore
        };
    }

    private sealed class TestWorldStateContext : IWorldStateContext
    {
        private readonly long? _lastEventTick;
        private readonly long? _lastEntityEventTick;

        public TestWorldStateContext(long currentTick, long? lastEventTick = null, long? lastEntityEventTick = null)
        {
            CurrentTick = currentTick;
            _lastEventTick = lastEventTick;
            _lastEntityEventTick = lastEntityEventTick;
        }

        public long CurrentTick { get; }

        public long? GetLastEventTick(string eventType, string domainLayer) => _lastEventTick;

        public long? GetLastEventTickForEntity(string eventType, string domainLayer, string entityId) => _lastEntityEventTick;
    }

    [Fact]
    public void ShouldEmit_ReturnsTrue_ForAlwaysEmitEventTypes()
    {
        var policy = new DefaultEventSignificancePolicy();
        var context = new TestWorldStateContext(currentTick: 100, lastEventTick: 99);

        var genesisEvent = CreateEvent("Genesis", "World", "world_1", 100);

        var result = policy.ShouldEmit(genesisEvent, context);

        Assert.True(result);
    }

    [Fact]
    public void ShouldEmit_ReturnsFalse_WhenSignificanceScoreBelowMinimum()
    {
        var policy = new DefaultEventSignificancePolicy(
            minimumIntervals: null,
            minimumSignificanceScores: null,
            alwaysEmitEventTypes: null,
            defaultMinimumSignificance: 5,
            defaultMinimumInterval: 1);

        var context = new TestWorldStateContext(currentTick: 100);
        var lowSignificanceEvent = CreateEvent("TestEvent", "World", "entity_1", 100, significanceScore: 3);

        var result = policy.ShouldEmit(lowSignificanceEvent, context);

        Assert.False(result);
    }

    [Fact]
    public void ShouldEmit_ReturnsTrue_WhenSignificanceScoreAboveMinimum()
    {
        var policy = new DefaultEventSignificancePolicy(
            minimumIntervals: null,
            minimumSignificanceScores: null,
            alwaysEmitEventTypes: null,
            defaultMinimumSignificance: 5,
            defaultMinimumInterval: 1);

        var context = new TestWorldStateContext(currentTick: 100);
        var highSignificanceEvent = CreateEvent("TestEvent", "World", "entity_1", 100, significanceScore: 7);

        var result = policy.ShouldEmit(highSignificanceEvent, context);

        Assert.True(result);
    }

    [Fact]
    public void ShouldEmit_ReturnsFalse_WhenIntervalBelowMinimum()
    {
        var intervals = new Dictionary<(string, string), long>
        {
            { ("TestEvent", "World"), 10 }
        };

        var policy = new DefaultEventSignificancePolicy(
            minimumIntervals: intervals,
            minimumSignificanceScores: null,
            alwaysEmitEventTypes: null,
            defaultMinimumSignificance: 1,
            defaultMinimumInterval: 1);

        // Last event was at tick 95, current event at tick 100, interval is 5 (below minimum of 10)
        var context = new TestWorldStateContext(currentTick: 100, lastEventTick: 95);
        var evt = CreateEvent("TestEvent", "World", "entity_1", 100);

        var result = policy.ShouldEmit(evt, context);

        Assert.False(result);
    }

    [Fact]
    public void ShouldEmit_ReturnsTrue_WhenIntervalAboveMinimum()
    {
        var intervals = new Dictionary<(string, string), long>
        {
            { ("TestEvent", "World"), 10 }
        };

        var policy = new DefaultEventSignificancePolicy(
            minimumIntervals: intervals,
            minimumSignificanceScores: null,
            alwaysEmitEventTypes: null,
            defaultMinimumSignificance: 1,
            defaultMinimumInterval: 1);

        // Last event was at tick 85, current event at tick 100, interval is 15 (above minimum of 10)
        var context = new TestWorldStateContext(currentTick: 100, lastEventTick: 85);
        var evt = CreateEvent("TestEvent", "World", "entity_1", 100);

        var result = policy.ShouldEmit(evt, context);

        Assert.True(result);
    }

    [Fact]
    public void ShouldEmit_UsesEntitySpecificLastEventTick_WhenAvailable()
    {
        var intervals = new Dictionary<(string, string), long>
        {
            { ("TestEvent", "World"), 10 }
        };

        var policy = new DefaultEventSignificancePolicy(
            minimumIntervals: intervals,
            minimumSignificanceScores: null,
            alwaysEmitEventTypes: null,
            defaultMinimumSignificance: 1,
            defaultMinimumInterval: 1);

        // Domain-level last event was at tick 85 (would pass), but entity-specific was at tick 95 (would fail)
        var context = new TestWorldStateContext(currentTick: 100, lastEventTick: 85, lastEntityEventTick: 95);
        var evt = CreateEvent("TestEvent", "World", "entity_1", 100);

        var result = policy.ShouldEmit(evt, context);

        // Should use entity-specific tick (95), so interval is 5 which is below minimum of 10
        Assert.False(result);
    }

    [Fact]
    public void ShouldEmit_FallsBackToDomainLevelTick_WhenNoEntitySpecificTick()
    {
        var intervals = new Dictionary<(string, string), long>
        {
            { ("TestEvent", "World"), 10 }
        };

        var policy = new DefaultEventSignificancePolicy(
            minimumIntervals: intervals,
            minimumSignificanceScores: null,
            alwaysEmitEventTypes: null,
            defaultMinimumSignificance: 1,
            defaultMinimumInterval: 1);

        // No entity-specific tick, domain-level last event was at tick 95
        var context = new TestWorldStateContext(currentTick: 100, lastEventTick: 95, lastEntityEventTick: null);
        var evt = CreateEvent("TestEvent", "World", "entity_1", 100);

        var result = policy.ShouldEmit(evt, context);

        // Should use domain-level tick (95), so interval is 5 which is below minimum of 10
        Assert.False(result);
    }

    [Fact]
    public void ShouldEmit_ReturnsTrue_WhenNoLastEventExists()
    {
        var intervals = new Dictionary<(string, string), long>
        {
            { ("TestEvent", "World"), 10 }
        };

        var policy = new DefaultEventSignificancePolicy(
            minimumIntervals: intervals,
            minimumSignificanceScores: null,
            alwaysEmitEventTypes: null,
            defaultMinimumSignificance: 1,
            defaultMinimumInterval: 1);

        // No previous events
        var context = new TestWorldStateContext(currentTick: 100, lastEventTick: null, lastEntityEventTick: null);
        var evt = CreateEvent("TestEvent", "World", "entity_1", 100);

        var result = policy.ShouldEmit(evt, context);

        Assert.True(result);
    }

    [Fact]
    public void ShouldEmit_AlwaysEmitTypes_BypassIntervalCheck()
    {
        var intervals = new Dictionary<(string, string), long>
        {
            { ("Genesis", "World"), 1000 }
        };

        var policy = new DefaultEventSignificancePolicy(
            minimumIntervals: intervals,
            minimumSignificanceScores: null,
            alwaysEmitEventTypes: null,
            defaultMinimumSignificance: 1,
            defaultMinimumInterval: 1);

        // Last Genesis was at tick 99, current at tick 100, interval is 1 (way below minimum of 1000)
        var context = new TestWorldStateContext(currentTick: 100, lastEventTick: 99);
        var evt = CreateEvent("Genesis", "World", "world_1", 100);

        var result = policy.ShouldEmit(evt, context);

        // Genesis is always-emit, so should return true despite interval violation
        Assert.True(result);
    }

    [Fact]
    public void GetMinimumInterval_ReturnsConfiguredInterval()
    {
        var intervals = new Dictionary<(string, string), long>
        {
            { ("TestEvent", "World"), 42 }
        };

        var policy = new DefaultEventSignificancePolicy(
            minimumIntervals: intervals,
            minimumSignificanceScores: null,
            alwaysEmitEventTypes: null);

        var result = policy.GetMinimumInterval("TestEvent", "World");

        Assert.Equal(42, result);
    }

    [Fact]
    public void GetMinimumInterval_ReturnsDefaultInterval_WhenNotConfigured()
    {
        var policy = new DefaultEventSignificancePolicy(
            minimumIntervals: null,
            minimumSignificanceScores: null,
            alwaysEmitEventTypes: null,
            defaultMinimumSignificance: 1,
            defaultMinimumInterval: 99);

        var result = policy.GetMinimumInterval("UnknownEvent", "UnknownDomain");

        Assert.Equal(99, result);
    }

    [Fact]
    public void SetMinimumInterval_UpdatesInterval()
    {
        var policy = new DefaultEventSignificancePolicy();

        policy.SetMinimumInterval("CustomEvent", "CustomDomain", 500);

        var result = policy.GetMinimumInterval("CustomEvent", "CustomDomain");
        Assert.Equal(500, result);
    }

    [Fact]
    public void AddAlwaysEmitEventType_AddsToAlwaysEmitList()
    {
        var policy = new DefaultEventSignificancePolicy(
            minimumIntervals: null,
            minimumSignificanceScores: null,
            alwaysEmitEventTypes: Array.Empty<string>(),
            defaultMinimumSignificance: 10,
            defaultMinimumInterval: 1000);

        policy.AddAlwaysEmitEventType("CustomCriticalEvent");

        // Event with low significance and recent last event should still emit
        var context = new TestWorldStateContext(currentTick: 100, lastEventTick: 99);
        var evt = CreateEvent("CustomCriticalEvent", "World", "entity_1", 100, significanceScore: 1);

        var result = policy.ShouldEmit(evt, context);

        Assert.True(result);
    }
}
