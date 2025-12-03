using System;
using System.Text.Json;
using SimWorld.Abstractions;
using SimWorld.EventSourcing;
using Xunit;

namespace SimWorld.Tests.Oracle.EventSourcing;

[Trait("Category", "Oracle")]
public class CanonicalJsonOracleTests
{
    [Fact]
    public void WorldEvent_Case1_CanonicalJsonMatchesOracle()
    {
        using var payload = JsonDocument.Parse("{\"b\":2,\"a\":1}");

        var evt = new WorldEvent
        {
            Id = "event-0001",
            WorldId = "world-1",
            SchemaVersion = 1,
            Tick = 123,
            RecordedAt = DateTimeOffset.UnixEpoch,
            EventType = "TestEvent",
            DomainLayer = "World",
            EntityType = "World",
            EntityId = "world-1",
            Payload = payload,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };

        using var canonicalPayloadDoc = JsonDocument.Parse(CanonicalJsonSerializer.Serialize(evt.Payload));

        var canonicalObject = new
        {
            schemaVersion = evt.SchemaVersion,
            tick = evt.Tick,
            eventType = evt.EventType,
            domainLayer = evt.DomainLayer,
            entityType = evt.EntityType,
            entityId = evt.EntityId,
            payload = canonicalPayloadDoc.RootElement,
            previousHash = string.Empty
        };

        var canonicalJson = CanonicalJsonSerializer.Serialize(canonicalObject);

        const string Expected =
            "{\"domainLayer\":\"World\",\"entityId\":\"world-1\",\"entityType\":\"World\",\"eventType\":\"TestEvent\",\"payload\":{\"a\":1,\"b\":2},\"previousHash\":\"\",\"schemaVersion\":1,\"tick\":123}";

        Assert.Equal(Expected, canonicalJson);
    }
}
