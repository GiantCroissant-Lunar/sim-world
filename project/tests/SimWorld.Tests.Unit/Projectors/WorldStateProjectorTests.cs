using System;
using System.Text.Json;
using SimWorld.Abstractions;
using SimWorld.Projectors;
using Xunit;

namespace SimWorld.Tests.Unit.Projectors;

public sealed class WorldStateProjectorTests
{
    private static WorldEvent CreateEvent(string worldId, long tick, string eventType, string domainLayer, JsonDocument payload)
    {
        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UnixEpoch,
            EventType = eventType,
            DomainLayer = domainLayer,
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
    public void Genesis_event_initializes_world_state()
    {
        var projector = new WorldStateProjector();

        using var payload = JsonDocument.Parse("{}");
        var evt = CreateEvent("world_1", 0, "Genesis", "World", payload);

        projector.Apply(evt);

        Assert.Equal("world_1", projector.WorldId);
        Assert.Equal(0, projector.CurrentTick);
        Assert.Equal("Geological", projector.CurrentPhase);
    }

    [Fact]
    public void EpochStart_sets_current_epoch()
    {
        var projector = new WorldStateProjector();

        using var genPayload = JsonDocument.Parse("{}");
        var genesis = CreateEvent("world_1", 0, "Genesis", "World", genPayload);
        projector.Apply(genesis);

        using var epochPayload = JsonDocument.Parse("{\"Name\":\"Biological\"}");
        var epochStart = CreateEvent("world_1", 10, "EpochStart", "World", epochPayload);

        projector.Apply(epochStart);

        Assert.Equal("world_1", projector.WorldId);
        Assert.Equal(10, projector.CurrentTick);
        Assert.Equal("Biological", projector.CurrentEpochName);
    }

    [Fact]
    public void PhaseTransition_changes_phase()
    {
        var projector = new WorldStateProjector();

        using var genPayload = JsonDocument.Parse("{}");
        var genesis = CreateEvent("world_1", 0, "Genesis", "World", genPayload);
        projector.Apply(genesis);

        using var phasePayload = JsonDocument.Parse("{\"NewPhase\":\"Biological\"}");
        var phaseTransition = CreateEvent("world_1", 5, "PhaseTransition", "World", phasePayload);

        projector.Apply(phaseTransition);

        Assert.Equal("world_1", projector.WorldId);
        Assert.Equal(5, projector.CurrentTick);
        Assert.Equal("Biological", projector.CurrentPhase);
    }
}
