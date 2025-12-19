using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Events.Materialization;
using SimWorld.Events.Materialization.Models;
using SimWorld.Infrastructure.Materialization.Snapshots;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Unit.Materialization.Snapshots;

public sealed class SnapshotServiceTests
{
    private sealed class TestDocument
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Value { get; set; }
    }

    private sealed class FakeWorldStateReader : IWorldStateReader
    {
        private readonly Dictionary<string, List<object>> _collections;

        public CanonicalTick Tick { get; }

        public FakeWorldStateReader(CanonicalTick tick, Dictionary<string, List<object>> collections)
        {
            Tick = tick;
            _collections = collections;
        }

        public Task<T?> GetAsync<T>(string collection, string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<T?>(default);
        }

        public async IAsyncEnumerable<T> QueryAsync<T>(
            string collection,
            string? filter = null,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            if (_collections.TryGetValue(collection, out var docs))
            {
                foreach (var doc in docs)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (doc is T t)
                    {
                        yield return t;
                    }

                    await Task.Yield();
                }
            }
        }
    }

    private sealed class FakeReconstructor : IWorldStateReconstructor
    {
        private readonly IWorldStateReader _state;

        public FakeReconstructor(IWorldStateReader state)
        {
            _state = state;
        }

        public Task<ReconstructedWorld> ReconstructAtTickAsync(
            string worldId,
            CanonicalTick targetTick,
            ReconstructionOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            var result = new ReconstructedWorld
            {
                WorldId = worldId,
                Tick = targetTick,
                SnapshotSourceTick = targetTick,
                EventsReplayed = 0,
                ReconstructionTime = TimeSpan.Zero,
                State = _state
            };

            return Task.FromResult(result);
        }

        public Task<VerificationResult> VerifyStateIntegrityAsync(
            string worldId,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }

    private sealed class FakeSnapshotStore : ISnapshotStore
    {
        public readonly List<(string WorldId, CanonicalTick Tick, byte[] Payload)> Saved = new();

        public Task SaveSnapshotAsync(
            string worldId,
            CanonicalTick tick,
            Stream compressedState,
            CancellationToken cancellationToken = default)
        {
            using var ms = new MemoryStream();
            compressedState.CopyTo(ms);
            Saved.Add((worldId, tick, ms.ToArray()));
            return Task.CompletedTask;
        }

        public Task<WorldSnapshot?> GetNearestSnapshotAsync(
            string worldId,
            CanonicalTick targetTick,
            CancellationToken cancellationToken = default)
            => Task.FromResult<WorldSnapshot?>(null);

        public Task<Stream> LoadSnapshotAsync(
            string snapshotId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<Stream>(new MemoryStream());

        public Task<IReadOnlyList<WorldSnapshot>> ListSnapshotsAsync(
            string worldId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<WorldSnapshot>>(Array.Empty<WorldSnapshot>());
    }

    private static IAsyncEnumerable<TestDocument> ToAsync(IEnumerable<TestDocument> docs)
        => GetAsync(docs);

    private static async IAsyncEnumerable<TestDocument> GetAsync(IEnumerable<TestDocument> docs)
    {
        foreach (var doc in docs)
        {
            yield return doc;
            await Task.Yield();
        }
    }

    private static WorldEvent CreateEvent(string worldId, long tick, string eventType)
    {
        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = eventType,
            DomainLayer = "World",
            EntityType = "World",
            EntityId = worldId,
            Payload = JsonDocument.Parse("{}"),
            PreviousHash = null,
            Hash = "hash_" + tick,
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };
    }

    [Fact]
    public async Task CreateSnapshotAsync_PopulatesCollectionHashes_AsExpected()
    {
        var worldId = "world_snapshot_service";
        var tick = CanonicalTick.FromLong(100);

        var docs = new List<TestDocument>
        {
            new() { Id = "a", Name = "Alpha", Value = 1 },
            new() { Id = "b", Name = "Beta", Value = 2 }
        };

        var stateCollections = new Dictionary<string, List<object>>
        {
            { "regions", new List<object>(docs) }
        };

        var stateReader = new FakeWorldStateReader(tick, stateCollections);
        var reconstructor = new FakeReconstructor(stateReader);
        var store = new FakeSnapshotStore();
        var compressor = new SnapshotCompressor();
        var hasher = new CollectionHasher();

        var expectedHash = await hasher.ComputeHashAsync(ToAsync(docs));

        var fixedNow = new DateTimeOffset(2024, 12, 1, 12, 0, 0, TimeSpan.Zero);

        var service = new SnapshotService(
            store,
            compressor,
            hasher,
            reconstructor,
            collectionsToHash: new[] { "regions" },
            clock: () => fixedNow,
            simWorldVersion: "1.2.3-test");

        var snapshot = await service.CreateSnapshotAsync(worldId, tick);

        Assert.Equal(worldId, snapshot.WorldId);
        Assert.Equal(tick, snapshot.Tick);
        Assert.Equal("1.2.3-test", snapshot.SimWorldVersion);

        Assert.True(snapshot.CollectionHashes.ContainsKey("regions"));
        Assert.Equal(expectedHash, snapshot.CollectionHashes["regions"]);

        Assert.Single(store.Saved);
        Assert.Equal(worldId, store.Saved[0].WorldId);
        Assert.Equal(tick, store.Saved[0].Tick);
        Assert.NotEmpty(store.Saved[0].Payload);
    }

    [Fact]
    public async Task VerifySnapshotAsync_ReturnsValid_WhenHashesMatch()
    {
        var worldId = "world_snapshot_verify";
        var tick = CanonicalTick.FromLong(200);

        var docs = new List<TestDocument>
        {
            new() { Id = "x", Name = "X", Value = 10 },
            new() { Id = "y", Name = "Y", Value = 20 }
        };

        var stateCollections = new Dictionary<string, List<object>>
        {
            { "regions", new List<object>(docs) }
        };

        var stateReader = new FakeWorldStateReader(tick, stateCollections);
        var reconstructor = new FakeReconstructor(stateReader);
        var store = new FakeSnapshotStore();
        var compressor = new SnapshotCompressor();
        var hasher = new CollectionHasher();

        var expectedHash = await hasher.ComputeHashAsync(ToAsync(docs));

        var snapshot = new WorldSnapshot
        {
            Id = $"snapshot_{worldId}_{tick.Value}",
            WorldId = worldId,
            Tick = tick,
            CreatedAt = DateTimeOffset.UtcNow,
            LastEventHash = string.Empty,
            EventCount = 0,
            CollectionHashes = new Dictionary<string, string>
            {
                ["regions"] = expectedHash
            },
            Type = SnapshotType.Full,
            CompressedSizeBytes = 0,
            SimWorldVersion = "1.0.0",
            CollectionSchemaVersions = new Dictionary<string, int>()
        };

        var service = new SnapshotService(
            store,
            compressor,
            hasher,
            reconstructor,
            collectionsToHash: new[] { "regions" });

        var result = await service.VerifySnapshotAsync(snapshot);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public async Task VerifySnapshotAsync_ReturnsInvalid_WhenHashesDiffer()
    {
        var worldId = "world_snapshot_verify_bad";
        var tick = CanonicalTick.FromLong(300);

        var docs = new List<TestDocument>
        {
            new() { Id = "x", Name = "X", Value = 10 }
        };

        var stateCollections = new Dictionary<string, List<object>>
        {
            { "regions", new List<object>(docs) }
        };

        var stateReader = new FakeWorldStateReader(tick, stateCollections);
        var reconstructor = new FakeReconstructor(stateReader);
        var store = new FakeSnapshotStore();
        var compressor = new SnapshotCompressor();
        var hasher = new CollectionHasher();

        var snapshot = new WorldSnapshot
        {
            Id = $"snapshot_{worldId}_{tick.Value}",
            WorldId = worldId,
            Tick = tick,
            CreatedAt = DateTimeOffset.UtcNow,
            LastEventHash = string.Empty,
            EventCount = 0,
            CollectionHashes = new Dictionary<string, string>
            {
                ["regions"] = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
            },
            Type = SnapshotType.Full,
            CompressedSizeBytes = 0,
            SimWorldVersion = "1.0.0",
            CollectionSchemaVersions = new Dictionary<string, int>()
        };

        var service = new SnapshotService(
            store,
            compressor,
            hasher,
            reconstructor,
            collectionsToHash: new[] { "regions" });

        var result = await service.VerifySnapshotAsync(snapshot);

        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Errors);
        Assert.Contains(result.Errors, e => e.Contains("regions"));
    }
}
