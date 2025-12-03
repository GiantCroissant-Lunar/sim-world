using System;
using System.Linq;
using System.Text.Json;
using SimWorld.Abstractions;
using SimWorld.EventSourcing;
using Xunit;

namespace SimWorld.Tests.Unit.EventSourcing;

public class HashComputerTests
{
    private static WorldEvent CreateSampleEvent()
    {
        var payload = JsonDocument.Parse("{\"value\":42}");

        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = "world_001",
            SchemaVersion = 1,
            Tick = 0,
            RecordedAt = DateTimeOffset.UnixEpoch,
            EventType = "TestEvent",
            DomainLayer = "World",
            EntityType = "World",
            EntityId = "world_001",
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
    public void ComputeHash_SameEventAndPreviousHash_IsDeterministic()
    {
        var evt = CreateSampleEvent();

        var h1 = HashComputer.ComputeHash(evt, null);
        var h2 = HashComputer.ComputeHash(evt, null);

        Assert.Equal(h1, h2);
    }

    [Fact]
    public void ComputeHash_DifferentPreviousHash_ProducesDifferentHash()
    {
        var evt = CreateSampleEvent();

        var h1 = HashComputer.ComputeHash(evt, null);
        var h2 = HashComputer.ComputeHash(evt, "abc123");

        Assert.NotEqual(h1, h2);
    }

    [Fact]
    public void ComputeHash_ProducesLowercaseHexString()
    {
        var evt = CreateSampleEvent();

        var hash = HashComputer.ComputeHash(evt, null);

        Assert.Equal(64, hash.Length);
        Assert.True(hash.All(c =>
            (c >= '0' && c <= '9') ||
            (c >= 'a' && c <= 'f')));
    }
}
