using System.Collections.Generic;
using System.Text.Json;
using SimWorld.Abstractions;
using SimWorld.Core.Hashing;
using SimWorld.Core.Verification;
using Xunit;

namespace SimWorld.Tests.Unit.Verification;

public class ChainVerifierTests
{
    private static WorldEvent CreateEvent(string id, string worldId, long tick, string? previousHash)
    {
        var payload = JsonDocument.Parse("{\"value\":" + tick + "}");

        var baseEvent = new WorldEvent
        {
            Id = id,
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = System.DateTimeOffset.UnixEpoch,
            EventType = "TestEvent",
            DomainLayer = "World",
            EntityType = "World",
            EntityId = worldId,
            Payload = payload,
            PreviousHash = previousHash,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };

        var hash = EventHasher.ComputeHash(baseEvent, previousHash);
        return baseEvent with { Hash = hash };
    }

    [Fact]
    public void VerifyChain_ValidChain_ReturnsTrue()
    {
        var worldId = "world_1";
        var genesis = CreateEvent("e1", worldId, 0, null);
        var e2 = CreateEvent("e2", worldId, 1, genesis.Hash);
        var e3 = CreateEvent("e3", worldId, 2, e2.Hash);

        var result = ChainVerifier.VerifyChain(new List<WorldEvent> { genesis, e2, e3 });

        Assert.True(result);
    }

    [Fact]
    public void VerifyChain_BrokenChain_ModifiedMiddleEvent_ReturnsFalse()
    {
        var worldId = "world_1";
        var genesis = CreateEvent("e1", worldId, 0, null);
        var e2 = CreateEvent("e2", worldId, 1, genesis.Hash);
        var e3 = CreateEvent("e3", worldId, 2, e2.Hash);

        // Corrupt the middle event's payload (and thus its hash)
        var payload = JsonDocument.Parse("{\"value\":999}");
        var corrupted = new WorldEvent
        {
            Id = e2.Id,
            WorldId = e2.WorldId,
            SchemaVersion = e2.SchemaVersion,
            Tick = e2.Tick,
            RecordedAt = e2.RecordedAt,
            EventType = e2.EventType,
            DomainLayer = e2.DomainLayer,
            EntityType = e2.EntityType,
            EntityId = e2.EntityId,
            Payload = payload,
            PreviousHash = e2.PreviousHash,
            Hash = e2.Hash,
            CausalEventId = e2.CausalEventId,
            CausalChainId = e2.CausalChainId,
            Description = e2.Description,
            SignificanceScore = e2.SignificanceScore
        };

        var result = ChainVerifier.VerifyChain(new List<WorldEvent> { genesis, corrupted, e3 });

        Assert.False(result);
    }

    [Fact]
    public void VerifyChain_InvalidHash_ReturnsFalse()
    {
        var worldId = "world_1";
        var genesis = CreateEvent("e1", worldId, 0, null);
        var e2 = CreateEvent("e2", worldId, 1, genesis.Hash);

        // Tamper with hash without changing payload
        var tampered = e2 with { Hash = new string('0', 64) };

        var result = ChainVerifier.VerifyChain(new List<WorldEvent> { genesis, tampered });

        Assert.False(result);
    }

    [Fact]
    public void VerifyChain_InvalidPreviousHash_ReturnsFalse()
    {
        var worldId = "world_1";
        var genesis = CreateEvent("e1", worldId, 0, null);
        var e2 = CreateEvent("e2", worldId, 1, genesis.Hash);

        // Break the linkage by changing PreviousHash
        var broken = e2 with { PreviousHash = new string('f', 64) };

        var result = ChainVerifier.VerifyChain(new List<WorldEvent> { genesis, broken });

        Assert.False(result);
    }

    [Fact]
    public void VerifyChain_GenesisWithNonNullPreviousHash_ReturnsFalse()
    {
        var worldId = "world_1";
        var genesis = CreateEvent("e1", worldId, 0, "not-null");

        var result = ChainVerifier.VerifyChain(new List<WorldEvent> { genesis });

        Assert.False(result);
    }

    [Fact]
    public void VerifyChain_EmptyChain_ReturnsTrue()
    {
        var result = ChainVerifier.VerifyChain(new List<WorldEvent>());

        Assert.True(result);
    }

    [Fact]
    public void VerifyChain_SingleEventGenesis_ReturnsTrue()
    {
        var worldId = "world_1";
        var genesis = CreateEvent("e1", worldId, 0, null);

        var result = ChainVerifier.VerifyChain(new List<WorldEvent> { genesis });

        Assert.True(result);
    }
}
