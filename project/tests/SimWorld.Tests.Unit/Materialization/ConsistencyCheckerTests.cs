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
using SimWorld.Infrastructure.Materialization;
using SimWorld.Infrastructure.Materialization.Snapshots;
using SimWorld.Time;
using Xunit;
using StorageEventStore = SimWorld.Storage.IEventStore;

namespace SimWorld.Tests.Unit.Materialization;

public sealed class ConsistencyCheckerTests
{
    private sealed class FakeEventStore : StorageEventStore
    {
        public bool VerifyChainResult { get; set; } = true;

        public WorldEvent? LatestEvent { get; set; }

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
            throw new NotImplementedException();
        }

        public Task<WorldEvent?> GetLatestEventAsync(
            string worldId,
            string? domainLayer = null,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(LatestEvent);
        }

        public Task<bool> VerifyChainAsync(
            string worldId,
            string? domainLayer = null,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(VerifyChainResult);
        }

        public Task<IReadOnlyDictionary<string, string>> GetChainHeadsAsync(string worldId, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyList<SimWorld.Storage.DomainHead>> GetDomainHeadsAsync(
            string worldId,
            long canonicalTick,
            CancellationToken cancellationToken = default)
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

    private sealed class FakeSnapshotStore : ISnapshotStore
    {
        public List<WorldSnapshot> Snapshots { get; } = new();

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
            return Task.FromResult<IReadOnlyList<WorldSnapshot>>(Snapshots.AsReadOnly());
        }
    }

    private sealed class FakeSnapshotService : SnapshotService
    {
        private readonly Dictionary<string, VerificationResult> _resultsById;

        public FakeSnapshotService(Dictionary<string, VerificationResult> resultsById, IWorldStateReconstructor reconstructor)
            : base(
                snapshotStore: new FakeSnapshotStore(),
                compressor: new SnapshotCompressor(),
                collectionHasher: new CollectionHasher(),
                reconstructor: reconstructor,
                collectionsToHash: new[] { "regions" })
        {
            _resultsById = resultsById;
        }

        public override Task<VerificationResult> VerifySnapshotAsync(
            WorldSnapshot snapshot,
            CancellationToken cancellationToken = default)
        {
            if (_resultsById.TryGetValue(snapshot.Id, out var result))
            {
                return Task.FromResult(result);
            }

            return Task.FromResult(new VerificationResult { IsValid = true, Errors = Array.Empty<string>() });
        }
    }

    private sealed class FakeStateVerifier : IStateVerifier
    {
        public VerificationResult ReplayResult { get; set; } = new VerificationResult
        {
            IsValid = true,
            Errors = Array.Empty<string>()
        };

        public Task<string> ComputeCollectionHashAsync(
            string worldId,
            string collection,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<VerificationResult> VerifyReplayConsistencyAsync(
            string worldId,
            CanonicalTick tick,
            Dictionary<string, string> expectedHashes,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(ReplayResult);
        }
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

    [Fact]
    public async Task CheckAsync_AddsError_WhenEventChainInvalid()
    {
        var worldId = "world_chain_invalid";

        var eventStore = new FakeEventStore
        {
            VerifyChainResult = false
        };

        var snapshotStore = new FakeSnapshotStore();
        var state = new FakeWorldStateReader(CanonicalTick.FromLong(0), new Dictionary<string, List<object>>());
        var reconstructor = new FakeReconstructor(state);
        var snapshotService = new FakeSnapshotService(new Dictionary<string, VerificationResult>(), reconstructor);
        var stateVerifier = new FakeStateVerifier();

        var checker = new ConsistencyChecker(eventStore, snapshotStore, snapshotService, stateVerifier, reconstructor);

        var report = await checker.CheckAsync(worldId);

        Assert.False(report.IsConsistent);
        Assert.Contains(report.Errors, e => e.Code == "EventChain.Invalid");
    }

    [Fact]
    public async Task CheckAsync_ReportsSnapshotErrors_WhenVerificationFails()
    {
        var worldId = "world_snapshot_errors";

        var eventStore = new FakeEventStore
        {
            VerifyChainResult = true
        };

        var snapshotStore = new FakeSnapshotStore();

        var snapshot = new WorldSnapshot
        {
            Id = "snapshot_world_snapshot_errors_10",
            WorldId = worldId,
            Tick = CanonicalTick.FromLong(10),
            CreatedAt = DateTimeOffset.UtcNow,
            LastEventHash = string.Empty,
            EventCount = 0,
            CollectionHashes = new Dictionary<string, string>(),
            Type = SnapshotType.Full,
            CompressedSizeBytes = 0,
            SimWorldVersion = "test",
            CollectionSchemaVersions = new Dictionary<string, int>()
        };

        snapshotStore.Snapshots.Add(snapshot);

        var verificationResult = new VerificationResult
        {
            IsValid = false,
            Errors = new[] { "regions hash mismatch" }
        };

        var snapshotResults = new Dictionary<string, VerificationResult>
        {
            [snapshot.Id] = verificationResult
        };

        var state = new FakeWorldStateReader(CanonicalTick.FromLong(0), new Dictionary<string, List<object>>());
        var reconstructor = new FakeReconstructor(state);
        var snapshotService = new FakeSnapshotService(snapshotResults, reconstructor);
        var stateVerifier = new FakeStateVerifier();

        var checker = new ConsistencyChecker(eventStore, snapshotStore, snapshotService, stateVerifier, reconstructor);

        var report = await checker.CheckAsync(worldId);

        Assert.Contains(report.Errors, e => e.Code == "Snapshot.HashMismatch");
    }

    [Fact]
    public async Task CheckAsync_ReportsReplayErrors_WhenStateVerifierFails()
    {
        var worldId = "world_replay_errors";

        var eventStore = new FakeEventStore
        {
            VerifyChainResult = true
        };

        var snapshotStore = new FakeSnapshotStore();

        var snapshot = new WorldSnapshot
        {
            Id = "snapshot_world_replay_errors_20",
            WorldId = worldId,
            Tick = CanonicalTick.FromLong(20),
            CreatedAt = DateTimeOffset.UtcNow,
            LastEventHash = string.Empty,
            EventCount = 0,
            CollectionHashes = new Dictionary<string, string>
            {
                ["regions"] = new string('a', 64)
            },
            Type = SnapshotType.Full,
            CompressedSizeBytes = 0,
            SimWorldVersion = "test",
            CollectionSchemaVersions = new Dictionary<string, int>()
        };

        snapshotStore.Snapshots.Add(snapshot);

        var state = new FakeWorldStateReader(CanonicalTick.FromLong(20), new Dictionary<string, List<object>>());
        var reconstructor = new FakeReconstructor(state);
        var snapshotService = new FakeSnapshotService(new Dictionary<string, VerificationResult>(), reconstructor);

        var stateVerifier = new FakeStateVerifier
        {
            ReplayResult = new VerificationResult
            {
                IsValid = false,
                Errors = new[] { "regions hash mismatch at tick 20" }
            }
        };

        var checker = new ConsistencyChecker(eventStore, snapshotStore, snapshotService, stateVerifier, reconstructor);

        var report = await checker.CheckAsync(worldId);

        Assert.False(report.IsConsistent);
        Assert.Contains(report.Errors, e => e.Code == "Replay.HashMismatch");
    }

    private sealed class TestSettlement
    {
        public string Id { get; set; } = string.Empty;
        public string RegionId { get; set; } = string.Empty;
        public string? CultureId { get; set; }
        public string? LanguageId { get; set; }
    }

    private sealed class TestRegion
    {
        public string Id { get; set; } = string.Empty;
        public string? ParentId { get; set; }
        public int Level { get; set; }
    }

    private sealed class TestCulture
    {
        public string Id { get; set; } = string.Empty;
        public string? PrimaryLanguageId { get; set; }
    }

    private sealed class TestLanguage
    {
        public string Id { get; set; } = string.Empty;
        public string? CultureId { get; set; }
    }

    [Fact]
    public async Task CheckAsync_ReportsMissingRegionReferences_ForSettlements()
    {
        var worldId = "world_missing_region";

        var latestEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = 100,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "Test",
            DomainLayer = "World",
            EntityType = "World",
            EntityId = worldId,
            Payload = JsonDocument.Parse("{}"),
            PreviousHash = null,
            Hash = "hash_100",
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };

        var eventStore = new FakeEventStore
        {
            VerifyChainResult = true,
            LatestEvent = latestEvent
        };

        var snapshotStore = new FakeSnapshotStore();

        var collections = new Dictionary<string, List<object>>
        {
            {
                "regions",
                new List<object>
                {
                    new TestRegion { Id = "region-1" }
                }
            },
            {
                "settlements",
                new List<object>
                {
                    new TestSettlement { Id = "sett-1", RegionId = "region-missing" }
                }
            }
        };

        var state = new FakeWorldStateReader(CanonicalTick.FromLong(100), collections);
        var reconstructor = new FakeReconstructor(state);
        var snapshotService = new FakeSnapshotService(new Dictionary<string, VerificationResult>(), reconstructor);
        var stateVerifier = new FakeStateVerifier();

        var checker = new ConsistencyChecker(eventStore, snapshotStore, snapshotService, stateVerifier, reconstructor);

        var report = await checker.CheckAsync(worldId);

        Assert.Contains(report.Errors, e => e.Code == "EntityReference.MissingRegion");
    }

    [Fact]
    public async Task CheckAsync_ReportsRegionHierarchyCycles()
    {
        var worldId = "world_region_cycle";

        var latestEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = 100,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "Test",
            DomainLayer = "World",
            EntityType = "World",
            EntityId = worldId,
            Payload = JsonDocument.Parse("{}"),
            PreviousHash = null,
            Hash = "hash_100",
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };

        var eventStore = new FakeEventStore
        {
            VerifyChainResult = true,
            LatestEvent = latestEvent
        };

        var snapshotStore = new FakeSnapshotStore();

        var collections = new Dictionary<string, List<object>>
        {
            {
                "regions",
                new List<object>
                {
                    new TestRegion { Id = "r1", ParentId = "r3", Level = 0 },
                    new TestRegion { Id = "r2", ParentId = "r1", Level = 1 },
                    new TestRegion { Id = "r3", ParentId = "r2", Level = 2 }
                }
            },
            {
                "settlements",
                new List<object>()
            }
        };

        var state = new FakeWorldStateReader(CanonicalTick.FromLong(100), collections);
        var reconstructor = new FakeReconstructor(state);
        var snapshotService = new FakeSnapshotService(new Dictionary<string, VerificationResult>(), reconstructor);
        var stateVerifier = new FakeStateVerifier();

        var checker = new ConsistencyChecker(eventStore, snapshotStore, snapshotService, stateVerifier, reconstructor);

        var report = await checker.CheckAsync(worldId);

        Assert.Contains(report.Errors, e => e.Code == "RegionHierarchy.Cycle");
    }

    [Fact]
    public async Task CheckAsync_ReportsMissingRegionParents()
    {
        var worldId = "world_region_missing_parent";

        var latestEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = 100,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "Test",
            DomainLayer = "World",
            EntityType = "World",
            EntityId = worldId,
            Payload = JsonDocument.Parse("{}"),
            PreviousHash = null,
            Hash = "hash_100",
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };

        var eventStore = new FakeEventStore
        {
            VerifyChainResult = true,
            LatestEvent = latestEvent
        };

        var snapshotStore = new FakeSnapshotStore();

        var collections = new Dictionary<string, List<object>>
        {
            {
                "regions",
                new List<object>
                {
                    new TestRegion { Id = "child", ParentId = "missing-parent", Level = 1 }
                }
            },
            {
                "settlements",
                new List<object>()
            }
        };

        var state = new FakeWorldStateReader(CanonicalTick.FromLong(100), collections);
        var reconstructor = new FakeReconstructor(state);
        var snapshotService = new FakeSnapshotService(new Dictionary<string, VerificationResult>(), reconstructor);
        var stateVerifier = new FakeStateVerifier();

        var checker = new ConsistencyChecker(eventStore, snapshotStore, snapshotService, stateVerifier, reconstructor);

        var report = await checker.CheckAsync(worldId);

        Assert.Contains(report.Errors, e => e.Code == "RegionHierarchy.MissingParent");
    }

    [Fact]
    public async Task CheckAsync_ReportsMissingCultureReferences_ForSettlements()
    {
        var worldId = "world_missing_culture";

        var latestEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = 100,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "Test",
            DomainLayer = "World",
            EntityType = "World",
            EntityId = worldId,
            Payload = JsonDocument.Parse("{}"),
            PreviousHash = null,
            Hash = "hash_100",
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };

        var eventStore = new FakeEventStore
        {
            VerifyChainResult = true,
            LatestEvent = latestEvent
        };

        var snapshotStore = new FakeSnapshotStore();

        var collections = new Dictionary<string, List<object>>
        {
            {
                "regions",
                new List<object>
                {
                    new TestRegion { Id = "region-1", Level = 0 }
                }
            },
            {
                "cultures",
                new List<object>
                {
                    new TestCulture { Id = "culture-1", PrimaryLanguageId = null }
                }
            },
            {
                "languages",
                new List<object>()
            },
            {
                "settlements",
                new List<object>
                {
                    new TestSettlement { Id = "sett-1", RegionId = "region-1", CultureId = "missing-culture" }
                }
            }
        };

        var state = new FakeWorldStateReader(CanonicalTick.FromLong(100), collections);
        var reconstructor = new FakeReconstructor(state);
        var snapshotService = new FakeSnapshotService(new Dictionary<string, VerificationResult>(), reconstructor);
        var stateVerifier = new FakeStateVerifier();

        var checker = new ConsistencyChecker(eventStore, snapshotStore, snapshotService, stateVerifier, reconstructor);

        var report = await checker.CheckAsync(worldId);

        Assert.Contains(report.Errors, e => e.Code == "EntityReference.MissingCulture");
    }

    [Fact]
    public async Task CheckAsync_ReportsMissingLanguageReferences_ForSettlements()
    {
        var worldId = "world_missing_language";

        var latestEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = 100,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "Test",
            DomainLayer = "World",
            EntityType = "World",
            EntityId = worldId,
            Payload = JsonDocument.Parse("{}"),
            PreviousHash = null,
            Hash = "hash_100",
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };

        var eventStore = new FakeEventStore
        {
            VerifyChainResult = true,
            LatestEvent = latestEvent
        };

        var snapshotStore = new FakeSnapshotStore();

        var collections = new Dictionary<string, List<object>>
        {
            {
                "regions",
                new List<object>
                {
                    new TestRegion { Id = "region-1", Level = 0 }
                }
            },
            {
                "cultures",
                new List<object>
                {
                    new TestCulture { Id = "culture-1", PrimaryLanguageId = null }
                }
            },
            {
                "languages",
                new List<object>
                {
                    new TestLanguage { Id = "lang-1", CultureId = "culture-1" }
                }
            },
            {
                "settlements",
                new List<object>
                {
                    new TestSettlement
                    {
                        Id = "sett-1",
                        RegionId = "region-1",
                        CultureId = "culture-1",
                        LanguageId = "missing-language"
                    }
                }
            }
        };

        var state = new FakeWorldStateReader(CanonicalTick.FromLong(100), collections);
        var reconstructor = new FakeReconstructor(state);
        var snapshotService = new FakeSnapshotService(new Dictionary<string, VerificationResult>(), reconstructor);
        var stateVerifier = new FakeStateVerifier();

        var checker = new ConsistencyChecker(eventStore, snapshotStore, snapshotService, stateVerifier, reconstructor);

        var report = await checker.CheckAsync(worldId);

        Assert.Contains(report.Errors, e => e.Code == "EntityReference.MissingLanguage");
    }

    [Fact]
    public async Task CheckAsync_ReportsMissingPrimaryLanguage_ForCultures()
    {
        var worldId = "world_missing_primary_language";

        var latestEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = 100,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "Test",
            DomainLayer = "World",
            EntityType = "World",
            EntityId = worldId,
            Payload = JsonDocument.Parse("{}"),
            PreviousHash = null,
            Hash = "hash_100",
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };

        var eventStore = new FakeEventStore
        {
            VerifyChainResult = true,
            LatestEvent = latestEvent
        };

        var snapshotStore = new FakeSnapshotStore();

        var collections = new Dictionary<string, List<object>>
        {
            {
                "languages",
                new List<object>()
            },
            {
                "cultures",
                new List<object>
                {
                    new TestCulture { Id = "culture-1", PrimaryLanguageId = "missing-language" }
                }
            },
            {
                "regions",
                new List<object>()
            },
            {
                "settlements",
                new List<object>()
            }
        };

        var state = new FakeWorldStateReader(CanonicalTick.FromLong(100), collections);
        var reconstructor = new FakeReconstructor(state);
        var snapshotService = new FakeSnapshotService(new Dictionary<string, VerificationResult>(), reconstructor);
        var stateVerifier = new FakeStateVerifier();

        var checker = new ConsistencyChecker(eventStore, snapshotStore, snapshotService, stateVerifier, reconstructor);

        var report = await checker.CheckAsync(worldId);

        Assert.Contains(report.Errors, e => e.Code == "EntityReference.MissingLanguage");
    }

    [Fact]
    public async Task CheckAsync_ReportsMissingCulture_ForLanguages()
    {
        var worldId = "world_missing_culture_for_language";

        var latestEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = 100,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "Test",
            DomainLayer = "World",
            EntityType = "World",
            EntityId = worldId,
            Payload = JsonDocument.Parse("{}"),
            PreviousHash = null,
            Hash = "hash_100",
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };

        var eventStore = new FakeEventStore
        {
            VerifyChainResult = true,
            LatestEvent = latestEvent
        };

        var snapshotStore = new FakeSnapshotStore();

        var collections = new Dictionary<string, List<object>>
        {
            {
                "languages",
                new List<object>
                {
                    new TestLanguage { Id = "lang-1", CultureId = "missing-culture" }
                }
            },
            {
                "cultures",
                new List<object>()
            },
            {
                "regions",
                new List<object>()
            },
            {
                "settlements",
                new List<object>()
            }
        };

        var state = new FakeWorldStateReader(CanonicalTick.FromLong(100), collections);
        var reconstructor = new FakeReconstructor(state);
        var snapshotService = new FakeSnapshotService(new Dictionary<string, VerificationResult>(), reconstructor);
        var stateVerifier = new FakeStateVerifier();

        var checker = new ConsistencyChecker(eventStore, snapshotStore, snapshotService, stateVerifier, reconstructor);

        var report = await checker.CheckAsync(worldId);

        Assert.Contains(report.Errors, e => e.Code == "EntityReference.MissingCulture");
    }
}
