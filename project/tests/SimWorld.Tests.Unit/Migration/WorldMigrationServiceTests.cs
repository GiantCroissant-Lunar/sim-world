using System.Text.Json;
using SimWorld.Abstractions;
using SimWorld.Events.Versioning;
using SimWorld.EventSourcing.Migration;
using Xunit;

using IEventStore = SimWorld.Storage.IEventStore;

namespace SimWorld.Tests.Unit.Migration;

/// <summary>
/// Tests for WorldMigrationService.
/// </summary>
public class WorldMigrationServiceTests
{
    private readonly InMemoryWorldMetadataStore _metadataStore;
    private readonly EventSchemaRegistry _schemaRegistry;
    private readonly MigrationChain _migrationChain;
    private readonly TestEventStore _eventStore;
    private readonly WorldCompatibilityChecker _compatibilityChecker;
    private readonly WorldMigrationService _service;

    public WorldMigrationServiceTests()
    {
        _metadataStore = new InMemoryWorldMetadataStore();
        _schemaRegistry = new EventSchemaRegistry();
        _migrationChain = new MigrationChain();
        _eventStore = new TestEventStore();
        _compatibilityChecker = new WorldCompatibilityChecker(_schemaRegistry, currentVersion: "2.0.0");
        _service = new WorldMigrationService(
            _eventStore,
            _schemaRegistry,
            _migrationChain,
            _compatibilityChecker,
            _metadataStore,
            currentVersion: "2.0.0");
    }

    [Fact]
    public async Task PreviewMigrationAsync_ReturnsNoMigrationNeeded_WhenWorldNotFound()
    {
        var preview = await _service.PreviewMigrationAsync("nonexistent_world");

        Assert.False(preview.MigrationNeeded);
        Assert.Contains(preview.Warnings, w => w.Contains("not found"));
    }

    [Fact]
    public async Task PreviewMigrationAsync_ReturnsNoMigrationNeeded_WhenAlreadyAtLatest()
    {
        // Setup: Register schema at v1 and metadata at v1
        _schemaRegistry.Register(CreateSchemaInfo("TestEvent", 1, SchemaChangeSeverity.NonBreaking));

        await _metadataStore.SaveMetadataAsync(new WorldMetadata
        {
            WorldId = "test_world",
            CreatedWithVersion = "1.0.0",
            EventSchemaVersions = new Dictionary<string, int> { ["TestEvent"] = 1 },
            EntitySchemaVersions = new Dictionary<string, int>(),
            MigrationHistory = []
        });

        var preview = await _service.PreviewMigrationAsync("test_world");

        Assert.False(preview.MigrationNeeded);
        Assert.Empty(preview.EventTypes);
    }

    [Fact]
    public async Task PreviewMigrationAsync_ReturnsMigrationNeeded_WhenSchemaOutdated()
    {
        // Setup: Register schemas v1 and v2, but metadata is at v1
        _schemaRegistry.Register(CreateSchemaInfo("TestEvent", 1, SchemaChangeSeverity.NonBreaking));
        _schemaRegistry.Register(CreateSchemaInfo("TestEvent", 2, SchemaChangeSeverity.MigrationRequired));

        await _metadataStore.SaveMetadataAsync(new WorldMetadata
        {
            WorldId = "test_world",
            CreatedWithVersion = "1.0.0",
            EventSchemaVersions = new Dictionary<string, int> { ["TestEvent"] = 1 },
            EntitySchemaVersions = new Dictionary<string, int>(),
            MigrationHistory = []
        });

        var preview = await _service.PreviewMigrationAsync("test_world");

        Assert.True(preview.MigrationNeeded);
        Assert.Single(preview.EventTypes);
        Assert.Equal("TestEvent", preview.EventTypes[0].Name);
        Assert.Equal(1, preview.EventTypes[0].FromVersion);
        Assert.Equal(2, preview.EventTypes[0].ToVersion);
    }

    [Fact]
    public async Task MigrateAsync_ReturnsError_WhenWorldNotFound()
    {
        var result = await _service.MigrateAsync("nonexistent_world", new MigrationOptions());

        Assert.False(result.Success);
        Assert.Contains("not found", result.ErrorMessage);
    }

    [Fact]
    public async Task MigrateAsync_ReturnsSuccess_WhenNoMigrationNeeded()
    {
        _schemaRegistry.Register(CreateSchemaInfo("TestEvent", 1, SchemaChangeSeverity.NonBreaking));

        await _metadataStore.SaveMetadataAsync(new WorldMetadata
        {
            WorldId = "test_world",
            CreatedWithVersion = "1.0.0",
            EventSchemaVersions = new Dictionary<string, int> { ["TestEvent"] = 1 },
            EntitySchemaVersions = new Dictionary<string, int>(),
            MigrationHistory = []
        });

        var result = await _service.MigrateAsync("test_world", new MigrationOptions { ValidateAfterMigration = false });

        Assert.True(result.Success);
    }

    [Fact]
    public async Task MigrateAsync_UpdatesMetadata_AfterMigration()
    {
        // Setup schemas
        _schemaRegistry.Register(CreateSchemaInfo("TestEvent", 1, SchemaChangeSeverity.NonBreaking));
        _schemaRegistry.Register(CreateSchemaInfo("TestEvent", 2, SchemaChangeSeverity.MigrationRequired));

        await _metadataStore.SaveMetadataAsync(new WorldMetadata
        {
            WorldId = "test_world",
            CreatedWithVersion = "1.0.0",
            EventSchemaVersions = new Dictionary<string, int> { ["TestEvent"] = 1 },
            EntitySchemaVersions = new Dictionary<string, int>(),
            MigrationHistory = []
        });

        var result = await _service.MigrateAsync("test_world", new MigrationOptions
        {
            CreateBackup = false,
            ValidateAfterMigration = false
        });

        Assert.True(result.Success);

        // Verify metadata was updated
        var updatedMetadata = await _metadataStore.GetMetadataAsync("test_world");
        Assert.NotNull(updatedMetadata);
        Assert.Equal(2, updatedMetadata.EventSchemaVersions["TestEvent"]);
        Assert.Single(updatedMetadata.MigrationHistory);
    }

    [Fact]
    public async Task ValidateAsync_ReturnsValid_WhenHashChainIsIntact()
    {
        await _metadataStore.SaveMetadataAsync(new WorldMetadata
        {
            WorldId = "test_world",
            CreatedWithVersion = "1.0.0",
            EventSchemaVersions = new Dictionary<string, int>(),
            EntitySchemaVersions = new Dictionary<string, int>(),
            MigrationHistory = []
        });

        var result = await _service.ValidateAsync("test_world");

        Assert.True(result.IsValid);
        Assert.True(result.HashChainValid);
    }

    [Fact]
    public async Task MigrateAsync_CreatesBackup_WhenRequested()
    {
        // Setup schemas to require migration (v1 -> v2)
        _schemaRegistry.Register(CreateSchemaInfo("TestEvent", 1, SchemaChangeSeverity.NonBreaking));
        _schemaRegistry.Register(CreateSchemaInfo("TestEvent", 2, SchemaChangeSeverity.MigrationRequired));

        await _metadataStore.SaveMetadataAsync(new WorldMetadata
        {
            WorldId = "test_world",
            CreatedWithVersion = "1.0.0",
            EventSchemaVersions = new Dictionary<string, int> { ["TestEvent"] = 1 },
            EntitySchemaVersions = new Dictionary<string, int>(),
            MigrationHistory = []
        });

        var result = await _service.MigrateAsync("test_world", new MigrationOptions
        {
            CreateBackup = true,
            ValidateAfterMigration = false
        });

        Assert.True(result.Success);
        Assert.NotNull(result.BackupPath);
        Assert.Contains("sim-world-backup", result.BackupPath);

        // Clean up backup file
        if (File.Exists(result.BackupPath))
        {
            File.Delete(result.BackupPath);
        }
    }

    private static EventSchemaInfo CreateSchemaInfo(string eventType, int version, SchemaChangeSeverity severity)
    {
        return new EventSchemaInfo
        {
            EventType = eventType,
            Version = version,
            SemanticVersion = $"{version}.0.0",
            PayloadType = typeof(object),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = severity
        };
    }

    /// <summary>
    /// Test implementation of IEventStore for migration tests.
    /// </summary>
    private sealed class TestEventStore : IEventStore
    {
        private readonly List<WorldEvent> _events = [];
        private bool _chainValid = true;

        public void SetChainValid(bool valid) => _chainValid = valid;

        public void AddEvent(WorldEvent evt) => _events.Add(evt);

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
            var evt = new WorldEvent
            {
                Id = Guid.NewGuid().ToString("N"),
                WorldId = worldId,
                SchemaVersion = 1,
                Tick = tick,
                RecordedAt = DateTimeOffset.UtcNow,
                EventType = eventType,
                DomainLayer = domainLayer,
                EntityType = entityType,
                EntityId = entityId,
                PreviousHash = _events.LastOrDefault()?.Hash ?? "",
                Hash = Guid.NewGuid().ToString("N"),
                Payload = payload,
                CausalEventId = causalEventId,
                CausalChainId = causalChainId,
                Description = description,
                SignificanceScore = significanceScore
            };
            _events.Add(evt);
            return Task.FromResult(evt);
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
            var result = _events.Where(e => e.WorldId == worldId);
            if (fromTick.HasValue) result = result.Where(e => e.Tick >= fromTick.Value);
            if (toTick.HasValue) result = result.Where(e => e.Tick <= toTick.Value);
            if (domainLayer != null) result = result.Where(e => e.DomainLayer == domainLayer);
            if (entityType != null) result = result.Where(e => e.EntityType == entityType);
            if (entityId != null) result = result.Where(e => e.EntityId == entityId);
            return Task.FromResult<IReadOnlyList<WorldEvent>>(result.ToList());
        }

        public Task<WorldEvent?> GetLatestEventAsync(string worldId, string? domainLayer = null, CancellationToken cancellationToken = default)
        {
            var result = _events.Where(e => e.WorldId == worldId);
            if (domainLayer != null) result = result.Where(e => e.DomainLayer == domainLayer);
            return Task.FromResult(result.OrderByDescending(e => e.Tick).FirstOrDefault());
        }

        public Task<bool> VerifyChainAsync(string worldId, string? domainLayer = null, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_chainValid);
        }

        public Task<IReadOnlyDictionary<string, string>> GetChainHeadsAsync(string worldId, CancellationToken cancellationToken = default)
        {
            var heads = _events
                .Where(e => e.WorldId == worldId)
                .GroupBy(e => e.DomainLayer)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(e => e.Tick).First().Hash);
            return Task.FromResult<IReadOnlyDictionary<string, string>>(heads);
        }

        public Task<IReadOnlyList<SimWorld.Storage.DomainHead>> GetDomainHeadsAsync(string worldId, long canonicalTick, CancellationToken cancellationToken = default)
        {
            var heads = _events
                .Where(e => e.WorldId == worldId && e.Tick <= canonicalTick)
                .GroupBy(e => e.DomainLayer)
                .Select(g => g.OrderByDescending(e => e.Tick).First())
                .Where(e => !string.IsNullOrWhiteSpace(e.Hash))
                .Select(e => new SimWorld.Storage.DomainHead { DomainLayer = e.DomainLayer, HeadHash = e.Hash, HeadTick = e.Tick })
                .OrderBy(h => h.DomainLayer, StringComparer.Ordinal)
                .ToList();

            return Task.FromResult<IReadOnlyList<SimWorld.Storage.DomainHead>>(heads);
        }

        public Task<string> ComputeWorldHashAsync(string worldId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult("test_world_hash");
        }

        public Task<WorldEvent> CreateGenesisAsync(string worldId, ulong seed, JsonDocument parameters, CancellationToken cancellationToken = default)
        {
            return AppendAsync(worldId, "Genesis", "World", "World", worldId, parameters, 0, null, null, null, null, cancellationToken);
        }
    }
}
