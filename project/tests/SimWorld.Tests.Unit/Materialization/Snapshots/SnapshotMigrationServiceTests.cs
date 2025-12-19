using SimWorld.Events.Materialization;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Events.Materialization.Models;
using SimWorld.Events.Versioning;
using SimWorld.EventSourcing.Migration;
using SimWorld.EventSourcing.Migration.CollectionMigrators;
using SimWorld.Infrastructure.Materialization.Snapshots;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Unit.Materialization.Snapshots;

/// <summary>
/// Tests for SnapshotMigrationService.
/// </summary>
public sealed class SnapshotMigrationServiceTests
{
    [Fact]
    public async Task CheckMigrationNeededAsync_ReturnsNotNeeded_WhenUpToDate()
    {
        // Arrange
        var snapshotStore = new MockSnapshotStore();
        var reconstructor = new MockReconstructor();
        var versionProvider = new MockVersionProvider(new Dictionary<string, int>
        {
            ["species"] = 1,
            ["settlements"] = 1
        });

        var service = new SnapshotMigrationService(snapshotStore, reconstructor, versionProvider);

        var snapshot = CreateSnapshot(new Dictionary<string, int>
        {
            ["species"] = 1,
            ["settlements"] = 1
        });

        // Act
        var result = await service.CheckMigrationNeededAsync(snapshot);

        // Assert
        Assert.False(result.MigrationRequired);
        Assert.Empty(result.CollectionsToMigrate);
    }

    [Fact]
    public async Task CheckMigrationNeededAsync_ReturnsMigrationRequired_WhenOutdated()
    {
        // Arrange
        var snapshotStore = new MockSnapshotStore();
        var reconstructor = new MockReconstructor();
        var versionProvider = new MockVersionProvider(new Dictionary<string, int>
        {
            ["species"] = 2,  // Latest is v2
            ["settlements"] = 1
        });

        var service = new SnapshotMigrationService(snapshotStore, reconstructor, versionProvider);

        var snapshot = CreateSnapshot(new Dictionary<string, int>
        {
            ["species"] = 1,  // Snapshot has v1
            ["settlements"] = 1
        });

        // Act
        var result = await service.CheckMigrationNeededAsync(snapshot);

        // Assert
        Assert.True(result.MigrationRequired);
        Assert.Single(result.CollectionsToMigrate);
        Assert.Equal("species", result.CollectionsToMigrate[0].CollectionName);
        Assert.Equal(1, result.CollectionsToMigrate[0].CurrentVersion);
        Assert.Equal(2, result.CollectionsToMigrate[0].TargetVersion);
    }

    [Fact]
    public async Task CheckMigrationNeededAsync_IdentifiesMultipleCollections()
    {
        // Arrange
        var snapshotStore = new MockSnapshotStore();
        var reconstructor = new MockReconstructor();
        var versionProvider = new MockVersionProvider(new Dictionary<string, int>
        {
            ["species"] = 3,
            ["settlements"] = 2,
            ["languages"] = 2
        });

        var service = new SnapshotMigrationService(snapshotStore, reconstructor, versionProvider);

        var snapshot = CreateSnapshot(new Dictionary<string, int>
        {
            ["species"] = 1,
            ["settlements"] = 1,
            ["languages"] = 2  // This one is current
        });

        // Act
        var result = await service.CheckMigrationNeededAsync(snapshot);

        // Assert
        Assert.True(result.MigrationRequired);
        Assert.Equal(2, result.CollectionsToMigrate.Count);
        Assert.Contains(result.CollectionsToMigrate, c => c.CollectionName == "species");
        Assert.Contains(result.CollectionsToMigrate, c => c.CollectionName == "settlements");
        Assert.DoesNotContain(result.CollectionsToMigrate, c => c.CollectionName == "languages");
    }

    [Fact]
    public async Task CheckMigrationNeededAsync_DetectsMigratorAvailability()
    {
        // Arrange
        var snapshotStore = new MockSnapshotStore();
        var reconstructor = new MockReconstructor();
        var versionProvider = new MockVersionProvider(new Dictionary<string, int>
        {
            ["species"] = 2  // Latest is v2
        });

        var migrationChain = new CollectionMigrationChain();
        migrationChain.Register(new SpeciesV1ToV2Migrator());

        var service = new SnapshotMigrationService(
            snapshotStore, reconstructor, versionProvider, migrationChain);

        var snapshot = CreateSnapshot(new Dictionary<string, int>
        {
            ["species"] = 1  // Snapshot has v1
        });

        // Act
        var result = await service.CheckMigrationNeededAsync(snapshot);

        // Assert
        Assert.True(result.MigrationRequired);
        Assert.Single(result.CollectionsToMigrate);
        Assert.True(result.CollectionsToMigrate[0].MigratorAvailable);
    }

    [Fact]
    public async Task CheckMigrationNeededAsync_DetectsMissingMigrator()
    {
        // Arrange
        var snapshotStore = new MockSnapshotStore();
        var reconstructor = new MockReconstructor();
        var versionProvider = new MockVersionProvider(new Dictionary<string, int>
        {
            ["species"] = 3  // Latest is v3, but we only have v1->v2 migrator
        });

        var migrationChain = new CollectionMigrationChain();
        migrationChain.Register(new SpeciesV1ToV2Migrator());

        var service = new SnapshotMigrationService(
            snapshotStore, reconstructor, versionProvider, migrationChain);

        var snapshot = CreateSnapshot(new Dictionary<string, int>
        {
            ["species"] = 1
        });

        // Act
        var result = await service.CheckMigrationNeededAsync(snapshot);

        // Assert
        Assert.True(result.MigrationRequired);
        Assert.Single(result.CollectionsToMigrate);
        Assert.False(result.CollectionsToMigrate[0].MigratorAvailable);
    }

    [Fact]
    public async Task LoadAndMigrateAsync_RecommendRebuildFromEvents()
    {
        // Arrange
        var snapshotStore = new MockSnapshotStore();
        var reconstructor = new MockReconstructor();
        var versionProvider = new MockVersionProvider(new Dictionary<string, int>());

        var service = new SnapshotMigrationService(snapshotStore, reconstructor, versionProvider);

        // Act
        var result = await service.LoadAndMigrateAsync("snapshot_123");

        // Assert
        Assert.False(result.Success);
        Assert.True(result.ShouldRebuildFromEvents);
        Assert.NotNull(result.ErrorMessage);
    }

    [Fact]
    public async Task RebuildFromEventsAsync_CallsReconstructor()
    {
        // Arrange
        var snapshotStore = new MockSnapshotStore();
        var reconstructor = new MockReconstructor();
        var versionProvider = new MockVersionProvider(new Dictionary<string, int>(), "2.0.0");

        var service = new SnapshotMigrationService(snapshotStore, reconstructor, versionProvider);

        // Act
        var result = await service.RebuildFromEventsAsync("world_123", new CanonicalTick(1000));

        // Assert
        Assert.NotNull(result);
        Assert.Equal("world_123", result.WorldId);
        Assert.Equal(1000, result.Tick.Value);
        Assert.Equal("2.0.0", result.SimWorldVersion);
        Assert.True(reconstructor.ReconstructCalled);
    }

    [Fact]
    public void Constructor_ThrowsOnNullSnapshotStore()
    {
        // Arrange
        var reconstructor = new MockReconstructor();
        var versionProvider = new MockVersionProvider(new Dictionary<string, int>());

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            new SnapshotMigrationService(null!, reconstructor, versionProvider));
    }

    [Fact]
    public void Constructor_ThrowsOnNullReconstructor()
    {
        // Arrange
        var snapshotStore = new MockSnapshotStore();
        var versionProvider = new MockVersionProvider(new Dictionary<string, int>());

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            new SnapshotMigrationService(snapshotStore, null!, versionProvider));
    }

    [Fact]
    public void Constructor_ThrowsOnNullVersionProvider()
    {
        // Arrange
        var snapshotStore = new MockSnapshotStore();
        var reconstructor = new MockReconstructor();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            new SnapshotMigrationService(snapshotStore, reconstructor, null!));
    }

    private static WorldSnapshot CreateSnapshot(Dictionary<string, int> collectionVersions)
    {
        return new WorldSnapshot
        {
            Id = "snapshot_test",
            WorldId = "world_test",
            Tick = new CanonicalTick(100),
            CreatedAt = DateTimeOffset.UtcNow,
            LastEventHash = "abc123",
            EventCount = 50,
            CollectionHashes = new Dictionary<string, string>(),
            Type = SnapshotType.Full,
            CompressedSizeBytes = 1000,
            SimWorldVersion = "1.0.0",
            CollectionSchemaVersions = collectionVersions
        };
    }

    private sealed class MockSnapshotStore : ISnapshotStore
    {
        public Task SaveSnapshotAsync(string worldId, CanonicalTick tick, Stream compressedPayload,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<Stream> LoadSnapshotAsync(string snapshotId,
            CancellationToken cancellationToken = default) => Task.FromResult<Stream>(Stream.Null);

        public Task<WorldSnapshot?> GetNearestSnapshotAsync(string worldId, CanonicalTick targetTick,
            CancellationToken cancellationToken = default) => Task.FromResult<WorldSnapshot?>(null);

        public Task<IReadOnlyList<WorldSnapshot>> ListSnapshotsAsync(string worldId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<WorldSnapshot>>(Array.Empty<WorldSnapshot>());
    }

    private sealed class MockReconstructor : IWorldStateReconstructor
    {
        public bool ReconstructCalled { get; private set; }

        public Task<ReconstructedWorld> ReconstructAtTickAsync(
            string worldId,
            CanonicalTick targetTick,
            ReconstructionOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            ReconstructCalled = true;
            return Task.FromResult(new ReconstructedWorld
            {
                WorldId = worldId,
                Tick = targetTick,
                SnapshotSourceTick = new CanonicalTick(0),
                EventsReplayed = 100,
                ReconstructionTime = TimeSpan.FromMilliseconds(50),
                State = null!
            });
        }

        public Task<VerificationResult> VerifyStateIntegrityAsync(
            string worldId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new VerificationResult
            {
                IsValid = true,
                Errors = Array.Empty<string>()
            });
        }
    }

    private sealed class MockVersionProvider : IEventVersionProvider
    {
        private readonly Dictionary<string, int> _entityVersions;
        private readonly string _appVersion;

        public MockVersionProvider(Dictionary<string, int> entityVersions, string appVersion = "1.0.0")
        {
            _entityVersions = entityVersions;
            _appVersion = appVersion;
        }

        public int GetCurrentVersion(string eventType) => 1;

        public int GetEntityVersion(string collectionName) =>
            _entityVersions.TryGetValue(collectionName, out var v) ? v : 1;

        public string ApplicationVersion => _appVersion;
    }
}
