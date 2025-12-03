using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Storage.ArangoDB;
using SimWorld.Storage.ArangoDB.Repositories;
using Xunit;

namespace SimWorld.Tests.Integration.Storage;

[Trait("Category", "Integration")]
public sealed class ArangoEventStoreTests
{
    private static bool IntegrationEnabled =>
        string.Equals(
            Environment.GetEnvironmentVariable("SIMWORLD_ENABLE_ARANGO_TESTS"),
            "1",
            StringComparison.OrdinalIgnoreCase);

    private static ArangoDbOptions CreateOptions(string? databaseOverride = null)
    {
        var url = Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_URL") ?? "http://localhost:8529";
        var database = databaseOverride
                       ?? Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_DATABASE")
                       ?? "simworld";
        var username = Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_USERNAME") ?? "root";
        var password = Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_PASSWORD") ?? "simworld_dev";

        return new ArangoDbOptions
        {
            Url = url,
            Database = database,
            Username = username,
            Password = password
        };
    }

    private static JsonDocument EmptyPayload() => JsonDocument.Parse("{}");

    [Fact]
    public async Task AppendAsync_CreatesEventsWithValidChain_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_task13_append_{Guid.NewGuid():N}";

        var e1 = await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 1);
        var e2 = await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 2);
        var e3 = await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 3);

        // Chain properties
        Assert.Null(e1.PreviousHash);
        Assert.False(string.IsNullOrWhiteSpace(e1.Hash));

        Assert.Equal(e1.Hash, e2.PreviousHash);
        Assert.False(string.IsNullOrWhiteSpace(e2.Hash));

        Assert.Equal(e2.Hash, e3.PreviousHash);
        Assert.False(string.IsNullOrWhiteSpace(e3.Hash));

        // Verify via store-level verifier
        var isValid = await store.VerifyChainAsync(worldId, "World");
        Assert.True(isValid);
    }

    [Fact]
    public async Task GetEventsAsync_AppliesTickRangeAndOrdering_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_task13_range_{Guid.NewGuid():N}";

        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 1);
        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 5);
        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 10);
        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 20);

        var events = await store.GetEventsAsync(worldId, fromTick: 5, toTick: 10);

        Assert.Collection(
            events,
            e => Assert.Equal(5, e.Tick),
            e => Assert.Equal(10, e.Tick));
    }

    [Fact]
    public async Task GetEventsAsync_FiltersByDomainAndEntity_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_task13_filters_{Guid.NewGuid():N}";

        // Different domains and entities
        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 1);
        await store.AppendAsync(worldId, "TestEvent", "Language", "Language", "lang-1", EmptyPayload(), 2);
        await store.AppendAsync(worldId, "TestEvent", "Language", "Language", "lang-2", EmptyPayload(), 3);

        var domainFiltered = await store.GetEventsAsync(worldId, domainLayer: "Language");
        Assert.All(domainFiltered, e => Assert.Equal("Language", e.DomainLayer));

        var entityFiltered = await store.GetEventsAsync(worldId, domainLayer: "Language", entityType: "Language", entityId: "lang-2");
        Assert.Single(entityFiltered);
        Assert.Equal("lang-2", entityFiltered[0].EntityId);
    }

    [Fact]
    public async Task GetLatestEventAsync_RespectsDomainLayerFilter_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_task11_latest_{Guid.NewGuid():N}";

        // World domain events
        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 1);
        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 2);

        // Language domain events
        await store.AppendAsync(worldId, "TestEvent", "Language", "Language", worldId, EmptyPayload(), 1);
        await store.AppendAsync(worldId, "TestEvent", "Language", "Language", worldId, EmptyPayload(), 5);

        var latestWorld = await store.GetLatestEventAsync(worldId, "World");
        var latestLanguage = await store.GetLatestEventAsync(worldId, "Language");
        var latestOverall = await store.GetLatestEventAsync(worldId);

        Assert.NotNull(latestWorld);
        Assert.NotNull(latestLanguage);
        Assert.NotNull(latestOverall);

        Assert.Equal("World", latestWorld!.DomainLayer);
        Assert.Equal(2, latestWorld.Tick);

        Assert.Equal("Language", latestLanguage!.DomainLayer);
        Assert.Equal(5, latestLanguage.Tick);

        // Overall latest should be the Language event at tick 5.
        Assert.Equal(latestLanguage.Id, latestOverall!.Id);
    }

    [Fact]
    public async Task GetLatestEventAsync_ReturnsMostRecentEvent_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_task13_latest_{Guid.NewGuid():N}";

        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 1);
        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 5);

        var latest = await store.GetLatestEventAsync(worldId);

        Assert.NotNull(latest);
        Assert.Equal(5, latest!.Tick);
    }

    [Fact]
    public async Task VerifyChainAsync_VerifiesPerDomainAndAllDomains_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_task11_verify_{Guid.NewGuid():N}";

        // World chain
        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 1);
        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 2);
        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 3);

        // Language chain
        await store.AppendAsync(worldId, "TestEvent", "Language", "Language", worldId, EmptyPayload(), 1);
        await store.AppendAsync(worldId, "TestEvent", "Language", "Language", worldId, EmptyPayload(), 2);

        var worldChainValid = await store.VerifyChainAsync(worldId, "World");
        var languageChainValid = await store.VerifyChainAsync(worldId, "Language");
        var allChainsValid = await store.VerifyChainAsync(worldId);

        Assert.True(worldChainValid);
        Assert.True(languageChainValid);
        Assert.True(allChainsValid);
    }

    [Fact]
    public async Task VerifyChainAsync_DetectsCorruptedChain_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_task13_corrupt_{Guid.NewGuid():N}";

        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 1);
        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 2);

        // Tamper with stored hash directly via low-level API
        var db = context.Database;
        var docs = db.Query<ArangoWorldEventDocument>()
            .Where(d => d.WorldId == worldId)
            .OrderBy(d => d.Tick)
            .ToList();

        var last = docs[^1];
        last.Hash = new string('0', 64);
        db.Update<ArangoWorldEventDocument>(last); // break chain

        var valid = await store.VerifyChainAsync(worldId, "World");

        Assert.False(valid);
    }

    [Fact]
    public async Task ComputeWorldHashAsync_ChangesWhenLatestDomainEventChanges_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_task11_worldhash_{Guid.NewGuid():N}";

        // Initial events for two domains
        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 1);
        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 2);

        await store.AppendAsync(worldId, "TestEvent", "Language", "Language", worldId, EmptyPayload(), 1);

        var hash1 = await store.ComputeWorldHashAsync(worldId);

        Assert.False(string.IsNullOrWhiteSpace(hash1));

        // Change latest event in Language domain
        await store.AppendAsync(worldId, "TestEvent", "Language", "Language", worldId, EmptyPayload(), 2);

        var hash2 = await store.ComputeWorldHashAsync(worldId);

        Assert.False(string.IsNullOrWhiteSpace(hash2));
        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public async Task ComputeWorldHashAsync_SingleDomain_EqualsLatestEventHash_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_task11_singlehash_{Guid.NewGuid():N}";

        // Append several events in a single domain (World).
        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 1);
        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 5);
        await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 10);

        var worldHash = await store.ComputeWorldHashAsync(worldId);

        // Fetch the latest event for this world/domain directly from ArangoDB.
        var latestDoc = context.Database.Query<ArangoWorldEventDocument>()
            .Where(d => d.WorldId == worldId && d.DomainLayer == "World")
            .OrderByDescending(d => d.Tick)
            .ThenByDescending(d => d.RecordedAt)
            .FirstOrDefault();

        Assert.NotNull(latestDoc);
        Assert.False(string.IsNullOrWhiteSpace(latestDoc!.Hash));
        Assert.Equal(latestDoc.Hash, worldHash);
    }

    [Fact]
    public async Task ComputeWorldHashAsync_EqualsMerkleRootOfLatestDomainHashes_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_task11_merkle_{Guid.NewGuid():N}";

        // Build two domain chains: World and Language
        await store.AppendAsync(worldId, "TestEvent", "World", "World", "world-entity", EmptyPayload(), 1);
        await store.AppendAsync(worldId, "TestEvent", "World", "World", "world-entity", EmptyPayload(), 2);

        await store.AppendAsync(worldId, "TestEvent", "Language", "Language", "lang-1", EmptyPayload(), 1);
        await store.AppendAsync(worldId, "TestEvent", "Language", "Language", "lang-1", EmptyPayload(), 3);

        var worldHash = await store.ComputeWorldHashAsync(worldId);

        // Pull latest event per domain directly from ArangoDB. Materialize first so
        // that GroupBy is executed in-memory rather than via the Arango LINQ provider.
        var allDocsForWorld = context.Database.Query<ArangoWorldEventDocument>()
            .Where(d => d.WorldId == worldId)
            .ToList();

        var latestDocs = allDocsForWorld
            .GroupBy(d => d.DomainLayer, StringComparer.Ordinal)
            .Select(g => g
                .OrderByDescending(d => d.Tick)
                .ThenByDescending(d => d.RecordedAt)
                .First())
            .OrderBy(d => d.DomainLayer, StringComparer.Ordinal)
            .ToList();

        Assert.NotEmpty(latestDocs);

        var leafHashes = new List<byte[]>(latestDocs.Count);
        foreach (var doc in latestDocs)
        {
            Assert.False(string.IsNullOrWhiteSpace(doc.Hash));
            leafHashes.Add(Convert.FromHexString(doc.Hash));
        }

        // Compute Merkle root exactly as in ArangoEventStore.
        var currentLevel = leafHashes;
        while (currentLevel.Count > 1)
        {
            var nextLevel = new List<byte[]>((currentLevel.Count + 1) / 2);

            for (var i = 0; i < currentLevel.Count; i += 2)
            {
                var left = currentLevel[i];
                var right = i + 1 < currentLevel.Count ? currentLevel[i + 1] : left;

                var combined = new byte[left.Length + right.Length];
                Buffer.BlockCopy(left, 0, combined, 0, left.Length);
                Buffer.BlockCopy(right, 0, combined, left.Length, right.Length);

                var rootBytes = SHA256.HashData(combined);
                nextLevel.Add(rootBytes);
            }

            currentLevel = nextLevel;
        }

        var expectedRoot = Convert.ToHexString(currentLevel[0]).ToLowerInvariant();

        Assert.False(string.IsNullOrWhiteSpace(worldHash));
        Assert.Equal(expectedRoot, worldHash);
    }

    [Fact]
    public async Task ComputeWorldHashAsync_ChangesWhenDomainDropped_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_task11_dropdomain_{Guid.NewGuid():N}";

        // Build two domain chains: World and Language
        await store.AppendAsync(worldId, "TestEvent", "World", "World", "world-entity", EmptyPayload(), 1);
        await store.AppendAsync(worldId, "TestEvent", "World", "World", "world-entity", EmptyPayload(), 2);

        await store.AppendAsync(worldId, "TestEvent", "Language", "Language", "lang-1", EmptyPayload(), 1);
        await store.AppendAsync(worldId, "TestEvent", "Language", "Language", "lang-1", EmptyPayload(), 3);

        var hashBefore = await store.ComputeWorldHashAsync(worldId);

        Assert.False(string.IsNullOrWhiteSpace(hashBefore));

        // Remove all Language-domain events for this world directly via ArangoDB.
        var languageDocs = context.Database.Query<ArangoWorldEventDocument>()
            .Where(d => d.WorldId == worldId && d.DomainLayer == "Language")
            .ToList();

        Assert.NotEmpty(languageDocs);

        foreach (var doc in languageDocs)
        {
            context.Database.Remove<ArangoWorldEventDocument>(doc);
        }

        var hashAfter = await store.ComputeWorldHashAsync(worldId);

        Assert.False(string.IsNullOrWhiteSpace(hashAfter));
        Assert.NotEqual(hashBefore, hashAfter);
    }

    [Fact]
    public async Task CreateGenesisAsync_CreatesGenesisWithNullPreviousHash_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_task13_genesis_{Guid.NewGuid():N}";

        using var parameters = JsonDocument.Parse("{\"seed\":123}");

        var genesis = await store.CreateGenesisAsync(worldId, 123UL, parameters);

        Assert.Equal(worldId, genesis.WorldId);
        Assert.Equal(0, genesis.Tick);
        Assert.Equal("Genesis", genesis.EventType);
        Assert.Null(genesis.PreviousHash);
        Assert.False(string.IsNullOrWhiteSpace(genesis.Hash));
    }

    [Fact]
    public async Task AppendAsync_HandlesConcurrentAppends_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_task13_concurrent_{Guid.NewGuid():N}";

        const int appendCount = 8;
        var tasks = new Task[appendCount];

        for (var i = 0; i < appendCount; i++)
        {
            var tick = i + 1;
            tasks[i] = store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), tick);
        }

        await Task.WhenAll(tasks);

        var events = await store.GetEventsAsync(worldId);

        Assert.Equal(appendCount, events.Count);

        // Ensure chain is valid despite concurrent appends
        var valid = await store.VerifyChainAsync(worldId, "World");
        Assert.True(valid);
    }

    [Fact]
    public async Task AppendAsync_Performance_IsBelow100MillisecondsPerEvent_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_task13_perf_{Guid.NewGuid():N}";
        const int eventCount = 50;

        var stopwatch = Stopwatch.StartNew();

        for (var i = 0; i < eventCount; i++)
        {
            var tick = i + 1;
            await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), tick);
        }

        stopwatch.Stop();

        var averageMilliseconds = stopwatch.Elapsed.TotalMilliseconds / eventCount;

        Assert.True(
            averageMilliseconds < 100,
            $"Average append time {averageMilliseconds:F2} ms exceeded 100 ms per event for {eventCount} events.");
    }

    [Fact]
    public async Task ComputeWorldHashAsync_ReturnsEmptyString_WhenNoEvents_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_task11_empty_{Guid.NewGuid():N}";

        var hash = await store.ComputeWorldHashAsync(worldId);

        Assert.Equal(string.Empty, hash);
    }

    [Fact]
    public async Task GetChainHeadsAsync_ReturnsEmptyDictionary_WhenNoEvents_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_chainheads_empty_{Guid.NewGuid():N}";

        var chainHeads = await store.GetChainHeadsAsync(worldId);

        Assert.Empty(chainHeads);
    }

    [Fact]
    public async Task GetChainHeadsAsync_ReturnsLatestHashPerDomain_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_chainheads_multi_{Guid.NewGuid():N}";

        // Build two domain chains: World and Language
        await store.AppendAsync(worldId, "TestEvent", "World", "World", "world-entity", EmptyPayload(), 1);
        var worldLatest = await store.AppendAsync(worldId, "TestEvent", "World", "World", "world-entity", EmptyPayload(), 2);

        await store.AppendAsync(worldId, "TestEvent", "Language", "Language", "lang-1", EmptyPayload(), 1);
        var langLatest = await store.AppendAsync(worldId, "TestEvent", "Language", "Language", "lang-1", EmptyPayload(), 3);

        var chainHeads = await store.GetChainHeadsAsync(worldId);

        Assert.Equal(2, chainHeads.Count);
        Assert.True(chainHeads.ContainsKey("World"));
        Assert.True(chainHeads.ContainsKey("Language"));
        Assert.Equal(worldLatest.Hash, chainHeads["World"]);
        Assert.Equal(langLatest.Hash, chainHeads["Language"]);
    }

    [Fact]
    public async Task GetChainHeadsAsync_UpdatesWhenNewEventAppended_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_chainheads_update_{Guid.NewGuid():N}";

        var e1 = await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 1);

        var headsBefore = await store.GetChainHeadsAsync(worldId);
        Assert.Single(headsBefore);
        Assert.Equal(e1.Hash, headsBefore["World"]);

        var e2 = await store.AppendAsync(worldId, "TestEvent", "World", "World", worldId, EmptyPayload(), 2);

        var headsAfter = await store.GetChainHeadsAsync(worldId);
        Assert.Single(headsAfter);
        Assert.Equal(e2.Hash, headsAfter["World"]);
        Assert.NotEqual(headsBefore["World"], headsAfter["World"]);
    }

    [Fact]
    public async Task ComputeWorldHashAsync_UsesChainHeads_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoEventStore(context.Database);

        var worldId = $"world_chainheads_worldhash_{Guid.NewGuid():N}";

        // Build two domain chains
        await store.AppendAsync(worldId, "TestEvent", "World", "World", "world-entity", EmptyPayload(), 1);
        await store.AppendAsync(worldId, "TestEvent", "Language", "Language", "lang-1", EmptyPayload(), 1);

        var chainHeads = await store.GetChainHeadsAsync(worldId);
        var worldHash = await store.ComputeWorldHashAsync(worldId);

        // Verify that chain heads were used to compute world hash
        Assert.Equal(2, chainHeads.Count);
        Assert.False(string.IsNullOrWhiteSpace(worldHash));

        // Manually compute expected Merkle root from chain heads
        var sortedHashes = chainHeads
            .OrderBy(k => k.Key, StringComparer.Ordinal)
            .Select(k => Convert.FromHexString(k.Value))
            .ToList();

        var currentLevel = sortedHashes;
        while (currentLevel.Count > 1)
        {
            var nextLevel = new List<byte[]>((currentLevel.Count + 1) / 2);
            for (var i = 0; i < currentLevel.Count; i += 2)
            {
                var left = currentLevel[i];
                var right = i + 1 < currentLevel.Count ? currentLevel[i + 1] : left;
                var combined = new byte[left.Length + right.Length];
                Buffer.BlockCopy(left, 0, combined, 0, left.Length);
                Buffer.BlockCopy(right, 0, combined, left.Length, right.Length);
                nextLevel.Add(SHA256.HashData(combined));
            }
            currentLevel = nextLevel;
        }

        var expectedHash = Convert.ToHexString(currentLevel[0]).ToLowerInvariant();
        Assert.Equal(expectedHash, worldHash);
    }
}
