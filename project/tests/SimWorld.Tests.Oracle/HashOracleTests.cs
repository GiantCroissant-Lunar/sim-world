using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SimWorld.Abstractions;
using SimWorld.EventSourcing;
using Xunit;

namespace SimWorld.Tests.Oracle.EventSourcing;

[Trait("Category", "Oracle")]
public class HashOracleTests
{
    private const string CanonicalJsonCase1 =
        "{\"domainLayer\":\"World\",\"entityId\":\"world-1\",\"entityType\":\"World\",\"eventType\":\"TestEvent\",\"payload\":{\"a\":1,\"b\":2},\"previousHash\":\"\",\"schemaVersion\":1,\"tick\":123}";

    [Fact]
    public void WorldEvent_Case1_HashMatchesSha256OfCanonicalJson()
    {
        // Arrange: build the same event as in CanonicalJsonOracleTests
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

        // Compute the oracle hash directly from the canonical JSON string
        var bytes = Encoding.UTF8.GetBytes(CanonicalJsonCase1);
        var hashBytes = SHA256.HashData(bytes);
        var expectedHash = Convert.ToHexString(hashBytes).ToLowerInvariant();

        // Act: use the production HashComputer
        var actualHash = HashComputer.ComputeHash(evt, previousHash: null);

        // Assert: HashComputer must match the SHA-256 of the canonical JSON
        Assert.Equal(expectedHash, actualHash);
    }
}
