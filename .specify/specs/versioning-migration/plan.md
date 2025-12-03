# Technical Plan: Versioning & Migration Strategy

**Feature**: Versioning & Migration Strategy
**RFC**: RFC-011
**Created**: 2025-12-02

---

## 1. Technical Approach

### 1.1 Architecture Overview

The versioning and migration system is a **cross-cutting concern** that affects all event-sourced operations. It follows a **read-time migration** pattern where events remain immutable in the hash chain, but are transformed to the latest schema when read by projectors.

```
┌─────────────────────────────────────────────────────────────┐
│                      EVENT HASH CHAIN                        │
│  [v1 Event] → [v1 Event] → [v2 Event] → [v1 Event]         │
│      ↓            ↓             ↓             ↓              │
│  IMMUTABLE - NEVER MODIFIED - RFC-002 GUARANTEE             │
└─────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────┐
│                    MIGRATION LAYER                           │
│  - EventSchemaRegistry (schema metadata)                    │
│  - MigrationChain (v1→v2→v3 composition)                    │
│  - IEventMigrator implementations                           │
└─────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────┐
│                     PROJECTORS                               │
│  Always receive events in LATEST schema                     │
│  No version-handling code in business logic                 │
└─────────────────────────────────────────────────────────────┘
```

### 1.2 Key Components

| Component                 | Responsibility                                    | Location                                      |
| ------------------------- | ------------------------------------------------- | --------------------------------------------- |
| **EventSchemaRegistry**   | Central registry of all schema versions           | `contracts/SimWorld.Abstractions/Versioning/` |
| **IEventMigrator**        | Interface for payload migration                   | `contracts/SimWorld.Abstractions/Versioning/` |
| **MigrationChain**        | Orchestrates multi-version migrations             | `plugins/SimWorld.Core/Versioning/`           |
| **MigrationChainBuilder** | Discovers and registers migrators via reflection  | `plugins/SimWorld.Core/Versioning/`           |
| **WorldMetadata**         | Tracks world creation version and schema versions | `contracts/SimWorld.Abstractions/`            |
| **CompatibilityChecker**  | Determines if world can be loaded                 | `plugins/SimWorld.Core/WorldLoading/`         |
| **SnapshotMigrator**      | Upgrades old snapshot collections                 | `plugins/SimWorld.Core/Snapshots/`            |
| **MigrationTestBase**     | Base class for migration unit tests               | `tests/SimWorld.Tests.Unit/Versioning/`       |

### 1.3 Technology Choices

**JSON Document Migration**:

- Use `System.Text.Json.JsonDocument` for schema-agnostic payload handling
- Migrators operate on JSON, not strongly-typed DTOs (flexibility)
- Roundtrip: JSON → Migrate → JSON → Deserialize to DTO

**Migrator Discovery**:

- Reflection-based assembly scanning at startup
- All `IEventMigrator` implementations auto-register
- No manual registration needed

**Schema Versioning**:

- Integer versions (1, 2, 3...) in events for simplicity
- Semantic versions ("2.1.0") in registry for documentation
- Mapping: `int Version` ↔ `string SemanticVersion` in registry

**Migration Chain**:

- Dictionary lookup: `(EventType, FromVersion, ToVersion) → IEventMigrator`
- Sequential composition: v1→v2 + v2→v3 = v1→v3
- Validates completeness at startup (no missing migrators)

---

## 2. Implementation Phases

### Phase 1: Core Versioning Infrastructure (Complexity: Medium)

**Goal**: Establish schema registry and versioning contracts

**Tasks**:

1. Add `SchemaVersion` field to `WorldEvent` record
2. Add `SchemaVersion` field to base entity types
3. Create `EventSchemaRegistry` class
4. Create `EventSchemaInfo` record
5. Create `SchemaChangeSeverity` enum
6. Create versioned JSON schema files structure
7. Update `WorldEvent` serialization to include schema version

**Deliverables**:

- `SchemaVersion` integrated into event model
- Schema registry with initial entries
- Documentation on versioning conventions

---

### Phase 2: Event Migration System (Complexity: High)

**Goal**: Implement migration chain and first migrators

**Tasks**:

1. Create `IEventMigrator` interface
2. Create `MigrationChain` class
3. Create `MigrationChainBuilder` for auto-discovery
4. Create `MigrationException` for error handling
5. Implement first migrator (e.g., `SpeciationV1ToV2Migrator`)
6. Add migration invocation to projector base class
7. Register migration chain in DI

**Deliverables**:

- Working migration chain with auto-discovery
- At least one real migrator implementation
- Projectors automatically migrate events before processing

---

### Phase 3: World Compatibility System (Complexity: Medium)

**Goal**: Track world metadata and check compatibility on load

**Tasks**:

1. Create `WorldMetadata` record
2. Create `MigrationRecord` record
3. Create `Compatibility` enum
4. Create `CompatibilityChecker` class
5. Update `WorldLoader` to check compatibility
6. Store world metadata in ArangoDB (`world_metadata` collection)
7. Update world creation to initialize metadata

**Deliverables**:

- World metadata tracked in database
- Compatibility check runs on world load
- Clear error messages for incompatible worlds

---

### Phase 4: Snapshot Migration (Complexity: High)

**Goal**: Migrate old snapshots or rebuild from events

**Tasks**:

1. Add `CollectionSchemaVersions` to `WorldSnapshot` record
2. Create `SnapshotMigrator` class
3. Implement in-place snapshot migration
4. Implement rebuild-from-events fallback
5. Add snapshot version tracking to snapshot creation
6. Integrate snapshot migration into `WorldLoader`
7. Add logging and error reporting

**Deliverables**:

- Snapshot migration with fallback strategy
- Snapshot versioning tracked in metadata
- Fast loading for migrated snapshots

---

### Phase 5: CLI Commands (Complexity: Medium)

**Goal**: Provide CLI for migration management

**Tasks**:

1. Implement `schema list` command
2. Implement `schema show` command
3. Implement `schema validate` command
4. Implement `schema generate-migrator` command
5. Implement `check-compatibility` command
6. Implement `migrate` command with `--dry-run`
7. Implement `validate` command for post-migration checks

**Deliverables**:

- Complete CLI for schema and migration operations
- Dry-run mode for safe preview
- Validation commands for confidence

---

### Phase 6: Testing Framework (Complexity: Medium)

**Goal**: Comprehensive testing for migration correctness

**Tasks**:

1. Create `MigrationTestBase` abstract class
2. Implement unit tests for all migrators
3. Create roundtrip integration tests (v1 → load → verify)
4. Create multi-version compatibility test suite
5. Add migration performance benchmarks
6. Add hash chain integrity verification tests
7. Document testing best practices

**Deliverables**:

- Test framework for migration validation
- 100% migrator test coverage
- CI pipeline runs migration tests automatically

---

## 3. Data Models

### 3.1 Event Models (Contracts)

**WorldEvent** (Extended):

```csharp
// File: contracts/SimWorld.Abstractions/WorldEvent.cs

public sealed record WorldEvent
{
    // Existing fields...
    public required CanonicalTick Tick { get; init; }
    public required string EventType { get; init; }
    public required JsonDocument Payload { get; init; }
    public required string Hash { get; init; }
    public required string PreviousHash { get; init; }

    /// <summary>
    /// Schema version of this event payload.
    /// Used for read-time migration to latest schema.
    /// </summary>
    public required int SchemaVersion { get; init; }
}
```

### 3.2 Schema Versioning Models (Contracts)

**EventSchemaInfo**:

```csharp
// File: contracts/SimWorld.Abstractions/Versioning/EventSchemaInfo.cs

namespace SimWorld.Abstractions.Versioning;

/// <summary>
/// Metadata about a specific event schema version.
/// </summary>
public sealed record EventSchemaInfo
{
    public required string EventType { get; init; }
    public required int Version { get; init; }
    public required string SemanticVersion { get; init; }  // "2.1.0"
    public required Type PayloadType { get; init; }
    public required DateTimeOffset ReleasedAt { get; init; }
    public required SchemaChangeSeverity Severity { get; init; }
    public string? DeprecationMessage { get; init; }
    public int? SuccessorVersion { get; init; }
}

/// <summary>
/// Severity of schema changes for compatibility assessment.
/// </summary>
public enum SchemaChangeSeverity
{
    /// <summary>Additive change only (new optional fields). No migration needed.</summary>
    NonBreaking,

    /// <summary>Migration recommended but old schema still works.</summary>
    MigrationRecommended,

    /// <summary>Migration required - old schema cannot be processed.</summary>
    MigrationRequired
}
```

**IEventMigrator**:

```csharp
// File: contracts/SimWorld.Abstractions/Versioning/IEventMigrator.cs

namespace SimWorld.Abstractions.Versioning;

/// <summary>
/// Migrates event payloads from one version to another.
/// </summary>
public interface IEventMigrator
{
    /// <summary>Event type this migrator handles.</summary>
    string EventType { get; }

    /// <summary>Source version (migrate FROM).</summary>
    int FromVersion { get; }

    /// <summary>Target version (migrate TO).</summary>
    int ToVersion { get; }

    /// <summary>
    /// Migrate the payload. Returns new JSON document.
    /// Must be deterministic and idempotent.
    /// </summary>
    JsonDocument Migrate(JsonDocument oldPayload);
}
```

### 3.3 World Metadata Models (Contracts)

**WorldMetadata**:

```csharp
// File: contracts/SimWorld.Abstractions/WorldMetadata.cs

namespace SimWorld.Abstractions;

/// <summary>
/// Metadata about a world, including versioning and migration history.
/// Stored in ArangoDB 'world_metadata' collection.
/// </summary>
public sealed record WorldMetadata
{
    public required string WorldId { get; init; }

    /// <summary>Sim-World version that created this world (e.g., "1.2.0").</summary>
    public required string CreatedWithVersion { get; init; }

    /// <summary>EventType → SchemaVersion used in this world.</summary>
    public required Dictionary<string, int> EventSchemaVersions { get; init; }

    /// <summary>CollectionName → SchemaVersion for materialized views.</summary>
    public required Dictionary<string, int> EntitySchemaVersions { get; init; }

    /// <summary>History of migrations applied to this world.</summary>
    public required List<MigrationRecord> MigrationHistory { get; init; }

    /// <summary>When this world was created.</summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>Last time this world was loaded/migrated.</summary>
    public required DateTimeOffset LastAccessedAt { get; init; }
}

public sealed record MigrationRecord
{
    public required DateTimeOffset MigratedAt { get; init; }
    public required string FromVersion { get; init; }
    public required string ToVersion { get; init; }
    public required List<string> MigratedEventTypes { get; init; }
    public required int EventsMigrated { get; init; }
}
```

**WorldRebaseRecord**:

```csharp
// File: contracts/SimWorld.Abstractions/Versioning/WorldRebaseRecord.cs

namespace SimWorld.Abstractions.Versioning;

/// <summary>
/// Records a world rebase operation (last resort migration).
/// Stored in 'world_rebase_history' collection.
/// </summary>
public sealed record WorldRebaseRecord
{
    public required string OldWorldId { get; init; }
    public required string NewWorldId { get; init; }
    public required string OldGenesisHash { get; init; }
    public required string NewGenesisHash { get; init; }
    public required DateTimeOffset RebasedAt { get; init; }
    public required string Reason { get; init; }
    public required string RebasedByVersion { get; init; }
}
```

### 3.4 Snapshot Models (Extended)

**WorldSnapshot** (Extended):

```csharp
// File: contracts/SimWorld.Abstractions/WorldSnapshot.cs

public sealed record WorldSnapshot
{
    // Existing fields...
    public required string WorldId { get; init; }
    public required CanonicalTick Tick { get; init; }

    /// <summary>Sim-World version that created this snapshot.</summary>
    public required string SimWorldVersion { get; init; }

    /// <summary>Schema versions for each collection in this snapshot.</summary>
    public required Dictionary<string, int> CollectionSchemaVersions { get; init; }
}
```

---

## 4. Integration Points

### 4.1 Event Store Integration

**IEventStore** (Existing):

```csharp
// Events are read WITH their original schema version
public interface IEventStore
{
    Task<IAsyncEnumerable<WorldEvent>> ReadEventsAsync(
        string worldId,
        CanonicalTick fromTick,
        CanonicalTick? toTick = null,
        CancellationToken ct = default);
}
```

**MigrationChain Usage**:

```csharp
// In projector or replay engine:
await foreach (var evt in eventStore.ReadEventsAsync(worldId, fromTick, ct))
{
    // Migrate to latest schema before processing
    var migratedPayload = _migrationChain.MigrateToLatest(
        evt.EventType,
        evt.SchemaVersion,
        evt.Payload,
        _registry);

    // Now process with latest schema
    await projector.ApplyAsync(evt with { Payload = migratedPayload }, ctx, ct);
}
```

### 4.2 Projector Integration

**Base Projector Pattern**:

```csharp
// File: plugins/SimWorld.Projectors/ProjectorBase.cs

public abstract class ProjectorBase : IEventProjector
{
    protected readonly MigrationChain _migrationChain;
    protected readonly EventSchemaRegistry _registry;

    public async Task ApplyAsync(WorldEvent evt, IProjectionContext ctx, CancellationToken ct)
    {
        // Automatic migration before delegation to concrete projector
        var migratedPayload = _migrationChain.MigrateToLatest(
            evt.EventType,
            evt.SchemaVersion,
            evt.Payload,
            _registry);

        var migratedEvent = evt with { Payload = migratedPayload };

        // Delegate to subclass with migrated event
        await ApplyMigratedEventAsync(migratedEvent, ctx, ct);
    }

    protected abstract Task ApplyMigratedEventAsync(
        WorldEvent evt,
        IProjectionContext ctx,
        CancellationToken ct);
}
```

### 4.3 World Loader Integration

**WorldLoader** (Extended):

```csharp
// File: plugins/SimWorld.Core/WorldLoading/WorldLoader.cs

public class WorldLoader
{
    private readonly CompatibilityChecker _compatibilityChecker;
    private readonly SnapshotMigrator _snapshotMigrator;

    public async Task<ReconstructedWorld> LoadAsync(
        string worldId,
        CancellationToken ct)
    {
        // 1. Load world metadata
        var metadata = await _metadataStore.GetAsync(worldId, ct);

        // 2. Check compatibility
        var compatibility = _compatibilityChecker.Check(metadata);

        if (compatibility == Compatibility.Incompatible)
        {
            throw new WorldIncompatibleException(
                $"World {worldId} requires Sim-World version {metadata.CreatedWithVersion} or newer");
        }

        // 3. Load snapshot (with migration if needed)
        var snapshot = await LoadSnapshotWithMigrationAsync(worldId, metadata, ct);

        // 4. Replay events (automatically migrated by projectors)
        return await ReplayFromSnapshotAsync(snapshot, ct);
    }

    private async Task<WorldSnapshot?> LoadSnapshotWithMigrationAsync(
        string worldId,
        WorldMetadata metadata,
        CancellationToken ct)
    {
        var snapshot = await _snapshotStore.GetLatestAsync(worldId, ct);

        if (snapshot == null)
            return null;

        // Try migrate, fallback to rebuild if fails
        try
        {
            return await _snapshotMigrator.MigrateAsync(snapshot, ct);
        }
        catch (MigrationException ex)
        {
            _logger.LogWarning(ex, "Snapshot migration failed, ignoring snapshot");
            return null;  // Rebuild from events
        }
    }
}
```

### 4.4 Dependency Injection Integration

**Service Registration**:

```csharp
// File: plugins/SimWorld.Core/ServiceCollectionExtensions.cs

public static IServiceCollection AddVersioningSupport(this IServiceCollection services)
{
    // Registry
    services.AddSingleton<EventSchemaRegistry>(sp =>
    {
        var registry = new EventSchemaRegistry();
        // Load from registry.json or assembly attributes
        var loader = new SchemaRegistryLoader();
        loader.LoadInto(registry);
        return registry;
    });

    // Migration chain (auto-discovers migrators)
    services.AddSingleton<MigrationChain>(sp =>
    {
        var builder = new MigrationChainBuilder();
        var assemblies = new[]
        {
            typeof(SpeciationV1ToV2Migrator).Assembly,
            // ... other assemblies with migrators
        };
        return builder.Build(assemblies);
    });

    // Compatibility checker
    services.AddSingleton<CompatibilityChecker>();

    // Snapshot migrator
    services.AddScoped<SnapshotMigrator>();

    return services;
}
```

---

## 5. Testing Strategy

### 5.1 Unit Tests

**Migrator Unit Tests**:

```csharp
// File: tests/SimWorld.Tests.Unit/Versioning/SpeciationV1ToV2MigratorTests.cs

public class SpeciationV1ToV2MigratorTests
{
    private readonly SpeciationV1ToV2Migrator _migrator = new();

    [Fact]
    public void Migrate_PreservesRequiredFields()
    {
        var v1Payload = CreateV1Payload();

        var v2Payload = _migrator.Migrate(v1Payload);

        Assert.Equal("parent-species-123", v2Payload.RootElement.GetProperty("parentSpeciesId").GetString());
    }

    [Fact]
    public void Migrate_TransformsNestedStructure()
    {
        var v1Payload = CreateV1Payload();

        var v2Payload = _migrator.Migrate(v1Payload);

        // V2 has nested genomeDiff object
        var genomeDiff = v2Payload.RootElement.GetProperty("genomeDiff");
        Assert.True(genomeDiff.TryGetProperty("changedGenes", out _));
    }

    private JsonDocument CreateV1Payload() => JsonDocument.Parse("""
        {
            "parentSpeciesId": "parent-species-123",
            "childSpeciesId": "child-species-456",
            "changedGenes": ["gene1", "gene2"],
            "oldValues": [10, 20],
            "newValues": [15, 25]
        }
        """);
}
```

**MigrationChain Tests**:

```csharp
// File: tests/SimWorld.Tests.Unit/Versioning/MigrationChainTests.cs

public class MigrationChainTests
{
    [Fact]
    public void MigrateToLatest_ChainsMultipleVersions()
    {
        var chain = new MigrationChain();
        chain.Register(new V1ToV2Migrator());
        chain.Register(new V2ToV3Migrator());

        var v1Payload = CreateV1Payload();
        var registry = CreateRegistry(latestVersion: 3);

        var v3Payload = chain.MigrateToLatest("Speciation", 1, v1Payload, registry);

        Assert.Equal(3, GetVersion(v3Payload));
    }

    [Fact]
    public void MigrateToLatest_ThrowsIfMigratorMissing()
    {
        var chain = new MigrationChain();
        // Missing V1→V2 migrator

        var v1Payload = CreateV1Payload();
        var registry = CreateRegistry(latestVersion: 2);

        Assert.Throws<MigrationException>(() =>
            chain.MigrateToLatest("Speciation", 1, v1Payload, registry));
    }
}
```

### 5.2 Integration Tests

**Roundtrip Tests**:

```csharp
// File: tests/SimWorld.Tests.Integration/Versioning/RoundtripTests.cs

public class RoundtripTests : IAsyncLifetime
{
    private readonly WorldFixture _fixture = new();

    [Fact]
    public async Task LoadWorld_WithV1Events_MigratesAndLoadsCorrectly()
    {
        // Arrange: Create world with v1 events
        var worldId = await CreateWorldWithV1EventsAsync();

        // Act: Load with current version (should auto-migrate)
        var world = await _worldLoader.LoadAsync(worldId, CancellationToken.None);

        // Assert: State is correct
        Assert.NotNull(world);
        var species = world.Species.First(s => s.Id == "species-123");
        Assert.Equal(1000, species.Population);

        // Verify can continue evolving
        await _simulator.AdvanceTickAsync(world, CanonicalTick.FromTick(1000), CancellationToken.None);
    }

    private async Task<string> CreateWorldWithV1EventsAsync()
    {
        var worldId = Guid.NewGuid().ToString();

        // Manually create v1 events (simulate old version)
        var genesisEvent = new WorldEvent
        {
            WorldId = worldId,
            Tick = CanonicalTick.Genesis,
            EventType = "WorldInitialized",
            SchemaVersion = 1,  // OLD VERSION
            Payload = CreateV1WorldInitializedPayload(),
            // ... other fields
        };

        await _eventStore.AppendAsync(genesisEvent, CancellationToken.None);

        return worldId;
    }
}
```

**Compatibility Tests**:

```csharp
// File: tests/SimWorld.Tests.Integration/Versioning/CompatibilityTests.cs

public class CompatibilityTests
{
    [Theory]
    [InlineData("1.0.0", Compatibility.MigrationRequired)]
    [InlineData("2.0.0", Compatibility.FullyCompatible)]
    [InlineData("3.0.0", Compatibility.Incompatible)]
    public void CheckCompatibility_ReturnsExpectedResult(
        string createdWithVersion,
        Compatibility expected)
    {
        var metadata = CreateMetadata(createdWithVersion);

        var result = _checker.Check(metadata);

        Assert.Equal(expected, result);
    }
}
```

### 5.3 Hash Chain Integrity Tests

**Verify Immutability**:

```csharp
// File: tests/SimWorld.Tests.Unit/Versioning/ImmutabilityTests.cs

public class ImmutabilityTests
{
    [Fact]
    public async Task Migration_DoesNotModifyHashChain()
    {
        // Arrange: Create world, capture hashes
        var worldId = await CreateWorldAsync();
        var originalHashes = await GetAllHashesAsync(worldId);

        // Act: Load world (triggers migration)
        await _worldLoader.LoadAsync(worldId, CancellationToken.None);

        // Assert: Hashes unchanged
        var afterHashes = await GetAllHashesAsync(worldId);
        Assert.Equal(originalHashes, afterHashes);
    }

    private async Task<List<string>> GetAllHashesAsync(string worldId)
    {
        var events = await _eventStore.ReadEventsAsync(worldId, CanonicalTick.Genesis).ToListAsync();
        return events.Select(e => e.Hash).ToList();
    }
}
```

---

## 6. Performance Considerations

### 6.1 Caching Strategy

**Cache migrated payloads during projection**:

```csharp
public class CachingMigrationChain : MigrationChain
{
    private readonly LRUCache<string, JsonDocument> _cache = new(capacity: 10_000);

    public override JsonDocument MigrateToLatest(
        string eventType,
        int fromVersion,
        JsonDocument payload,
        EventSchemaRegistry registry)
    {
        var key = ComputeCacheKey(eventType, fromVersion, payload);

        if (_cache.TryGet(key, out var cached))
            return cached;

        var migrated = base.MigrateToLatest(eventType, fromVersion, payload, registry);
        _cache.Add(key, migrated);

        return migrated;
    }
}
```

### 6.2 Batch Migration

**Pre-migrate worlds for production**:

```bash
# CLI command for batch migration
sim-world migrate --world world001 --to 2.0.0

# Internally:
# 1. Read all events
# 2. Migrate payloads
# 3. Store migrated payloads in new collection: world_events_v2
# 4. Update world metadata
# 5. Fast path: read from world_events_v2 for future loads
```

### 6.3 Snapshot Optimization

**Prioritize snapshot migration over event replay**:

```csharp
// Fast path: migrate snapshot (seconds)
// Slow path: rebuild from events (minutes/hours)

if (snapshot != null && CanMigrate(snapshot))
{
    return await MigrateSnapshotAsync(snapshot, ct);  // Fast
}
else
{
    return await RebuildFromEventsAsync(worldId, ct);  // Slow
}
```

---

## 7. File Structure

```
project/
├── contracts/
│   └── SimWorld.Abstractions/
│       ├── WorldEvent.cs (extended with SchemaVersion)
│       ├── WorldMetadata.cs (new)
│       ├── WorldSnapshot.cs (extended)
│       └── Versioning/
│           ├── IEventMigrator.cs
│           ├── EventSchemaInfo.cs
│           ├── SchemaChangeSeverity.cs
│           └── WorldRebaseRecord.cs
│
├── plugins/
│   └── SimWorld.Core/
│       ├── Versioning/
│       │   ├── EventSchemaRegistry.cs
│       │   ├── MigrationChain.cs
│       │   ├── MigrationChainBuilder.cs
│       │   ├── MigrationException.cs
│       │   └── Migrators/
│       │       ├── SpeciationV1ToV2Migrator.cs
│       │       └── ExtinctionV1ToV2Migrator.cs
│       ├── WorldLoading/
│       │   ├── WorldLoader.cs (extended)
│       │   ├── CompatibilityChecker.cs
│       │   └── Compatibility.cs
│       └── Snapshots/
│           └── SnapshotMigrator.cs
│
├── schemas/
│   ├── events/
│   │   ├── speciation.v1.schema.json
│   │   ├── speciation.v2.schema.json
│   │   ├── extinction.v1.schema.json
│   │   └── extinction.v2.schema.json
│   ├── entities/
│   │   ├── species.v1.schema.json
│   │   └── species.v2.schema.json
│   └── registry.json (schema version metadata)
│
└── tests/
    ├── SimWorld.Tests.Unit/
    │   └── Versioning/
    │       ├── MigrationTestBase.cs
    │       ├── SpeciationV1ToV2MigratorTests.cs
    │       ├── MigrationChainTests.cs
    │       ├── CompatibilityCheckerTests.cs
    │       └── ImmutabilityTests.cs
    │
    └── SimWorld.Tests.Integration/
        └── Versioning/
            ├── RoundtripTests.cs
            ├── CompatibilityTests.cs
            └── SnapshotMigrationTests.cs
```

---

## 8. Migration Best Practices

### 8.1 Migrator Implementation Guidelines

**DO**:

- Make migrators deterministic (same input → same output)
- Make migrators idempotent (safe to run multiple times)
- Validate input and output schemas
- Handle missing optional fields gracefully
- Add comprehensive unit tests

**DON'T**:

- Mutate the input `JsonDocument`
- Depend on external state (database, files, etc.)
- Throw generic exceptions (use `MigrationException`)
- Make assumptions about field presence without checking

### 8.2 Schema Evolution Guidelines

**Minor Version (1.0 → 1.1)**:

- Add optional fields only
- No migrator needed
- Old code ignores new fields (forward compatible)
- New code uses defaults for missing fields (backward compatible)

**Major Version (1.x → 2.0)**:

- Breaking changes allowed
- Migrator REQUIRED
- Update all projectors to handle new schema
- Document upgrade path in CHANGELOG

### 8.3 Testing Checklist

Before deploying a new schema version:

- [ ] Unit tests for migrator
- [ ] Roundtrip test (old → load → verify)
- [ ] Hash chain integrity verified
- [ ] Performance benchmarked
- [ ] Compatibility matrix tested (all version combinations)
- [ ] Documentation updated (upgrade guide)

---

## 9. Dependencies and Risks

### Dependencies

- **RFC-002**: Hash chain must remain immutable
- **RFC-009**: Snapshot versioning must be coordinated
- **Event Store**: Must preserve `SchemaVersion` field
- **Projectors**: Must integrate migration chain

### Risks

| Risk                             | Mitigation                                    |
| -------------------------------- | --------------------------------------------- |
| Migrator bugs corrupt state      | Roundtrip tests, fallback to rebuild          |
| Performance degradation          | Caching, batch pre-migration                  |
| Complex migration chains break   | Startup validation, CI tests all combinations |
| Schema registry becomes unwieldy | Automated registration, deprecation process   |
| Missing migrator breaks world    | Fail fast with clear error                    |

---

## 10. Rollout Plan

### Phase 1 (Week 1-2): Foundation

- Implement core versioning infrastructure
- Add `SchemaVersion` to events and entities
- Create schema registry

### Phase 2 (Week 3-4): Migration

- Implement migration chain and first migrators
- Integrate with projectors
- Add unit tests

### Phase 3 (Week 5-6): World Compatibility

- Implement world metadata and compatibility checks
- Update world loader
- Add integration tests

### Phase 4 (Week 7-8): Snapshots & CLI

- Implement snapshot migration
- Add CLI commands
- Performance testing

### Phase 5 (Week 9): Testing & Documentation

- Comprehensive test coverage
- Migration guides
- Performance benchmarks
- Code review and refinement

### Phase 6 (Week 10): Deployment

- Deploy first real schema migration (e.g., Species v1 → v2)
- Monitor production
- Iterate based on feedback

---

## 11. Success Metrics

- **Compatibility**: 100% of v1 worlds load in v2
- **Performance**: Migration overhead < 5% of load time
- **Reliability**: Zero hash chain corruptions
- **Test Coverage**: 100% of migrators tested
- **Developer Experience**: New schema version deployed in < 1 day

---

## 12. Open Questions

1. **How do we version the migration system itself?**

   - Proposal: MigrationChain v1, v2, etc. with meta-migrations

2. **Should we pre-migrate popular worlds in production?**

   - Proposal: Batch migration during off-peak hours

3. **How do we deprecate old schema versions?**

   - Proposal: After N releases, remove migrators for ancient versions

4. **What if a migrator is too complex for JSON transformation?**
   - Proposal: Special "rebuild-only" flag forces event replay

---

## 13. Next Steps

After plan approval:

1. Create tasks.md with actionable breakdown (use `/speckit.tasks`)
2. Set up initial file structure
3. Begin Phase 1 implementation
4. Iterate based on feedback
