# RFC-011: Versioning & Migration Strategy

## Status: Draft

## Author: (Planning Document)

## Created: 2024-12-01

## Depends On: RFC-001, RFC-002, RFC-009

---

## 1. Overview

As Sim-World evolves, event schemas, entity structures, and rules will change. This RFC defines:

1. **Schema Versioning** - How event and entity schemas are versioned
2. **Event Migration** - Upgrading old events to new schemas
3. **World Save Compatibility** - Loading worlds created with older versions
4. **Breaking Change Handling** - Graceful degradation and upgrade paths
5. **Projector Compatibility** - Ensuring projectors handle all schema versions

The hash-chain architecture (RFC-002) means events are **immutable** — we cannot modify them. Migration happens at **read time**, not write time.

---

## 2. Versioning Philosophy

### 2.1 Core Principles

1. **Events are immutable** - Once written, events never change
2. **Schema version is in the event** - Each event carries its schema version
3. **Readers must handle all versions** - Projectors/queries upgrade at read time
4. **Backward compatible when possible** - New fields are optional; old fields preserved
5. **Forward compatible with limits** - Old readers ignore unknown fields

### 2.2 Semantic Versioning for Schemas

```
MAJOR.MINOR.PATCH

MAJOR: Breaking changes (field removed, type changed, meaning changed)
MINOR: Backward-compatible additions (new optional field, new event type)
PATCH: Clarifications, documentation, no structural change
```

Example progression:

```
1.0.0  - Initial release
1.1.0  - Added optional "cause" field to SpeciesExtinction
1.2.0  - Added new event type "Bottleneck"
2.0.0  - Changed Population from int to long (breaking)
2.1.0  - Added FossilRecord to Species schema
```

---

## 3. Event Schema Versioning

### 3.1 Schema Version in Event

Every `WorldEvent` carries its schema version:

```csharp
public sealed record WorldEvent
{
    /// <summary>
    /// Schema version of this event. Used for migration.
    /// Format: integer (1, 2, 3, ...) for simplicity.
    /// Maps to semantic version via EventSchemaRegistry.
    /// </summary>
    public required int SchemaVersion { get; init; }

    // ... other fields
}
```

### 3.2 Event Schema Registry

```csharp
/// <summary>
/// Registry of all event schema versions and their mappings.
/// </summary>
public class EventSchemaRegistry
{
    private readonly Dictionary<string, EventSchemaInfo> _schemas = new();

    public void Register(EventSchemaInfo schema)
    {
        var key = $"{schema.EventType}:{schema.Version}";
        _schemas[key] = schema;
    }

    public EventSchemaInfo? GetSchema(string eventType, int version)
    {
        var key = $"{eventType}:{version}";
        return _schemas.TryGetValue(key, out var schema) ? schema : null;
    }

    public int GetLatestVersion(string eventType)
    {
        return _schemas
            .Where(kv => kv.Value.EventType == eventType)
            .Max(kv => kv.Value.Version);
    }
}

public record EventSchemaInfo
{
    public required string EventType { get; init; }
    public required int Version { get; init; }
    public required string SemanticVersion { get; init; }  // "2.1.0"
    public required Type PayloadType { get; init; }
    public required DateTimeOffset ReleasedAt { get; init; }

    /// <summary>
    /// Structured severity indicator for compatibility checks.
    /// </summary>
    public required SchemaChangeSeverity Severity { get; init; }

    public string? DeprecationMessage { get; init; }
    public int? SuccessorVersion { get; init; }
}

public enum SchemaChangeSeverity
{
    /// <summary>Additive change only (new optional fields). No migration needed.</summary>
    NonBreaking,

    /// <summary>Migration recommended for best experience but old schema still works.</summary>
    MigrationRecommended,

    /// <summary>Migration required - old schema cannot be processed without upgrade.</summary>
    MigrationRequired
}
```

### 3.3 JSON Schema Files

Each event type has versioned JSON schemas:

```
schemas/
├── events/
│   ├── speciation.v1.schema.json
│   ├── speciation.v2.schema.json
│   ├── extinction.v1.schema.json
│   ├── extinction.v2.schema.json
│   ├── external_heightfield_imported.v1.schema.json
│   ├── terrain_source_changed.v1.schema.json
│   ├── terrain_keyframe_registered.v1.schema.json
│   └── terrain_keyframe_applied.v1.schema.json
├── entities/
│   ├── species.v1.schema.json
│   ├── species.v2.schema.json
│   ├── settlement.v1.schema.json
│   ├── terrain_keyframe.v1.schema.json
│   ├── terrain_timeline.v1.schema.json
│   └── terrain_anchoring_config.v1.schema.json
└── registry.json  # Maps versions to files
```

New geology-related events such as `ExternalHeightfieldImported` and `TerrainSourceChanged` (see RFC-005 §2.3) are versioned and migrated using the same mechanism, ensuring older worlds remain compatible as external terrain import evolves.

Temporal terrain keyframe events (`TerrainKeyframeRegistered`, `TerrainKeyframeApplied`) and related entity schemas are introduced in RFC-015 and follow the same versioning pattern.

---

## 4. Event Migration

### 4.1 Migration Interface

```csharp
/// <summary>
/// Migrates event payloads from one version to another.
/// </summary>
public interface IEventMigrator
{
    /// <summary>
    /// The event type this migrator handles.
    /// </summary>
    string EventType { get; }

    /// <summary>
    /// Source version (migrate FROM this version).
    /// </summary>
    int FromVersion { get; }

    /// <summary>
    /// Target version (migrate TO this version).
    /// </summary>
    int ToVersion { get; }

    /// <summary>
    /// Migrate the payload. Returns new JSON document.
    /// </summary>
    JsonDocument Migrate(JsonDocument oldPayload);
}
```

### 4.2 Example Migrator

```csharp
/// <summary>
/// Migrates Speciation events from v1 to v2.
/// Change: genomeDiff moved from flat fields to nested object.
/// </summary>
public class SpeciationV1ToV2Migrator : IEventMigrator
{
    public string EventType => "Speciation";
    public int FromVersion => 1;
    public int ToVersion => 2;

    public JsonDocument Migrate(JsonDocument oldPayload)
    {
        var root = oldPayload.RootElement;

        // V1 had flat fields: changedGenes, oldValues, newValues
        // V2 has nested: genomeDiff: { changedGenes, oldValues, newValues }

        var migrated = new
        {
            parentSpeciesId = root.GetProperty("parentSpeciesId").GetString(),
            childSpeciesId = root.GetProperty("childSpeciesId").GetString(),
            mechanism = root.GetProperty("mechanism").GetString(),
            mutationSummary = root.GetProperty("mutationSummary").GetString(),

            // New nested structure
            genomeDiff = new
            {
                changedGenes = root.GetProperty("changedGenes"),
                oldValues = root.GetProperty("oldValues"),
                newValues = root.GetProperty("newValues")
            },

            environmentalPressure = root.TryGetProperty("environmentalPressure", out var ep)
                ? ep.GetString()
                : null
        };

        return JsonDocument.Parse(JsonSerializer.Serialize(migrated));
    }
}
```

### 4.3 Migration Chain

For multi-version jumps, chain migrations:

```csharp
public class MigrationChain
{
    private readonly Dictionary<(string, int, int), IEventMigrator> _migrators = new();

    /// <summary>
    /// Migrate payload from any version to latest.
    /// </summary>
    public JsonDocument MigrateToLatest(
        string eventType,
        int fromVersion,
        JsonDocument payload,
        EventSchemaRegistry registry)
    {
        int latestVersion = registry.GetLatestVersion(eventType);

        if (fromVersion == latestVersion)
            return payload;

        var current = payload;
        int currentVersion = fromVersion;

        while (currentVersion < latestVersion)
        {
            var nextVersion = currentVersion + 1;
            var key = (eventType, currentVersion, nextVersion);

            if (!_migrators.TryGetValue(key, out var migrator))
                throw new MigrationException(
                    $"No migrator for {eventType} v{currentVersion} → v{nextVersion}");

            current = migrator.Migrate(current);
            currentVersion = nextVersion;
        }

        return current;
    }
}
```

---

## 5. Entity Schema Versioning

### 5.1 Entity Version Tracking

Materialized entities also have schema versions:

```csharp
public record Species
{
    /// <summary>
    /// Schema version of this entity structure.
    /// </summary>
    public required int SchemaVersion { get; init; }

    public required string Id { get; init; }
    public required string Name { get; init; }
    // ... other fields
}
```

### 5.2 Projector Version Awareness

Projectors must handle events of any version:

```csharp
public class SpeciesProjector : IEventProjector
{
    private readonly MigrationChain _migrationChain;
    private readonly EventSchemaRegistry _registry;

    public async Task ApplyAsync(WorldEvent evt, IProjectionContext ctx, CancellationToken ct)
    {
        // Migrate payload to latest if needed
        var migratedPayload = _migrationChain.MigrateToLatest(
            evt.EventType,
            evt.SchemaVersion,
            evt.Payload,
            _registry);

        // Now handle with latest schema
        switch (evt.EventType)
        {
            case "Speciation":
                await HandleSpeciationAsync(evt, migratedPayload, ctx, ct);
                break;
            // ...
        }
    }
}
```

---

## 6. World Save Compatibility

### 6.1 World Metadata

Each world stores its creation version:

```csharp
public record WorldMetadata
{
    public required string WorldId { get; init; }

    /// <summary>
    /// Sim-World version that created this world.
    /// </summary>
    public required string CreatedWithVersion { get; init; }  // "1.2.0"

    /// <summary>
    /// Event schema versions: EventType → version.
    /// Tracks which payload schemas were used for each event type.
    /// </summary>
    public required Dictionary<string, int> EventSchemaVersions { get; init; }

    /// <summary>
    /// Entity schema versions: CollectionName → version.
    /// Tracks which entity schemas are used in materialized views.
    /// </summary>
    public required Dictionary<string, int> EntitySchemaVersions { get; init; }

    /// <summary>
    /// Migration history.
    /// </summary>
    public required List<MigrationRecord> MigrationHistory { get; init; }
}

public record MigrationRecord
{
    public required DateTimeOffset MigratedAt { get; init; }
    public required string FromVersion { get; init; }
    public required string ToVersion { get; init; }
    public required List<string> MigratedEventTypes { get; init; }
    public required int EventsMigrated { get; init; }
}
```

### 6.2 World Loading Flow

```csharp
public class WorldLoader
{
    public async Task<WorldDefinition> LoadAsync(string worldId, CancellationToken ct)
    {
        // 1. Load metadata
        var metadata = await _metadataStore.GetAsync(worldId, ct);

        // 2. Check compatibility
        var compatibility = CheckCompatibility(metadata);

        switch (compatibility)
        {
            case Compatibility.FullyCompatible:
                // Load directly
                return await LoadDirectAsync(worldId, ct);

            case Compatibility.MigrationRequired:
                // Migrate events/entities as they're read
                return await LoadWithMigrationAsync(worldId, metadata, ct);

            case Compatibility.Incompatible:
                throw new WorldIncompatibleException(
                    $"World {worldId} requires Sim-World version {metadata.CreatedWithVersion} or newer");
        }
    }

    private Compatibility CheckCompatibility(WorldMetadata metadata)
    {
        var currentVersion = Assembly.GetExecutingAssembly().GetName().Version;
        var createdWith = Version.Parse(metadata.CreatedWithVersion);
        var result = Compatibility.FullyCompatible;

        // Check schema severity for each event type
        foreach (var (eventType, version) in metadata.EventSchemaVersions)
        {
            var latestVersion = _registry.GetLatestVersion(eventType);
            if (version >= latestVersion)
                continue;

            // Check all versions between current and latest for severity
            for (int v = version + 1; v <= latestVersion; v++)
            {
                var schema = _registry.GetSchema(eventType, v);
                if (schema?.Severity == SchemaChangeSeverity.MigrationRequired)
                    return Compatibility.MigrationRequired;
                if (schema?.Severity == SchemaChangeSeverity.MigrationRecommended)
                    result = Compatibility.MigrationRequired;
            }
        }

        return result;
    }
}

public enum Compatibility
{
    FullyCompatible,
    MigrationRequired,
    Incompatible
}
```

---

## 7. Hash Chain Immutability Policy

### 7.1 Core Principle

**Events are NEVER modified after being appended to the hash chain.**

This is the foundational guarantee of RFC-002. Migration happens at **read-time**, not write-time:

```
STORED EVENT (v1 schema)  →  MIGRATOR  →  LATEST SCHEMA (v2)  →  PROJECTOR
         ↑                                                           ↓
    Never modified                                          Materialized View
```

### 7.2 Offline World Rewrite (Non-Standard)

In rare cases (e.g., major 3.0.0 schema overhaul), you may need to rewrite an entire world:

1. **This creates a NEW world** - the old chain is archived, not modified
2. **All hashes are recomputed** from genesis with new schema
3. **The old `WorldId` is retired** - new world gets `{oldId}_v2` or similar
4. **Migration record documents the rebase**

```csharp
public record WorldRebaseRecord
{
    public required string OldWorldId { get; init; }
    public required string NewWorldId { get; init; }
    public required string OldGenesisHash { get; init; }
    public required string NewGenesisHash { get; init; }
    public required DateTimeOffset RebasedAt { get; init; }
    public required string Reason { get; init; }
}
```

> **Policy**: World rebase is a last resort. Prefer read-time migration for all but the most extreme schema changes.

---

## 8. Breaking Change Handling

### 7.1 Breaking Change Categories

| Category              | Example                     | Handling                   |
| --------------------- | --------------------------- | -------------------------- |
| **Field Removed**     | `OldField` dropped          | Migrator ignores old field |
| **Field Renamed**     | `Pop` → `Population`        | Migrator maps old to new   |
| **Type Changed**      | `int` → `long`              | Migrator converts          |
| **Semantic Change**   | "temperature" now in Kelvin | Migrator converts value    |
| **Event Removed**     | `LegacyEvent` deprecated    | Map to successor event     |
| **Structure Changed** | Flat → Nested               | Migrator restructures      |

### 7.2 Deprecation Process

```csharp
/// <summary>
/// Marks a schema element as deprecated.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Class)]
public class DeprecatedInVersionAttribute : Attribute
{
    public string Version { get; }
    public string? Replacement { get; }
    public string? MigrationNotes { get; }

    public DeprecatedInVersionAttribute(
        string version,
        string? replacement = null,
        string? notes = null)
    {
        Version = version;
        Replacement = replacement;
        MigrationNotes = notes;
    }
}

// Usage:
public record SpeciesV1Payload
{
    [DeprecatedInVersion("2.0.0",
        Replacement = "GenomeDiff.ChangedGenes",
        MigrationNotes = "Nested under genomeDiff object")]
    public List<string>? ChangedGenes { get; init; }
}
```

### 7.3 Upgrade Paths

Document clear upgrade paths:

````markdown
## Upgrading from 1.x to 2.x

### Breaking Changes

1. **Species.Population**: Changed from `int` to `long`

   - Automatic: Values are widened during migration
   - No action required

2. **Speciation event genomeDiff**: Restructured to nested object

   - Automatic: Migrator handles restructuring
   - Old queries using `payload.changedGenes` must use `payload.genomeDiff.changedGenes`

3. **ExtinctionEvent.Reason**: Renamed to `Cause`
   - Automatic: Field renamed during migration
   - Update queries that filter by `Reason`

### Migration Command

```bash
sim-world migrate --world world001 --from 1.5.0 --to 2.0.0
```
````

````

---

## 9. Migration Chain Composition

### 9.1 Migrator Discovery

Migrators are discovered at startup via assembly scanning:

```csharp
public class MigrationChainBuilder
{
    public MigrationChain Build(Assembly[] assemblies)
    {
        var chain = new MigrationChain();

        foreach (var assembly in assemblies)
        {
            var migratorTypes = assembly.GetTypes()
                .Where(t => typeof(IEventMigrator).IsAssignableFrom(t) && !t.IsAbstract);

            foreach (var type in migratorTypes)
            {
                var migrator = (IEventMigrator)Activator.CreateInstance(type)!;
                chain.Register(migrator);
            }
        }

        return chain;
    }
}
````

### 9.2 Usage Contexts

| Context           | Description                                                               |
| ----------------- | ------------------------------------------------------------------------- |
| **On-the-fly**    | Projectors migrate payloads as events are processed                       |
| **CLI batch**     | `sim-world migrate` migrates all events to latest view for faster queries |
| **Snapshot load** | Snapshot migrator upgrades old collection schemas                         |

### 9.3 DI Registration

```csharp
services.AddSingleton<MigrationChain>(sp =>
{
    var builder = new MigrationChainBuilder();
    return builder.Build(new[]
    {
        typeof(SpeciationV1ToV2Migrator).Assembly,
        typeof(ExtinctionV1ToV2Migrator).Assembly
    });
});
```

---

## 10. Snapshot Migration

### 8.1 Snapshot Version

Snapshots include their schema versions:

```csharp
public record WorldSnapshot
{
    // ... existing fields ...

    /// <summary>
    /// Sim-World version that created this snapshot.
    /// </summary>
    public required string SimWorldVersion { get; init; }

    /// <summary>
    /// Schema versions for each collection in the snapshot.
    /// </summary>
    public required Dictionary<string, int> CollectionSchemaVersions { get; init; }
}
```

### 10.2 Snapshot Migration Strategy

Snapshots are **derived**, not authoritative (per RFC-009). Two upgrade paths:

| Strategy                | When to Use                                            | Pros                     | Cons                        |
| ----------------------- | ------------------------------------------------------ | ------------------------ | --------------------------- |
| **Migrate in-place**    | Small schema changes, well-tested migrators            | Fast, preserves snapshot | Migrator bugs corrupt state |
| **Rebuild from events** | Large changes, complex migrations, uncertain migrators | Always correct           | Slow for large worlds       |

```csharp
public async Task<ReconstructedWorld> LoadWithFallbackAsync(
    string worldId,
    CanonicalTick targetTick,
    CancellationToken ct)
{
    var snapshot = await _snapshotStore.GetNearestSnapshotAsync(worldId, targetTick, ct);

    if (snapshot != null)
    {
        try
        {
            // Try migrate snapshot
            var migrated = await _snapshotMigrator.LoadAndMigrateAsync(snapshot.Id, ct);
            return await ReplayFromSnapshotAsync(migrated, targetTick, ct);
        }
        catch (MigrationException ex)
        {
            _logger.LogWarning(ex, "Snapshot migration failed, falling back to full rebuild");
        }
    }

    // Fallback: ignore snapshot, rebuild from events
    return await RebuildFromGenesisAsync(worldId, targetTick, ct);
}
```

### 10.3 Snapshot Upgrade (Detail)

When loading an old snapshot:

```csharp
public class SnapshotMigrator
{
    public async Task<SnapshotLoadResult> LoadAndMigrateAsync(
        string snapshotId,
        CancellationToken ct)
    {
        var snapshot = await _store.LoadSnapshotAsync(snapshotId, ct);

        // Check if migration needed
        var migrations = new List<CollectionMigration>();

        foreach (var (collection, version) in snapshot.CollectionSchemaVersions)
        {
            var latestVersion = _registry.GetLatestEntityVersion(collection);

            if (version < latestVersion)
            {
                migrations.Add(new CollectionMigration
                {
                    Collection = collection,
                    FromVersion = version,
                    ToVersion = latestVersion
                });
            }
        }

        if (migrations.Count == 0)
            return new SnapshotLoadResult { Snapshot = snapshot, MigrationRequired = false };

        // Migrate each collection
        var migratedData = await MigrateCollectionsAsync(snapshot, migrations, ct);

        return new SnapshotLoadResult
        {
            Snapshot = snapshot,
            MigrationRequired = true,
            MigratedData = migratedData,
            Migrations = migrations
        };
    }
}
```

---

## 9. Testing Migration

### 9.1 Migration Test Framework

```csharp
public abstract class MigrationTestBase
{
    protected abstract IEventMigrator CreateMigrator();

    [Fact]
    public void Migrate_PreservesRequiredFields()
    {
        var migrator = CreateMigrator();
        var oldPayload = CreateV1Payload();

        var newPayload = migrator.Migrate(oldPayload);

        // Required fields must be present
        Assert.True(newPayload.RootElement.TryGetProperty("id", out _));
    }

    [Fact]
    public void Migrate_TransformsFieldsCorrectly()
    {
        var migrator = CreateMigrator();
        var oldPayload = CreateV1Payload();

        var newPayload = migrator.Migrate(oldPayload);

        // Verify transformation
        var genomeDiff = newPayload.RootElement.GetProperty("genomeDiff");
        Assert.True(genomeDiff.TryGetProperty("changedGenes", out _));
    }

    protected abstract JsonDocument CreateV1Payload();
}
```

### 9.2 Roundtrip Testing

```csharp
[Fact]
public async Task FullRoundtrip_OldEventsStillWork()
{
    // Create world with v1 events
    var worldId = await CreateWorldWithV1EventsAsync();

    // Load with current version (should auto-migrate)
    var world = await _loader.LoadAsync(worldId, CancellationToken.None);

    // Verify state is correct
    Assert.NotNull(world);
    Assert.Equal(expectedPopulation, world.Settlements.First().Population);

    // Verify can continue evolving
    await _simulator.AdvanceTickAsync(world, 1000, CancellationToken.None);
}
```

---

## 10. CLI Commands

### 10.1 Migration Commands

```bash
# Check world compatibility
sim-world check-compatibility --world world001

# Preview migration (dry run)
sim-world migrate --world world001 --dry-run

# Execute migration
sim-world migrate --world world001 --from 1.5.0 --to 2.0.0

# Migrate all worlds
sim-world migrate-all --to 2.0.0

# Validate migrated world
sim-world validate --world world001
```

### 10.2 Schema Commands

```bash
# List all schema versions
sim-world schema list

# Show schema for event type
sim-world schema show --event Speciation --version 2

# Generate migration stub
sim-world schema generate-migrator --event Speciation --from 1 --to 2

# Validate schema files
sim-world schema validate
```

---

## 11. Summary

RFC-011 establishes:

1. **Schema Versioning** - `SchemaVersion` field in events and entities
2. **Migration Chain** - Step-by-step upgrades via migrators
3. **World Compatibility** - Metadata tracking, compatibility checks
4. **Breaking Change Process** - Deprecation, documentation, upgrade paths
5. **Snapshot Migration** - Upgrade old snapshots on load
6. **Testing** - Migration tests, roundtrip verification

This ensures Sim-World can evolve without breaking existing worlds, maintaining the integrity of the hash-chain while adapting to new features.

---

## Appendix A: Related RFCs

| RFC     | Relationship                           |
| ------- | -------------------------------------- |
| RFC-001 | Base architecture, SchemaVersion field |
| RFC-002 | Event immutability constraint          |
| RFC-009 | Snapshot versioning                    |

## Appendix B: Version History Template

```markdown
## Changelog

### 2.0.0 (Breaking)

- Changed Species.Population from int to long
- Restructured Speciation.genomeDiff to nested object
- Renamed Extinction.Reason to Extinction.Cause

### 1.2.0

- Added Bottleneck event type
- Added FossilRecord to Species entity

### 1.1.0

- Added optional Cause field to Extinction event
- Added PopulationShift event type

### 1.0.0

- Initial release
```
