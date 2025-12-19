using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Events.Materialization;
using SimWorld.Events.Materialization.Models;
using SimWorld.Infrastructure.Materialization.Snapshots;
using SimWorld.Time;
using Xunit;
using StorageEventStore = SimWorld.Storage.IEventStore;

namespace SimWorld.Tests.Unit.Materialization.Snapshots;

public sealed class DefaultStateVerifierTests
{
    private sealed class TestDocument
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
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

        public string? LastWorldId { get; private set; }
        public CanonicalTick LastTick { get; private set; }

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
            LastWorldId = worldId;
            LastTick = targetTick;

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

    private sealed class FakeEventStore : StorageEventStore
    {
        private readonly WorldEvent? _latestEvent;

        public FakeEventStore(WorldEvent? latestEvent)
        {
            _latestEvent = latestEvent;
        }

        public Task<WorldEvent> AppendAsync(
            string worldId,
            string eventType,
            string domainLayer,
            string entityType,
            string entityId,
            System.Text.Json.JsonDocument payload,
            long tick,
            string? causalEventId = null,
            string? causalChainId = null,
            string? description = null,
            int? significanceScore = null,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyList<WorldEvent>> GetEventsAsync(
            string worldId,
            long? fromTick = null,
            long? toTick = null,
            string? domainLayer = null,
            string? entityType = null,
            string? entityId = null,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<WorldEvent?> GetLatestEventAsync(
            string worldId,
            string? domainLayer = null,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<WorldEvent?>(_latestEvent);
        }

        public Task<bool> VerifyChainAsync(
            string worldId,
            string? domainLayer = null,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyDictionary<string, string>> GetChainHeadsAsync(string worldId, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyList<SimWorld.Storage.DomainHead>> GetDomainHeadsAsync(string worldId, long canonicalTick, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<string> ComputeWorldHashAsync(string worldId, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<WorldEvent> CreateGenesisAsync(
            string worldId,
            ulong seed,
            System.Text.Json.JsonDocument parameters,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }

    [Fact]
    public async Task ComputeCollectionHashAsync_UsesLatestTickAndHashesCollection()
    {
        var worldId = "world_verifier_latest";
        var latestTick = CanonicalTick.FromLong(42);

        var docs = new List<TestDocument>
        {
            new() { Id = "a", Name = "Alpha" },
            new() { Id = "b", Name = "Beta" }
        };

        var collections = new Dictionary<string, List<object>>
        {
            { "regions", new List<object>(docs) }
        };

        var stateReader = new FakeWorldStateReader(latestTick, collections);
        var reconstructor = new FakeReconstructor(stateReader);
        var hasher = new CollectionHasher();

        var latestEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = latestTick.Value,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "Test",
            DomainLayer = "World",
            EntityType = "World",
            EntityId = worldId,
            Payload = System.Text.Json.JsonDocument.Parse("{}"),
            PreviousHash = null,
            Hash = "hash",
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };

        var eventStore = new FakeEventStore(latestEvent);

        var verifier = new DefaultStateVerifier(reconstructor, hasher, eventStore);

        var expectedHash = await hasher.ComputeHashAsync(ToAsync(docs));

        var actualHash = await verifier.ComputeCollectionHashAsync(worldId, "regions");

        Assert.Equal(expectedHash, actualHash);
        Assert.Equal(worldId, reconstructor.LastWorldId);
        Assert.Equal(latestTick, reconstructor.LastTick);
    }

    [Fact]
    public async Task VerifyReplayConsistencyAsync_ReturnsValid_WhenHashesMatch()
    {
        var worldId = "world_verifier_replay_ok";
        var tick = CanonicalTick.FromLong(10);

        var docs = new List<TestDocument>
        {
            new() { Id = "x", Name = "X" },
            new() { Id = "y", Name = "Y" }
        };

        var collections = new Dictionary<string, List<object>>
        {
            { "regions", new List<object>(docs) }
        };

        var stateReader = new FakeWorldStateReader(tick, collections);
        var reconstructor = new FakeReconstructor(stateReader);
        var hasher = new CollectionHasher();
        var eventStore = new FakeEventStore(latestEvent: null);

        var expectedHash = await hasher.ComputeHashAsync(ToAsync(docs));

        var expected = new Dictionary<string, string>
        {
            ["regions"] = expectedHash
        };

        var verifier = new DefaultStateVerifier(reconstructor, hasher, eventStore);

        var result = await verifier.VerifyReplayConsistencyAsync(worldId, tick, expected);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public async Task VerifyReplayConsistencyAsync_ReturnsInvalid_WhenHashesDiffer()
    {
        var worldId = "world_verifier_replay_bad";
        var tick = CanonicalTick.FromLong(10);

        var docs = new List<TestDocument>
        {
            new() { Id = "x", Name = "X" }
        };

        var collections = new Dictionary<string, List<object>>
        {
            { "regions", new List<object>(docs) }
        };

        var stateReader = new FakeWorldStateReader(tick, collections);
        var reconstructor = new FakeReconstructor(stateReader);
        var hasher = new CollectionHasher();
        var eventStore = new FakeEventStore(latestEvent: null);

        var expected = new Dictionary<string, string>
        {
            ["regions"] = new string('a', 64)
        };

        var verifier = new DefaultStateVerifier(reconstructor, hasher, eventStore);

        var result = await verifier.VerifyReplayConsistencyAsync(worldId, tick, expected);

        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Errors);
        Assert.Contains(result.Errors, e => e.Contains("regions", StringComparison.Ordinal));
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
}
