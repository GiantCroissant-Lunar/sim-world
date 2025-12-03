using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Storage;
using SimWorld.Storage.ArangoDB;
using SimWorld.Storage.ArangoDB.Repositories;
using Xunit;

namespace SimWorld.Tests.Unit.Storage;

public sealed class ArangoSnapshotStoreTests
{
    private static WorldSnapshot CreateSnapshot(
        string worldId = "world-001",
        long tick = 100,
        string chainHash = "hash-001")
    {
        var state = JsonDocument.Parse("{\"value\":42}");

        return new WorldSnapshot
        {
            WorldId = worldId,
            Tick = tick,
            ChainHash = chainHash,
            CreatedAt = DateTimeOffset.UtcNow,
            State = state
        };
    }

    [Fact]
    public void Constructor_Throws_WhenDatabaseIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new ArangoSnapshotStore((ArangoDB.Client.IArangoDatabase)null!));
    }

    private sealed class FakeSnapshotDatabase : IArangoSnapshotDatabase
    {
        public List<ArangoWorldSnapshotDocument> Snapshots { get; } = new();

        public IQueryable<ArangoWorldSnapshotDocument> QuerySnapshots()
        {
            return Snapshots.AsQueryable();
        }

        public void InsertSnapshot(ArangoWorldSnapshotDocument document)
        {
            if (document is null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            Snapshots.Add(document);
        }
    }

    [Fact]
    public async Task SaveSnapshotAsync_Throws_WhenSnapshotIsNull()
    {
        var db = new FakeSnapshotDatabase();
        var store = new ArangoSnapshotStore(db);

        await Assert.ThrowsAsync<ArgumentNullException>(() => store.SaveSnapshotAsync(null!));
    }

    [Fact]
    public async Task SaveSnapshotAsync_InsertsDocumentWithExpectedFields()
    {
        var db = new FakeSnapshotDatabase();
        var store = new ArangoSnapshotStore(db);

        var snapshot = CreateSnapshot(worldId: "world-xyz", tick: 123, chainHash: "chain-hash-xyz");

        await store.SaveSnapshotAsync(snapshot, CancellationToken.None);

        Assert.Single(db.Snapshots);
        var doc = db.Snapshots[0];

        Assert.Equal("world-xyz", doc.WorldId);
        Assert.Equal(123, doc.Tick);
        Assert.Equal("chain-hash-xyz", doc.ChainHash);
        Assert.Equal(snapshot.CreatedAt, doc.CreatedAt);

        // State is stored as raw JSON string.
        using var parsed = JsonDocument.Parse(doc.State);
        Assert.Equal(42, parsed.RootElement.GetProperty("value").GetInt32());

    }

    [Fact]
    public async Task GetNearestSnapshotAsync_Throws_WhenWorldIdIsNull()
    {
        var db = new FakeSnapshotDatabase();
        var store = new ArangoSnapshotStore(db);

        await Assert.ThrowsAsync<ArgumentNullException>(() => store.GetNearestSnapshotAsync(null!, 10));
    }

    [Fact]
    public async Task GetNearestSnapshotAsync_ReturnsNull_WhenNoSnapshotsExist()
    {
        var db = new FakeSnapshotDatabase();
        var store = new ArangoSnapshotStore(db);

        var result = await store.GetNearestSnapshotAsync("world-001", 100, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetNearestSnapshotAsync_ReturnsSnapshotWithLargestTickLessOrEqualToTarget()
    {
        var snapshots = new List<ArangoWorldSnapshotDocument>
        {
            new()
            {
                Id = "s1",
                WorldId = "world-001",
                Tick = 50,
                ChainHash = "hash-50",
                CreatedAt = DateTimeOffset.UnixEpoch.AddSeconds(1),
                State = "{\"v\":1}"
            },
            new()
            {
                Id = "s2",
                WorldId = "world-001",
                Tick = 100,
                ChainHash = "hash-100",
                CreatedAt = DateTimeOffset.UnixEpoch.AddSeconds(2),
                State = "{\"v\":2}"
            },
            new()
            {
                Id = "s3",
                WorldId = "world-001",
                Tick = 150,
                ChainHash = "hash-150",
                CreatedAt = DateTimeOffset.UnixEpoch.AddSeconds(3),
                State = "{\"v\":3}"
            }
        };

        var db = new FakeSnapshotDatabase();
        db.Snapshots.AddRange(snapshots);

        var store = new ArangoSnapshotStore(db);

        var result = await store.GetNearestSnapshotAsync("world-001", 120, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("world-001", result!.WorldId);
        Assert.Equal(100, result.Tick);
        Assert.Equal("hash-100", result.ChainHash);
    }
}
