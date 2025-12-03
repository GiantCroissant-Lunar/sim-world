# Implementation Plan: World State Materialization & Snapshots

**Based on Spec**: [spec.md](./spec.md)
**RFC Reference**: [RFC-009](../../../docs/rfcs/009-world-state-materialization.md)
**Author**: AI Agent
**Created**: 2025-12-02
**Last Updated**: 2025-12-02

---

## 1. Technical Approach

### 1.1 Architecture Overview

The materialization system follows a **projection pipeline** pattern:

```
Events (append-only)          Projectors              Materialized Views
┌──────────────────┐                                 ┌──────────────────┐
│ WorldEvent       │         ┌─────────────────┐     │ ArangoDB         │
│ stream from      │────────►│ ProjectionEngine│────►│ Collections      │
│ event store      │         └─────────────────┘     │ (current state)  │
└──────────────────┘                │                └──────────────────┘
                                    │
                                    ▼
                           ┌─────────────────┐
                           │ SnapshotStore   │
                           │ (periodic)      │
                           └─────────────────┘
```

**Key Design Decisions**:

1. **Projectors are domain-specific**: Each domain layer has its own projector(s)
2. **Layer-ordered execution**: Projectors run in RFC-010 causality order
3. **Checkpointing**: Each projector tracks its progress independently
4. **Compression**: Brotli for snapshot storage
5. **Verification**: Hash-based integrity checks

### 1.2 Key Components

#### Component 1: Projector Contracts

- **Location**: `project/contracts/SimWorld.Core.Events/Materialization/`
- **Responsibility**: Define interfaces for projectors and projection context
- **Type**: Contract (interfaces only, no dependencies)

#### Component 2: Projection Engine

- **Location**: `project/plugins/SimWorld.Infrastructure.Materialization/`
- **Responsibility**: Orchestrate projector execution, manage checkpoints, handle batching
- **Type**: Plugin (implementation)

#### Component 3: Domain Projectors

- **Location**: `project/plugins/SimWorld.[Domain].Evolution/Projectors/`
- **Responsibility**: Transform domain-specific events into materialized state
- **Type**: Plugin (per-domain implementations)

#### Component 4: Snapshot Store

- **Location**: `project/plugins/SimWorld.Infrastructure.Materialization/Snapshots/`
- **Responsibility**: Create, compress, store, load, verify snapshots
- **Type**: Plugin (implementation)

#### Component 5: State Reconstructor

- **Location**: `project/plugins/SimWorld.Infrastructure.Materialization/Reconstruction/`
- **Responsibility**: Time travel - load snapshot, replay events to target tick
- **Type**: Plugin (implementation)

#### Component 6: State Verifier

- **Location**: `project/plugins/SimWorld.Infrastructure.Materialization/Verification/`
- **Responsibility**: Compute and verify collection hashes, run consistency checks
- **Type**: Plugin (implementation)

### 1.3 Technology Choices

| Choice               | Technology            | Rationale                                     |
| -------------------- | --------------------- | --------------------------------------------- |
| Materialized Storage | ArangoDB              | Already used for graph; consistent tech stack |
| Snapshot Compression | Brotli                | High compression ratio, good speed            |
| Snapshot Format      | JSON (compressed)     | Human-debuggable, schema-versioned            |
| Checkpointing        | ArangoDB collection   | Transactional with state updates              |
| Hashing              | SHA-256               | Consistent with event hash chain              |
| Async Streams        | `IAsyncEnumerable<T>` | Memory-efficient event iteration              |

---

## 2. Implementation Phases

### Phase 1: Core Contracts (Complexity: Simple)

**Goal**: Define all interfaces for materialization system

**Steps**:

1. Create `IEventProjector` interface
2. Create `IProjectionContext` interface
3. Create `ISnapshotStore` interface
4. Create `IWorldStateReconstructor` interface
5. Create `IStateVerifier` interface
6. Define snapshot and checkpoint records
7. Create JSON schemas for snapshot metadata

**Dependencies**: None (foundational)

**Deliverables**:

- [ ] `project/contracts/SimWorld.Core.Events/Materialization/IEventProjector.cs`
- [ ] `project/contracts/SimWorld.Core.Events/Materialization/IProjectionContext.cs`
- [ ] `project/contracts/SimWorld.Core.Events/Materialization/ISnapshotStore.cs`
- [ ] `project/contracts/SimWorld.Core.Events/Materialization/IWorldStateReconstructor.cs`
- [ ] `project/contracts/SimWorld.Core.Events/Materialization/IStateVerifier.cs`
- [ ] `project/contracts/SimWorld.Core.Events/Materialization/Models/WorldSnapshot.cs`
- [ ] `project/contracts/SimWorld.Core.Events/Materialization/Models/ProjectionCheckpoint.cs`
- [ ] `project/contracts/SimWorld.Core.Events/Materialization/Models/SnapshotType.cs`
- [ ] `project/schemas/world-snapshot.schema.json`

---

### Phase 2: Projection Engine (Complexity: Complex)

**Goal**: Build the core projection orchestration engine

**Steps**:

1. Implement `ProjectionContext` (wraps ArangoDB)
2. Implement `LiveProjectionService` (process events as they arrive)
3. Implement `OrderedProjectionService` (layer-ordered execution)
4. Implement checkpoint management
5. Implement batch projection support
6. Add observability (logging, metrics)

**Dependencies**: Phase 1

**Deliverables**:

- [ ] `project/plugins/SimWorld.Infrastructure.Materialization/ProjectionContext.cs`
- [ ] `project/plugins/SimWorld.Infrastructure.Materialization/LiveProjectionService.cs`
- [ ] `project/plugins/SimWorld.Infrastructure.Materialization/OrderedProjectionService.cs`
- [ ] `project/plugins/SimWorld.Infrastructure.Materialization/CheckpointManager.cs`
- [ ] `project/plugins/SimWorld.Infrastructure.Materialization/BatchProjector.cs`
- [ ] Unit tests with mocked projectors

---

### Phase 3: Snapshot System (Complexity: Medium)

**Goal**: Implement snapshot creation, storage, and loading

**Steps**:

1. Implement `SnapshotCompressor` (Brotli)
2. Implement `FileSnapshotStore` (file system storage)
3. Implement snapshot policies (`ISnapshotPolicy`, `DefaultSnapshotPolicy`)
4. Add collection hash computation
5. Implement snapshot verification on load

**Dependencies**: Phase 1, Phase 2

**Deliverables**:

- [ ] `project/plugins/SimWorld.Infrastructure.Materialization/Snapshots/SnapshotCompressor.cs`
- [ ] `project/plugins/SimWorld.Infrastructure.Materialization/Snapshots/FileSnapshotStore.cs`
- [ ] `project/plugins/SimWorld.Infrastructure.Materialization/Snapshots/ISnapshotPolicy.cs`
- [ ] `project/plugins/SimWorld.Infrastructure.Materialization/Snapshots/DefaultSnapshotPolicy.cs`
- [ ] `project/plugins/SimWorld.Infrastructure.Materialization/Snapshots/CollectionHasher.cs`
- [ ] Integration tests for snapshot lifecycle

---

### Phase 4: State Reconstruction (Complexity: Medium)

**Goal**: Implement time travel capability

**Steps**:

1. Implement `WorldStateReconstructor`
2. Implement `ReconstructedWorld` wrapper
3. Implement `IWorldStateReader` interface and implementation
4. Add reconstruction options (layer filtering, hash verification)
5. Optimize for large event ranges

**Dependencies**: Phase 2, Phase 3

**Deliverables**:

- [ ] `project/plugins/SimWorld.Infrastructure.Materialization/Reconstruction/WorldStateReconstructor.cs`
- [ ] `project/plugins/SimWorld.Infrastructure.Materialization/Reconstruction/ReconstructedWorld.cs`
- [ ] `project/plugins/SimWorld.Infrastructure.Materialization/Reconstruction/WorldStateReader.cs`
- [ ] `project/contracts/SimWorld.Core.Events/Materialization/IWorldStateReader.cs`
- [ ] Integration tests for time travel

---

### Phase 5: Domain Projectors (Complexity: Medium per projector)

**Goal**: Implement projectors for each domain layer

**Steps** (per domain):

1. Define handled event types
2. Implement event handlers
3. Add entity upsert/delete logic
4. Handle domain-specific edge cases
5. Write unit tests

**Dependencies**: Phase 2

**Deliverables** (example for Settlement):

- [ ] `project/plugins/SimWorld.Settlement.Evolution/Projectors/SettlementProjector.cs`
- [ ] Unit tests for each event type

**Domains to implement**:

1. Settlement (SettlementFounded, PopulationGrowth, etc.)
2. Species (Speciation, Extinction, Migration, etc.)
3. Language (SoundShift, LexemeCreated, LanguageSplit, etc.)
4. Culture (CultureFounded, TraitAdoption, etc.)
5. Political (StateFounded, BorderChange, etc.)
6. Spatial (RegionCreated, RegionSplit, etc.)
7. Geology (PlateUplift, Erosion, etc.)
8. Climate (TemperatureShift, RainfallChange, etc.)
9. Hydrology (RiverCreated, LakeDrained, etc.)

---

### Phase 6: Verification & Consistency (Complexity: Medium)

**Goal**: Implement state verification and consistency checking

**Steps**:

1. Implement `StateVerifier`
2. Implement `ConsistencyChecker`
3. Add entity reference validation
4. Add population sum validation
5. Add region hierarchy validation
6. Add event chain validation

**Dependencies**: Phase 2, Phase 5

**Deliverables**:

- [ ] `project/plugins/SimWorld.Infrastructure.Materialization/Verification/StateVerifier.cs`
- [ ] `project/plugins/SimWorld.Infrastructure.Materialization/Verification/ConsistencyChecker.cs`
- [ ] `project/plugins/SimWorld.Infrastructure.Materialization/Verification/ConsistencyReport.cs`
- [ ] Integration tests for verification scenarios

---

### Phase 7: Testing & Validation (Complexity: Medium)

**Goal**: Comprehensive test coverage and oracle tests

**Steps**:

1. Write unit tests for all components (80%+ coverage)
2. Write integration tests for end-to-end flows
3. Write oracle tests for determinism
4. Write performance benchmarks
5. Write documentation

**Dependencies**: All previous phases

**Deliverables**:

- [ ] Unit tests (80%+ coverage)
- [ ] Integration test suite
- [ ] Oracle tests (determinism, replay consistency)
- [ ] Performance benchmarks
- [ ] API documentation

---

## 3. Data Models

### 3.1 Event Schemas

Events are **consumed** by projectors, not emitted. See RFC-002 for event schema definitions.

**New Events for Observability**:

#### Event: SnapshotCreated

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "type": "object",
  "properties": {
    "snapshotId": { "type": "string" },
    "tick": { "type": "integer" },
    "eventCount": { "type": "integer" },
    "compressedSizeBytes": { "type": "integer" },
    "collectionCounts": {
      "type": "object",
      "additionalProperties": { "type": "integer" }
    }
  },
  "required": ["snapshotId", "tick", "eventCount"]
}
```

**When Emitted**: After successful snapshot creation
**Significance Policy**: Always emit (rare event)

### 3.2 Entity Models

#### Entity: WorldSnapshot

**Collection**: `snapshots`

```csharp
public record WorldSnapshot
{
    public required string Id { get; init; }          // "snapshot_{worldId}_{tick}"
    public required string WorldId { get; init; }
    public required CanonicalTick Tick { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required string LastEventHash { get; init; }
    public required int EventCount { get; init; }
    public required Dictionary<string, string> CollectionHashes { get; init; }
    public required SnapshotType Type { get; init; }
    public required long CompressedSizeBytes { get; init; }
}
```

#### Entity: ProjectionCheckpoint

**Collection**: `projection_checkpoints`

```csharp
public record ProjectionCheckpoint
{
    public required string ProjectorId { get; init; }    // e.g., "SettlementProjector"
    public required string WorldId { get; init; }
    public required CanonicalTick LastProcessedTick { get; init; }
    public required string LastProcessedEventHash { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }
}
```

### 3.3 Graph Relationships

Projectors update **document collections** but do not directly manage edges. Edges are created by domain event handlers during event processing.

**Collections Updated by Projectors**:

```
settlements, species, languages, lexemes, cultures, states, regions, ...
```

**Edge Collections** (managed elsewhere):

```
evolves_from, derived_from, belongs_to, borders, etc.
```

---

## 4. ECS Architecture

### 4.1 Components (Not Applicable)

The materialization system operates **outside** the ECS simulation loop. It reads events produced by ECS systems but does not itself use ECS patterns.

### 4.2 Integration with ECS

```
ECS World (Arch)
    │
    ├── Systems emit events via DomainService
    │       │
    │       ▼
    │   EventStore.AppendAsync()
    │       │
    │       ▼
    │   Hash chain updated
    │       │
    │       ▼
    └── LiveProjectionService.ProcessEventAsync()
            │
            ▼
        Projectors update ArangoDB
```

**Key Rule**: Projectors are triggered **after** events are committed to the event store, not during ECS system execution.

---

## 5. Integration Points

### 5.1 Event Store Integration

```csharp
// Reading events for projection
public interface IEventStore
{
    IAsyncEnumerable<WorldEvent> GetEventsAsync(
        string worldId,
        long? fromTick = null,
        long? toTick = null,
        CancellationToken ct = default);
}
```

### 5.2 ArangoDB Integration

```csharp
// Projection context wraps ArangoDB operations
public class ArangoProjectionContext : IProjectionContext
{
    private readonly IArangoDatabase _db;

    public async Task<T?> GetAsync<T>(string collection, string id, CancellationToken ct)
        => await _db.Document.GetAsync<T>(collection, id);

    public async Task UpsertAsync<T>(string collection, T document, CancellationToken ct)
        => await _db.Document.CreateAsync(collection, document, overwriteMode: true);

    public async Task DeleteAsync(string collection, string id, CancellationToken ct)
        => await _db.Document.DeleteAsync(collection, id);
}
```

### 5.3 File System Integration (Snapshots)

```csharp
// Default snapshot storage location
var snapshotPath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "SimWorld", "snapshots", worldId, $"snapshot_{tick}.bin.br"
);
```

---

## 6. API Design

### 6.1 Projection API

```csharp
// Process a single event
await projectionService.ProcessEventAsync(worldEvent, ct);

// Catch up from checkpoint
await projectionService.CatchUpFromAsync(worldId, fromTick, ct);

// Rebuild all state from events
await projectionService.RebuildAsync(worldId, ct);
```

### 6.2 Snapshot API

```csharp
// Create snapshot
await snapshotStore.SaveSnapshotAsync(worldId, tick, compressedStream, ct);

// Find nearest snapshot
var snapshot = await snapshotStore.GetNearestSnapshotAsync(worldId, targetTick, ct);

// Load snapshot
var stream = await snapshotStore.LoadSnapshotAsync(snapshotId, ct);
```

### 6.3 Reconstruction API

```csharp
// Reconstruct at specific tick
var pastWorld = await reconstructor.ReconstructAtTickAsync(worldId, targetTick, options, ct);

// Query reconstructed state
var settlement = await pastWorld.State.GetAsync<Settlement>("settlements", "rivendell");
```

### 6.4 Verification API

```csharp
// Verify state integrity
var result = await verifier.VerifyStateIntegrityAsync(worldId, ct);
if (!result.IsValid)
{
    foreach (var error in result.Errors)
        Console.WriteLine($"Integrity error: {error}");
}

// Compute collection hash
var hash = await verifier.ComputeCollectionHashAsync(worldId, "settlements", ct);
```

---

## 7. Error Handling

### 7.1 Projection Errors

| Error                       | Handling                                       |
| --------------------------- | ---------------------------------------------- |
| Unknown event type          | Log warning, skip event, continue              |
| Missing referenced entity   | Log error, skip event, continue                |
| ArangoDB connection failure | Retry with exponential backoff                 |
| Projector exception         | Log error, checkpoint at last success, rethrow |

### 7.2 Snapshot Errors

| Error                            | Handling                                      |
| -------------------------------- | --------------------------------------------- |
| Corrupt snapshot (hash mismatch) | Log error, fall back to previous snapshot     |
| Missing snapshot file            | Fall back to previous snapshot or full replay |
| Decompression failure            | Log error, fall back to previous snapshot     |
| Write failure                    | Retry, alert if persistent                    |

### 7.3 Reconstruction Errors

| Error                 | Handling                                        |
| --------------------- | ----------------------------------------------- |
| No snapshot available | Full replay from genesis (slow but correct)     |
| Target tick in future | Return error, cannot reconstruct future         |
| Partial event stream  | Log warning, reconstruct to last available tick |

---

## 8. Configuration

### 8.1 Snapshot Policy Configuration

```json
{
  "snapshotPolicy": {
    "eventInterval": 10000,
    "tickInterval": 1000000,
    "forceSnapshotEvents": ["EpochEnd", "PhaseTransition", "Cataclysm"],
    "compressionLevel": "Optimal",
    "retentionDays": 30
  }
}
```

### 8.2 Projection Configuration

```json
{
  "projection": {
    "batchSize": 1000,
    "parallelLayers": false,
    "checkpointInterval": 100,
    "unhandledEventPolicy": "LogAndSkip"
  }
}
```

---

## 9. Observability

### 9.1 Logging

```csharp
_logger.LogInformation("Projecting event {EventType} at tick {Tick}", evt.EventType, evt.Tick);
_logger.LogWarning("Unknown event type {EventType}, skipping", evt.EventType);
_logger.LogError(ex, "Projection failed for event {EventId}", evt.Id);
```

### 9.2 Metrics

| Metric                              | Type      | Description              |
| ----------------------------------- | --------- | ------------------------ |
| `projection_events_processed_total` | Counter   | Total events projected   |
| `projection_latency_ms`             | Histogram | Event projection latency |
| `snapshot_size_bytes`               | Gauge     | Last snapshot size       |
| `snapshot_creation_duration_ms`     | Histogram | Snapshot creation time   |
| `reconstruction_duration_ms`        | Histogram | Time travel duration     |

### 9.3 Health Checks

```csharp
// Projection lag health check
public class ProjectionLagHealthCheck : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(...)
    {
        var lag = await GetProjectionLagAsync();
        if (lag > TimeSpan.FromMinutes(5))
            return HealthCheckResult.Degraded($"Projection lag: {lag}");
        return HealthCheckResult.Healthy();
    }
}
```

---

## 10. Security Considerations

1. **Snapshot Access**: Snapshots contain full world state; access should be restricted
2. **Hash Verification**: Always verify snapshot hashes to detect tampering
3. **Event Integrity**: Projectors should verify event hash chain before processing
4. **ArangoDB Access**: Use least-privilege credentials for projection context

---

## 11. Migration Strategy

### From Existing Systems

If migrating from a non-event-sourced system:

1. Take snapshot of current state as "genesis snapshot"
2. Mark all current state with tick 0
3. Begin event emission from tick 1
4. Run projectors to validate consistency

### Schema Evolution

When event schemas change (RFC-011):

1. Version projector handlers by schema version
2. Old events use old handler
3. New events use new handler
4. Rebuild if backward-incompatible change

---

## 12. Performance Optimizations

### 12.1 Batch Processing

```csharp
// Process events in batches for better throughput
public async Task ProjectBatchAsync(IReadOnlyList<WorldEvent> events, CancellationToken ct)
{
    // Group by collection for bulk upserts
    var byCollection = events.GroupBy(GetTargetCollection);

    foreach (var group in byCollection)
    {
        await _db.Document.CreateManyAsync(group.Key, group.Select(Transform), overwriteMode: true);
    }
}
```

### 12.2 Parallel Layer Processing

```csharp
// Independent layers can project in parallel
var tasks = new[]
{
    ProjectLayerAsync("Geology", events, ct),
    ProjectLayerAsync("Climate", events, ct),  // No dependency on Geology for these events
};
await Task.WhenAll(tasks);
```

### 12.3 Snapshot Streaming

```csharp
// Stream snapshot to avoid loading entire state into memory
await using var fileStream = File.Create(snapshotPath);
await using var brotliStream = new BrotliStream(fileStream, CompressionLevel.Optimal);
await StreamCollectionsAsync(worldId, brotliStream, ct);
```

---

## 13. Summary

This plan delivers:

1. **Core Contracts** - Clean interfaces for all materialization components
2. **Projection Engine** - Orchestrated, ordered, checkpointed event projection
3. **Snapshot System** - Compressed, verified periodic state captures
4. **Time Travel** - Efficient reconstruction of historical states
5. **Domain Projectors** - Per-layer event handlers
6. **Verification** - Hash-based integrity and consistency checks
7. **Comprehensive Testing** - Unit, integration, oracle, and performance tests

The implementation follows Sim-World's core principles: event-sourced, schema-first, testable, and traceable.
