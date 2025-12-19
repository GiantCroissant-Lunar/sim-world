using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Events.Materialization;
using SimWorld.Events.Materialization.Models;
using SimWorld.Infrastructure.Materialization;
using SimWorld.Time;
using SimWorld.Infrastructure.Materialization.Snapshots;
using StorageEventStore = SimWorld.Storage.IEventStore;
using Xunit;

namespace SimWorld.Tests.Unit.Materialization;

public sealed class WorldStateReconstructorTests
{
    [Fact]
    public async Task ReconstructAtTickAsync_ReplaysEventsAndBuildsState()
    {
        var worldId = "world-1";
        var targetTick = CanonicalTick.FromLong(3);

        var events = new List<WorldEvent>
        {
            CreateIncrementEvent(worldId, 1),
            CreateIncrementEvent(worldId, 2),
            CreateIncrementEvent(worldId, 3)
        };

        var eventStore = new FakeEventStore(events);
        var snapshotStore = new NullSnapshotStore();
        var projector = new CounterProjector();

        var reconstructor = new WorldStateReconstructor(
            eventStore,
            snapshotStore,
            new[] { projector });

        var result = await reconstructor.ReconstructAtTickAsync(
            worldId,
            targetTick,
            options: null,
            cancellationToken: CancellationToken.None);

        Assert.Equal(worldId, result.WorldId);
        Assert.Equal(targetTick, result.Tick);
        Assert.Equal(CanonicalTick.FromLong(0), result.SnapshotSourceTick);
        Assert.Equal(3, result.EventsReplayed);
        Assert.True(result.ReconstructionTime >= TimeSpan.Zero);

        var document = await result.State.GetAsync<TestCounter>("counters", "counter-1");
        Assert.NotNull(document);
        Assert.Equal(3, document!.Value);
    }

    [Fact]
    public async Task ReconstructAtTickAsync_RespectsTargetTick()
    {
        var worldId = "world-2";
        var targetTick = CanonicalTick.FromLong(3);

        var events = new List<WorldEvent>
        {
            CreateIncrementEvent(worldId, 1),
            CreateIncrementEvent(worldId, 2),
            CreateIncrementEvent(worldId, 3),
            CreateIncrementEvent(worldId, 4),
            CreateIncrementEvent(worldId, 5)
        };

        var eventStore = new FakeEventStore(events);
        var snapshotStore = new NullSnapshotStore();
        var projector = new CounterProjector();

        var reconstructor = new WorldStateReconstructor(
            eventStore,
            snapshotStore,
            new[] { projector });

        var result = await reconstructor.ReconstructAtTickAsync(
            worldId,
            targetTick,
            options: null,
            cancellationToken: CancellationToken.None);

        Assert.Equal(3, result.EventsReplayed);

        var document = await result.State.GetAsync<TestCounter>("counters", "counter-1");
        Assert.NotNull(document);
        Assert.Equal(3, document!.Value);
    }

    [Fact]
    public async Task VerifyStateIntegrityAsync_DelegatesToEventStore()
    {
        var worldId = "world-3";
        var events = new List<WorldEvent>();
        var eventStore = new FakeEventStore(events)
        {
            VerifyChainResult = false
        };

        var snapshotStore = new NullSnapshotStore();
        var projector = new CounterProjector();

        var reconstructor = new WorldStateReconstructor(
            eventStore,
            snapshotStore,
            new[] { projector });

        var result = await reconstructor.VerifyStateIntegrityAsync(worldId, CancellationToken.None);

        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public async Task ReconstructAtTickAsync_UsesSnapshotBaseline_WhenAvailable()
    {
        var worldId = "world-snapshot";
        var snapshotTick = CanonicalTick.FromLong(5);
        var targetTick = CanonicalTick.FromLong(8);

        // Snapshot baseline: counter value = 5 at tick 5.
        var snapshotCounter = new TestCounter
        {
            Id = "counter-1",
            Value = 5
        };

        var snapshotPayload = new
        {
            WorldId = worldId,
            Tick = snapshotTick.Value,
            Collections = new Dictionary<string, object>
            {
                ["counters"] = new[]
                {
                    new
                    {
                        Type = typeof(TestCounter).AssemblyQualifiedName!,
                        Data = snapshotCounter
                    }
                }
            }
        };

        using var snapshotStream = new MemoryStream();
        await JsonSerializer.SerializeAsync(snapshotStream, snapshotPayload);
        snapshotStream.Position = 0;

        // Events after snapshot: three increments at ticks 6, 7, 8.
        var events = new List<WorldEvent>
        {
            CreateIncrementEvent(worldId, 6),
            CreateIncrementEvent(worldId, 7),
            CreateIncrementEvent(worldId, 8)
        };

        var eventStore = new FakeEventStore(events);
        var snapshotStore = new SingleSnapshotStore(worldId, snapshotTick, snapshotStream);
        var projector = new CounterProjector();

        var reconstructor = new WorldStateReconstructor(
            eventStore,
            snapshotStore,
            new[] { projector });

        var result = await reconstructor.ReconstructAtTickAsync(
            worldId,
            targetTick,
            options: null,
            cancellationToken: CancellationToken.None);

        Assert.Equal(snapshotTick, result.SnapshotSourceTick);
        Assert.Equal(3, result.EventsReplayed); // Only 6, 7, 8

        var document = await result.State.GetAsync<TestCounter>("counters", "counter-1");
        Assert.NotNull(document);
        Assert.Equal(8, document!.Value); // 5 from snapshot + 3 events
    }

    private static WorldEvent CreateIncrementEvent(string worldId, long tick)
    {
        using var payload = JsonDocument.Parse("{}");

        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "Increment",
            DomainLayer = "Test",
            EntityType = "Counter",
            EntityId = "counter-1",
            Payload = payload,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };
    }

    private sealed class TestCounter
    {
        public string Id { get; set; } = string.Empty;

        public int Value { get; set; }
    }

    private sealed class CounterProjector : IEventProjector
    {
        public IReadOnlySet<string> HandledEventTypes { get; } =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "Increment"
            };

        public string DomainLayer => "Test";

        public async Task ApplyAsync(
            WorldEvent evt,
            IProjectionContext context,
            CancellationToken cancellationToken = default)
        {
            var existing = await context.GetAsync<TestCounter>(
                "counters",
                "counter-1",
                cancellationToken).ConfigureAwait(false);

            if (existing is null)
            {
                existing = new TestCounter
                {
                    Id = "counter-1",
                    Value = 0
                };
            }

            var updated = new TestCounter
            {
                Id = existing.Id,
                Value = existing.Value + 1
            };

            await context.UpsertAsync("counters", updated, cancellationToken).ConfigureAwait(false);
        }

        public Task RebuildAsync(
            IAsyncEnumerable<WorldEvent> events,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }

    private sealed class FakeEventStore : StorageEventStore
    {
        private readonly List<WorldEvent> _events;

        public FakeEventStore(List<WorldEvent> events)
        {
            _events = events ?? throw new ArgumentNullException(nameof(events));
        }

        public bool VerifyChainResult { get; set; } = true;

        public Task<WorldEvent> AppendAsync(
            string worldId,
            string eventType,
            string domainLayer,
            string entityType,
            string entityId,
            JsonDocument payload,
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
            if (worldId is null) throw new ArgumentNullException(nameof(worldId));

            cancellationToken.ThrowIfCancellationRequested();

            IEnumerable<WorldEvent> query = _events;

            query = query.Where(e => e.WorldId == worldId);

            if (fromTick.HasValue)
            {
                var from = fromTick.Value;
                query = query.Where(e => e.Tick >= from);
            }

            if (toTick.HasValue)
            {
                var to = toTick.Value;
                query = query.Where(e => e.Tick <= to);
            }

            if (!string.IsNullOrWhiteSpace(domainLayer))
            {
                query = query.Where(e => string.Equals(e.DomainLayer, domainLayer, StringComparison.Ordinal));
            }

            if (!string.IsNullOrWhiteSpace(entityType))
            {
                query = query.Where(e => string.Equals(e.EntityType, entityType, StringComparison.Ordinal));
            }

            if (!string.IsNullOrWhiteSpace(entityId))
            {
                query = query.Where(e => string.Equals(e.EntityId, entityId, StringComparison.Ordinal));
            }

            var ordered = query
                .OrderBy(e => e.Tick)
                .ThenBy(e => e.RecordedAt)
                .ToList();

            return Task.FromResult<IReadOnlyList<WorldEvent>>(ordered);
        }

        public Task<WorldEvent?> GetLatestEventAsync(
            string worldId,
            string? domainLayer = null,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<bool> VerifyChainAsync(
            string worldId,
            string? domainLayer = null,
            CancellationToken cancellationToken = default)
        {
            if (worldId is null) throw new ArgumentNullException(nameof(worldId));

            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(VerifyChainResult);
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
            JsonDocument parameters,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }

    private sealed class NullSnapshotStore : ISnapshotStore
    {
        public Task SaveSnapshotAsync(
            string worldId,
            CanonicalTick tick,
            System.IO.Stream compressedState,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<WorldSnapshot?> GetNearestSnapshotAsync(
            string worldId,
            CanonicalTick targetTick,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<WorldSnapshot?>(null);
        }

        public Task<System.IO.Stream> LoadSnapshotAsync(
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

    private sealed class SingleSnapshotStore : ISnapshotStore
    {
        private readonly string _worldId;
        private readonly CanonicalTick _tick;
        private readonly byte[] _payload;

        public SingleSnapshotStore(string worldId, CanonicalTick tick, Stream payload)
        {
            _worldId = worldId;
            _tick = tick;

            if (payload is null)
            {
                throw new ArgumentNullException(nameof(payload));
            }

            // In production, snapshots are stored in compressed form. To exercise
            // the same decompression path in tests, we compress the provided
            // snapshot payload once and cache the compressed bytes.
            var compressor = new SnapshotCompressor();
            using var compressed = compressor.CompressAsync(payload, CancellationToken.None)
                .GetAwaiter()
                .GetResult();

            using var ms = new MemoryStream();
            compressed.CopyTo(ms);
            _payload = ms.ToArray();
        }

        public Task SaveSnapshotAsync(
            string worldId,
            CanonicalTick tick,
            Stream compressedState,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<WorldSnapshot?> GetNearestSnapshotAsync(
            string worldId,
            CanonicalTick targetTick,
            CancellationToken cancellationToken = default)
        {
            if (!string.Equals(worldId, _worldId, StringComparison.Ordinal))
            {
                return Task.FromResult<WorldSnapshot?>(null);
            }

            if (targetTick.Value < _tick.Value)
            {
                return Task.FromResult<WorldSnapshot?>(null);
            }

            var snapshot = new WorldSnapshot
            {
                Id = $"snapshot_{_worldId}_{_tick.Value}",
                WorldId = _worldId,
                Tick = _tick,
                CreatedAt = DateTimeOffset.UtcNow,
                LastEventHash = string.Empty,
                EventCount = 0,
                CollectionHashes = new Dictionary<string, string>(),
                Type = SnapshotType.Full,
                CompressedSizeBytes = _payload.Length,
                SimWorldVersion = "test",
                CollectionSchemaVersions = new Dictionary<string, int>()
            };

            return Task.FromResult<WorldSnapshot?>(snapshot);
        }

        public Task<Stream> LoadSnapshotAsync(
            string snapshotId,
            CancellationToken cancellationToken = default)
        {
            Stream stream = new MemoryStream(_payload, writable: false);
            return Task.FromResult(stream);
        }

        public Task<IReadOnlyList<WorldSnapshot>> ListSnapshotsAsync(
            string worldId,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }
}
