using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Events.Materialization;
using SimWorld.Events.Materialization.Models;
using SimWorld.Infrastructure.Materialization.Snapshots;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Unit.Materialization.Snapshots;

public sealed class SnapshotServiceEventCountTests
{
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
        private readonly Dictionary<long, int> _eventsReplayedByTick;

        public FakeReconstructor(IWorldStateReader state, Dictionary<long, int> eventsReplayedByTick)
        {
            _state = state;
            _eventsReplayedByTick = eventsReplayedByTick;
        }

        public Task<ReconstructedWorld> ReconstructAtTickAsync(
            string worldId,
            CanonicalTick targetTick,
            ReconstructionOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            var eventsReplayed = _eventsReplayedByTick.TryGetValue(targetTick.Value, out var value)
                ? value
                : 0;

            var result = new ReconstructedWorld
            {
                WorldId = worldId,
                Tick = targetTick,
                SnapshotSourceTick = CanonicalTick.FromLong(0),
                EventsReplayed = eventsReplayed,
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

    private sealed class BaselineSnapshotStore : ISnapshotStore
    {
        public WorldSnapshot? BaselineSnapshot { get; set; }

        public Task SaveSnapshotAsync(
            string worldId,
            CanonicalTick tick,
            Stream compressedState,
            CancellationToken cancellationToken = default)
        {
            // No-op for this test; baseline metadata is injected via BaselineSnapshot.
            return Task.CompletedTask;
        }

        public Task<WorldSnapshot?> GetNearestSnapshotAsync(
            string worldId,
            CanonicalTick targetTick,
            CancellationToken cancellationToken = default)
        {
            if (BaselineSnapshot is null)
            {
                return Task.FromResult<WorldSnapshot?>(null);
            }

            if (!string.Equals(BaselineSnapshot.WorldId, worldId, StringComparison.Ordinal))
            {
                return Task.FromResult<WorldSnapshot?>(null);
            }

            if (BaselineSnapshot.Tick.Value < targetTick.Value)
            {
                return Task.FromResult<WorldSnapshot?>(BaselineSnapshot);
            }

            return Task.FromResult<WorldSnapshot?>(null);
        }

        public Task<Stream> LoadSnapshotAsync(
            string snapshotId,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyList<WorldSnapshot>> ListSnapshotsAsync(
            string worldId,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }

    [Fact]
    public async Task CreateSnapshotAsync_EventCount_IsCumulativeFromBaseline()
    {
        var worldId = "world_eventcount_cumulative";
        var tick1 = CanonicalTick.FromLong(10);
        var tick2 = CanonicalTick.FromLong(20);

        var collections = new Dictionary<string, List<object>>();
        var stateReader = new FakeWorldStateReader(tick2, collections);

        var eventsReplayedByTick = new Dictionary<long, int>
        {
            [tick1.Value] = 10,
            [tick2.Value] = 10
        };

        var reconstructor = new FakeReconstructor(stateReader, eventsReplayedByTick);
        var store = new BaselineSnapshotStore();
        var compressor = new SnapshotCompressor();
        var hasher = new CollectionHasher();

        // Baseline snapshot metadata used when creating the second snapshot.
        store.BaselineSnapshot = new WorldSnapshot
        {
            Id = $"snapshot_{worldId}_{tick1.Value}",
            WorldId = worldId,
            Tick = tick1,
            CreatedAt = DateTimeOffset.UtcNow,
            LastEventHash = string.Empty,
            EventCount = 10,
            CollectionHashes = new Dictionary<string, string>(),
            Type = SnapshotType.Full,
            CompressedSizeBytes = 0,
            SimWorldVersion = "test",
            CollectionSchemaVersions = new Dictionary<string, int>()
        };

        var fixedNow = new DateTimeOffset(2024, 12, 1, 12, 0, 0, TimeSpan.Zero);

        var service = new SnapshotService(
            store,
            compressor,
            hasher,
            reconstructor,
            collectionsToHash: new[] { "regions" },
            clock: () => fixedNow,
            simWorldVersion: "1.2.3-test");

        var snapshot1 = await service.CreateSnapshotAsync(worldId, tick1);
        var snapshot2 = await service.CreateSnapshotAsync(worldId, tick2);

        Assert.Equal(10, snapshot1.EventCount);
        Assert.Equal(20, snapshot2.EventCount);
        Assert.True(snapshot2.EventCount >= snapshot1.EventCount);
    }
}
