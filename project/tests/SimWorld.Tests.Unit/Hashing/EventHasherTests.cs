using System.Text.Json;
using System.Text.RegularExpressions;
using SimWorld.Abstractions;
using SimWorld.Core.Hashing;
using SimWorld.EventSourcing;
using Xunit;

namespace SimWorld.Tests.Unit.Hashing;

public class EventHasherTests
{
    private static WorldEvent CreateBaseEvent(JsonDocument? payloadOverride = null)
    {
        var payload = payloadOverride ?? JsonDocument.Parse("{\"a\":1,\"b\":2}");

        return new WorldEvent
        {
            Id = "event_1",
            WorldId = "world_1",
            SchemaVersion = 1,
            Tick = 42,
            RecordedAt = System.DateTimeOffset.UnixEpoch,
            EventType = "TestEvent",
            DomainLayer = "World",
            EntityType = "World",
            EntityId = "world_1",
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
    public void ComputeHash_IsDeterministic_ForSameEvent()
    {
        var evt = CreateBaseEvent();

        var first = EventHasher.ComputeHash(evt, evt.PreviousHash);

        for (var i = 0; i < 100; i++)
        {
            var next = EventHasher.ComputeHash(evt, evt.PreviousHash);
            Assert.Equal(first, next);
        }
    }

    [Fact]
    public void ComputeHash_GenesisEvent_AllowsNullPreviousHash()
    {
        var evt = CreateBaseEvent();

        var hash = EventHasher.ComputeHash(evt, null);

        Assert.Matches("^[a-f0-9]{64}$", hash);
    }

    [Fact]
    public void ComputeHash_ChainEvent_ChangesWhenPreviousHashChanges()
    {
        var evt = CreateBaseEvent();

        var hash1 = EventHasher.ComputeHash(evt, null);
        var hash2 = EventHasher.ComputeHash(evt, hash1);

        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public void ComputeHash_IgnoresPayloadKeyOrder()
    {
        using var payload1 = JsonDocument.Parse("{\"a\":1,\"b\":2}");
        using var payload2 = JsonDocument.Parse("{\"b\":2,\"a\":1}");

        var evt1 = CreateBaseEvent(payload1);
        var evt2 = CreateBaseEvent(payload2);

        var hash1 = EventHasher.ComputeHash(evt1, null);
        var hash2 = EventHasher.ComputeHash(evt2, null);

        Assert.Equal(hash1, hash2);
    }

    [Fact]
    public void ComputeHash_Produces64CharacterLowercaseHex()
    {
        var evt = CreateBaseEvent();

        var hash = EventHasher.ComputeHash(evt, null);

        Assert.Equal(64, hash.Length);
        Assert.True(Regex.IsMatch(hash, "^[a-f0-9]{64}$"));
    }

    [Fact]
    public void ComputeHash_ChangesWhenAnyFieldChanges()
    {
        var evt = CreateBaseEvent();

        var baseHash = EventHasher.ComputeHash(evt, null);

        // Change schemaVersion
        var changed = evt with { SchemaVersion = 2 };
        Assert.NotEqual(baseHash, EventHasher.ComputeHash(changed, null));

        // Change tick
        changed = evt with { Tick = evt.Tick + 1 };
        Assert.NotEqual(baseHash, EventHasher.ComputeHash(changed, null));

        // Change eventType
        changed = evt with { EventType = "OtherEvent" };
        Assert.NotEqual(baseHash, EventHasher.ComputeHash(changed, null));

        // Change domainLayer
        changed = evt with { DomainLayer = "Species" };
        Assert.NotEqual(baseHash, EventHasher.ComputeHash(changed, null));

        // Change entityType
        changed = evt with { EntityType = "Region" };
        Assert.NotEqual(baseHash, EventHasher.ComputeHash(changed, null));

        // Change entityId
        changed = evt with { EntityId = "world_2" };
        Assert.NotEqual(baseHash, EventHasher.ComputeHash(changed, null));

        // Change payload
        using var otherPayload = JsonDocument.Parse("{\"a\":1,\"b\":3}");
        changed = CreateBaseEvent(otherPayload);
        Assert.NotEqual(baseHash, EventHasher.ComputeHash(changed, null));

        // Change previous hash
        var withPrev = evt with { PreviousHash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef" }; // pragma: allowlist secret
        Assert.NotEqual(baseHash, EventHasher.ComputeHash(withPrev, withPrev.PreviousHash));
    }

    [Fact]
    public void ComputeHash_EventHasher_And_HashComputer_ProduceIdenticalResults()
    {
        var evt = CreateBaseEvent();

        var eventHasherResult = EventHasher.ComputeHash(evt, null);
        var hashComputerResult = HashComputer.ComputeHash(evt, null);

        Assert.Equal(eventHasherResult, hashComputerResult);
    }

    [Fact]
    public void ComputeHash_EventHasher_And_HashComputer_ProduceIdenticalResults_WithPreviousHash()
    {
        var evt = CreateBaseEvent();
        var previousHash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"; // pragma: allowlist secret

        var eventHasherResult = EventHasher.ComputeHash(evt, previousHash);
        var hashComputerResult = HashComputer.ComputeHash(evt, previousHash);

        Assert.Equal(eventHasherResult, hashComputerResult);
    }

    [Fact]
    public void ComputeHash_EventHasher_And_HashComputer_ProduceIdenticalResults_WithNestedPayload()
    {
        using var nestedPayload = JsonDocument.Parse("{\"outer\":{\"inner\":{\"deep\":42}},\"array\":[1,2,3]}");
        var evt = CreateBaseEvent(nestedPayload);

        var eventHasherResult = EventHasher.ComputeHash(evt, null);
        var hashComputerResult = HashComputer.ComputeHash(evt, null);

        Assert.Equal(eventHasherResult, hashComputerResult);
    }

    [Fact]
    public void ComputeHash_EventHasher_And_HashComputer_ProduceIdenticalResults_WithUnorderedPayload()
    {
        using var payload1 = JsonDocument.Parse("{\"z\":1,\"a\":2,\"m\":3}");
        var evt = CreateBaseEvent(payload1);

        var eventHasherResult = EventHasher.ComputeHash(evt, null);
        var hashComputerResult = HashComputer.ComputeHash(evt, null);

        Assert.Equal(eventHasherResult, hashComputerResult);
    }
}
