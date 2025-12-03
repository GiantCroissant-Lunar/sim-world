using System;
using System.Collections.Generic;
using System.Text.Json;
using SimWorld.Abstractions;
using SimWorld.EventSourcing;
using Xunit;

namespace SimWorld.Tests.Unit.EventSourcing;

public class HashChainVerifierTests
{
    private static List<WorldEvent> CreateValidChain(int count)
    {
        var events = new List<WorldEvent>(count);
        string? previousHash = null;

        for (var i = 0; i < count; i++)
        {
            var payload = JsonDocument.Parse("{\"index\":" + i + "}");

            var evt = new WorldEvent
            {
                Id = Guid.NewGuid().ToString("N"),
                WorldId = "world_001",
                SchemaVersion = 1,
                Tick = i,
                RecordedAt = DateTimeOffset.UnixEpoch.AddSeconds(i),
                EventType = "TestEvent",
                DomainLayer = "World",
                EntityType = "World",
                EntityId = "world_001",
                Payload = payload,
                PreviousHash = previousHash,
                Hash = string.Empty,
                CausalEventId = null,
                CausalChainId = null,
                Description = null,
                SignificanceScore = null
            };

            var hash = HashComputer.ComputeHash(evt, previousHash);
            evt = evt with { Hash = hash };

            events.Add(evt);
            previousHash = hash;
        }

        return events;
    }

    [Fact]
    public void Verify_ValidChain_ReturnsValidResult()
    {
        var events = CreateValidChain(10);

        var result = HashChainVerifier.Verify(events, "world_001");

        Assert.True(result.IsValid);
        Assert.Equal(10, result.EventsChecked);
        Assert.Null(result.FirstCorruptedEventId);
    }

    [Fact]
    public void Verify_TamperedHash_IsDetected()
    {
        var events = CreateValidChain(5);
        var tampered = events[2] with { Hash = new string('0', 64) };
        events[2] = tampered;

        var result = HashChainVerifier.Verify(events, "world_001");

        Assert.False(result.IsValid);
        Assert.Equal(tampered.Id, result.FirstCorruptedEventId);
    }

    [Fact]
    public void Verify_BrokenLink_IsDetected()
    {
        var events = CreateValidChain(5);
        var broken = events[3] with { PreviousHash = "invalid_previous_hash" };
        events[3] = broken;

        var result = HashChainVerifier.Verify(events, "world_001");

        Assert.False(result.IsValid);
        Assert.Equal(broken.Id, result.FirstCorruptedEventId);
    }
}
