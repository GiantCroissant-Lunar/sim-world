using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SimWorld.Storage.Provider.RocksDb.Events;
using SimWorld.Storage.Provider.RocksDb.Infrastructure;
using Xunit;

namespace SimWorld.Storage.Provider.RocksDb.Tests;

/// <summary>
/// Tests for LmdbEventStore invariants including:
/// - World hash parity with InMemory/ArangoDB (Merkle-style)
/// - Genesis uniqueness under concurrency
/// - Tick monotonicity enforcement
/// </summary>
public sealed class LmdbEventStoreTests : IDisposable
{
    private readonly InMemoryKeyValueStore _kvStore;
    private readonly LmdbEventStore _eventStore;
    private const string WorldId = "test-world";

    public LmdbEventStoreTests()
    {
        _kvStore = new InMemoryKeyValueStore();
        _eventStore = new LmdbEventStore(_kvStore, WorldId);
    }

    public void Dispose()
    {
        _eventStore.Dispose();
        _kvStore.Dispose();
    }

    #region World Hash Parity Tests

    [Fact]
    public async Task ComputeWorldHashAsync_EmptyStore_ReturnsEmptyString()
    {
        var hash = await _eventStore.ComputeWorldHashAsync(WorldId);

        Assert.Equal(string.Empty, hash);
    }

    [Fact]
    public async Task ComputeWorldHashAsync_SingleDomain_ReturnsLeafHashDirectly()
    {
        // Append an event to create a chain head
        await _eventStore.AppendAsync(
            WorldId,
            eventType: "TestEvent",
            domainLayer: "TestDomain",
            entityType: "Entity",
            entityId: "entity-1",
            payload: JsonDocument.Parse("{}"),
            tick: 1);

        var worldHash = await _eventStore.ComputeWorldHashAsync(WorldId);

        // For single leaf, Merkle root IS the leaf hash (no pairing needed)
        var heads = await _eventStore.GetChainHeadsAsync(WorldId);
        Assert.Single(heads);
        var expectedHash = heads.Values.First().ToLowerInvariant();

        Assert.Equal(expectedHash, worldHash);
    }

    [Fact]
    public async Task ComputeWorldHashAsync_MultipleDomains_UsesMerkleTreeReduction()
    {
        // Append events to multiple domains
        await _eventStore.AppendAsync(WorldId, "TestEvent", "DomainA", "Entity", "e1",
            JsonDocument.Parse("{}"), tick: 1);
        await _eventStore.AppendAsync(WorldId, "TestEvent", "DomainB", "Entity", "e2",
            JsonDocument.Parse("{}"), tick: 1);

        var worldHash = await _eventStore.ComputeWorldHashAsync(WorldId);
        var heads = await _eventStore.GetChainHeadsAsync(WorldId);

        // Sort by domain name (DomainA, DomainB)
        var sortedHashes = heads.OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => Convert.FromHexString(kv.Value))
            .ToList();

        // Merkle: SHA256(leafA || leafB)
        var combined = new byte[sortedHashes[0].Length + sortedHashes[1].Length];
        Buffer.BlockCopy(sortedHashes[0], 0, combined, 0, sortedHashes[0].Length);
        Buffer.BlockCopy(sortedHashes[1], 0, combined, sortedHashes[0].Length, sortedHashes[1].Length);
        var expectedHash = Convert.ToHexString(SHA256.HashData(combined)).ToLowerInvariant();

        Assert.Equal(expectedHash, worldHash);
    }

    [Fact]
    public async Task ComputeWorldHashAsync_ThreeDomains_UsesMerkleTreeWithOddPairing()
    {
        // With 3 domains, Merkle tree pairs: (A,B) -> AB, (C,C) -> CC, then (AB, CC) -> root
        await _eventStore.AppendAsync(WorldId, "TestEvent", "DomainA", "Entity", "e1",
            JsonDocument.Parse("{}"), tick: 1);
        await _eventStore.AppendAsync(WorldId, "TestEvent", "DomainB", "Entity", "e2",
            JsonDocument.Parse("{}"), tick: 1);
        await _eventStore.AppendAsync(WorldId, "TestEvent", "DomainC", "Entity", "e3",
            JsonDocument.Parse("{}"), tick: 1);

        var worldHash = await _eventStore.ComputeWorldHashAsync(WorldId);

        Assert.NotEmpty(worldHash);
        Assert.Equal(64, worldHash.Length); // SHA256 hex = 64 chars
    }

    #endregion

    #region Genesis Uniqueness Tests

    [Fact]
    public async Task CreateGenesisAsync_FirstCall_Succeeds()
    {
        var genesis = await _eventStore.CreateGenesisAsync(
            WorldId,
            seed: 12345,
            parameters: JsonDocument.Parse("{\"size\": 100}"));

        Assert.NotNull(genesis);
        Assert.Equal("Genesis", genesis.EventType);
        Assert.Equal("World", genesis.DomainLayer);
        Assert.Equal(0, genesis.Tick);
    }

    [Fact]
    public async Task CreateGenesisAsync_SecondCall_ThrowsInvalidOperationException()
    {
        await _eventStore.CreateGenesisAsync(WorldId, 12345, JsonDocument.Parse("{}"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _eventStore.CreateGenesisAsync(WorldId, 67890, JsonDocument.Parse("{}")));
    }

    [Fact]
    public async Task CreateGenesisAsync_ConcurrentCalls_OnlyOneSucceeds()
    {
        var tasks = Enumerable.Range(0, 10)
            .Select(i => Task.Run(async () =>
            {
                try
                {
                    await _eventStore.CreateGenesisAsync(WorldId, (ulong)i, JsonDocument.Parse("{}"));
                    return true;
                }
                catch (InvalidOperationException)
                {
                    return false;
                }
            }))
            .ToArray();

        var results = await Task.WhenAll(tasks);

        // Exactly one should succeed
        Assert.Equal(1, results.Count(r => r));
    }

    #endregion

    #region Tick Monotonicity Tests

    [Fact]
    public async Task AppendAsync_IncreasingTicks_Succeeds()
    {
        await _eventStore.AppendAsync(WorldId, "Event1", "Domain", "Entity", "e1",
            JsonDocument.Parse("{}"), tick: 1);
        await _eventStore.AppendAsync(WorldId, "Event2", "Domain", "Entity", "e2",
            JsonDocument.Parse("{}"), tick: 2);
        await _eventStore.AppendAsync(WorldId, "Event3", "Domain", "Entity", "e3",
            JsonDocument.Parse("{}"), tick: 5);

        var events = await _eventStore.GetEventsAsync(WorldId, domainLayer: "Domain");

        Assert.Equal(3, events.Count);
    }

    [Fact]
    public async Task AppendAsync_SameTick_Succeeds()
    {
        await _eventStore.AppendAsync(WorldId, "Event1", "Domain", "Entity", "e1",
            JsonDocument.Parse("{}"), tick: 5);
        await _eventStore.AppendAsync(WorldId, "Event2", "Domain", "Entity", "e2",
            JsonDocument.Parse("{}"), tick: 5);

        var events = await _eventStore.GetEventsAsync(WorldId, domainLayer: "Domain");

        Assert.Equal(2, events.Count);
    }

    [Fact]
    public async Task AppendAsync_DecreasingTick_ThrowsInvalidOperationException()
    {
        await _eventStore.AppendAsync(WorldId, "Event1", "Domain", "Entity", "e1",
            JsonDocument.Parse("{}"), tick: 10);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _eventStore.AppendAsync(WorldId, "Event2", "Domain", "Entity", "e2",
                JsonDocument.Parse("{}"), tick: 5));

        Assert.Contains("Tick monotonicity violation", ex.Message);
        Assert.Contains("tick 5", ex.Message);
        Assert.Contains("tick 10", ex.Message);
    }

    [Fact]
    public async Task AppendAsync_DifferentDomains_IndependentTickMonotonicity()
    {
        // Domain A at tick 10
        await _eventStore.AppendAsync(WorldId, "Event1", "DomainA", "Entity", "e1",
            JsonDocument.Parse("{}"), tick: 10);

        // Domain B can start at tick 1 (independent chain)
        await _eventStore.AppendAsync(WorldId, "Event2", "DomainB", "Entity", "e2",
            JsonDocument.Parse("{}"), tick: 1);

        // Domain A cannot go back to tick 5
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _eventStore.AppendAsync(WorldId, "Event3", "DomainA", "Entity", "e3",
                JsonDocument.Parse("{}"), tick: 5));

        // Domain B can go to tick 2
        await _eventStore.AppendAsync(WorldId, "Event4", "DomainB", "Entity", "e4",
            JsonDocument.Parse("{}"), tick: 2);
    }

    #endregion

    #region Hash Chain Verification Tests

    [Fact]
    public async Task VerifyChainAsync_ValidChain_ReturnsTrue()
    {
        await _eventStore.AppendAsync(WorldId, "Event1", "Domain", "Entity", "e1",
            JsonDocument.Parse("{}"), tick: 1);
        await _eventStore.AppendAsync(WorldId, "Event2", "Domain", "Entity", "e2",
            JsonDocument.Parse("{}"), tick: 2);
        await _eventStore.AppendAsync(WorldId, "Event3", "Domain", "Entity", "e3",
            JsonDocument.Parse("{}"), tick: 3);

        var isValid = await _eventStore.VerifyChainAsync(WorldId, "Domain");

        Assert.True(isValid);
    }

    [Fact]
    public async Task GetLatestEventAsync_ReturnsLastAppendedEvent()
    {
        await _eventStore.AppendAsync(WorldId, "Event1", "Domain", "Entity", "e1",
            JsonDocument.Parse("{}"), tick: 1);
        var lastEvent = await _eventStore.AppendAsync(WorldId, "Event2", "Domain", "Entity", "e2",
            JsonDocument.Parse("{}"), tick: 5);

        var latest = await _eventStore.GetLatestEventAsync(WorldId, "Domain");

        Assert.NotNull(latest);
        Assert.Equal(lastEvent.Id, latest.Id);
        Assert.Equal(5, latest.Tick);
    }

    #endregion
}
