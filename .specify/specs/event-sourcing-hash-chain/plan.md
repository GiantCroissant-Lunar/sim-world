# Implementation Plan: Event Sourcing and Hash Chain

**Based on Spec**: `.specify/specs/event-sourcing-hash-chain/spec.md`
**RFC Reference**: `docs/rfcs/002-event-sourcing-hash-chain.md`
**Created**: 2025-12-02
**Last Updated**: 2025-12-02

---

## 1. Technical Approach

### 1.1 Architecture Overview

The event sourcing and hash chain infrastructure consists of four main layers:

```
┌─────────────────────────────────────────────────────────┐
│                    Domain Systems                        │
│          (Geology, Language, Species, etc.)              │
└───────────────────┬─────────────────────────────────────┘
                    │ emits events
                    ▼
┌─────────────────────────────────────────────────────────┐
│                  Event Store Layer                       │
│    • IEventStore interface (contracts)                   │
│    • Hash computation (EventHasher)                      │
│    • Chain verification (ChainVerifier)                  │
└───────────────────┬─────────────────────────────────────┘
                    │ persists
                    ▼
┌─────────────────────────────────────────────────────────┐
│                  Storage Layer                           │
│    • ArangoEventStore (ArangoDB implementation)          │
│    • Events collection with indexes                      │
│    • Snapshots collection (optional)                     │
└───────────────────┬─────────────────────────────────────┘
                    │ stores
                    ▼
┌─────────────────────────────────────────────────────────┐
│                    ArangoDB                              │
│    • events collection (append-only)                     │
│    • snapshots collection (periodic saves)               │
└─────────────────────────────────────────────────────────┘
```

**Key Design Decisions**:

1. **Append-Only Events**: Events are never updated or deleted, only appended
2. **Deterministic Hashing**: Canonical JSON with sorted keys ensures identical hashes
3. **Multi-Chain Architecture**: Separate chains per domain layer for parallelization
4. **Snapshot Optimization**: Periodic snapshots to avoid replaying from genesis
5. **Schema Versioning**: Events carry schema version for future migrations

### 1.2 Key Components

#### Core Components (SimWorld.Core plugin)

**CanonicalJson** (`plugins/SimWorld.Core/Serialization/CanonicalJson.cs`)

- Responsibility: Serialize objects with alphabetically sorted keys
- Input: Any object or JsonDocument
- Output: Deterministic JSON string (no whitespace, sorted keys)
- Technology: System.Text.Json with custom serialization logic

**EventHasher** (`plugins/SimWorld.Core/Hashing/EventHasher.cs`)

- Responsibility: Compute SHA256 hash of events
- Input: WorldEvent + previous hash
- Output: 64-character lowercase hex string
- Technology: SHA256 from System.Security.Cryptography

**ChainVerifier** (`plugins/SimWorld.Core/Verification/ChainVerifier.cs`)

- Responsibility: Verify hash chain integrity
- Input: List of WorldEvents
- Output: Boolean (valid/invalid) + details
- Technology: Iterative verification using EventHasher

#### Contract Components (SimWorld.Abstractions)

**WorldEvent** (`contracts/SimWorld.Abstractions/Events/WorldEvent.cs`)

- Responsibility: Immutable event record
- Type: C# record (immutable)
- Properties: id, worldId, tick, eventType, payload, hash, previousHash, etc.
- Generated from: JSON Schema via QuickType

**IEventStore** (`contracts/SimWorld.Abstractions/Storage/IEventStore.cs`)

- Responsibility: Event store contract
- Methods: AppendAsync, GetEventsAsync, GetLatestEventAsync, VerifyChainAsync, CreateGenesisAsync
- Implementation: ArangoEventStore

**ISnapshotStore** (`contracts/SimWorld.Abstractions/Storage/ISnapshotStore.cs`)

- Responsibility: Snapshot storage contract
- Methods: SaveSnapshotAsync, GetNearestSnapshotAsync
- Implementation: ArangoSnapshotStore

**EventSourcedAggregate** (`contracts/SimWorld.Abstractions/EventSourcing/EventSourcedAggregate.cs`)

- Responsibility: Base class for event-sourced domain entities
- Pattern: Aggregate root pattern
- Features: RaiseEvent, ApplyEvent, PendingEvents collection

#### Storage Components (SimWorld.Storage.ArangoDB plugin)

**ArangoEventStore** (`plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoEventStore.cs`)

- Responsibility: Persist events to ArangoDB
- Collection: `events`
- Features: Append events, query events, verify chain, create genesis
- Dependencies: IArangoDatabase, EventHasher

**ArangoSnapshotStore** (`plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoSnapshotStore.cs`)

- Responsibility: Persist snapshots to ArangoDB
- Collection: `snapshots`
- Features: Save snapshots, retrieve nearest snapshot
- Dependencies: IArangoDatabase

#### Verification Components (SimWorld.Core plugin)

**ChainVerificationService** (`plugins/SimWorld.Core/Verification/ChainVerificationService.cs`)

- Responsibility: High-level chain verification operations
- Features: Verify entire world, verify single event, generate Merkle proofs
- Dependencies: IEventStore, ChainVerifier

### 1.3 Technology Choices and Rationale

| Technology                       | Usage              | Rationale                                                         |
| -------------------------------- | ------------------ | ----------------------------------------------------------------- |
| **System.Text.Json**             | JSON serialization | Fast, native, supports JsonDocument                               |
| **SHA256**                       | Hash algorithm     | Cryptographically secure, widely supported, fast                  |
| **ArangoDB**                     | Event storage      | Graph database, already used in project, supports complex queries |
| **C# records**                   | Event models       | Immutability, value equality, concise syntax                      |
| **QuickType**                    | DTO generation     | Automate DTO creation from JSON schemas                           |
| **System.Security.Cryptography** | Hashing            | Native, performant, well-tested                                   |

---

## 2. Implementation Steps

### Phase 1: Foundation (Schema & Contracts)

**Step 1.1: Create WorldEvent JSON Schema**

- Complexity: Simple
- File: `project/schemas/events/world-event.schema.json`
- Dependencies: None
- Deliverable: Valid JSON Schema matching RFC-002 §3.2

**Step 1.2: Generate WorldEvent DTO**

- Complexity: Simple
- File: `project/contracts/SimWorld.Abstractions/Events/WorldEvent.cs`
- Dependencies: Step 1.1
- Tool: QuickType
- Deliverable: C# record with all properties

**Step 1.3: Define Event Store Contracts**

- Complexity: Simple
- Files:
  - `project/contracts/SimWorld.Abstractions/Storage/IEventStore.cs`
  - `project/contracts/SimWorld.Abstractions/Storage/ISnapshotStore.cs`
  - `project/contracts/SimWorld.Abstractions/Storage/WorldSnapshot.cs`
- Dependencies: Step 1.2
- Deliverable: Interface definitions with XML docs

### Phase 2: Core Infrastructure (Hashing & Verification)

**Step 2.1: Implement CanonicalJson Serializer**

- Complexity: Medium
- File: `project/plugins/SimWorld.Core/Serialization/CanonicalJson.cs`
- Dependencies: None
- Algorithm:
  1. Serialize object to JSON
  2. Parse into JsonDocument
  3. Recursively serialize with sorted keys
  4. Return deterministic string
- Tests: Unit tests for determinism, nested objects, arrays

**Step 2.2: Implement EventHasher**

- Complexity: Medium
- File: `project/plugins/SimWorld.Core/Hashing/EventHasher.cs`
- Dependencies: Step 2.1
- Algorithm:
  1. Create canonical form (schemaVersion, tick, eventType, domainLayer, entityType, entityId, payload, previousHash)
  2. Serialize payload with CanonicalJson
  3. Serialize canonical form with CanonicalJson
  4. Compute SHA256 hash
  5. Return lowercase hex string
- Tests: Determinism, genesis events, payload variations

**Step 2.3: Implement ChainVerifier**

- Complexity: Medium
- File: `project/plugins/SimWorld.Core/Verification/ChainVerifier.cs`
- Dependencies: Step 2.2
- Algorithm:
  1. Iterate through events in order
  2. For each event: verify previousHash matches previous event's hash
  3. For each event: recompute hash and verify it matches stored hash
  4. Return true if all valid, false + details if any invalid
- Tests: Valid chains, broken chains, tampered events

### Phase 3: Storage Layer (ArangoDB Integration)

**Step 3.1: Create ArangoDB Collections**

- Complexity: Simple
- Files:
  - `project/scripts/arangodb/create-events-collection.aql`
  - `project/scripts/arangodb/create-snapshots-collection.aql`
- Dependencies: None
- Collections:
  - `events`: worldId, tick, eventType, domainLayer, entityType, entityId, payload, hash, previousHash
  - `snapshots`: worldId, tick, chainHash, state
- Indexes:
  - `events`: (worldId, tick), (worldId, domainLayer, tick), worldId, eventType
  - `snapshots`: (worldId, tick)

**Step 3.2: Implement ArangoEventStore**

- Complexity: Complex
- File: `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoEventStore.cs`
- Dependencies: Steps 1.3, 2.2, 3.1
- Methods:
  - **AppendAsync**:
    1. Get latest event for (worldId, domainLayer)
    2. Extract previousHash
    3. Create new event with computed hash
    4. Insert into ArangoDB
  - **GetEventsAsync**:
    1. Build AQL query with filters
    2. Execute and return results ordered by tick
  - **GetLatestEventAsync**:
    1. Query for max tick for (worldId, domainLayer)
    2. Return single event
  - **VerifyChainAsync**:
    1. Fetch all events for (worldId, domainLayer)
    2. Use ChainVerifier to verify
  - **CreateGenesisAsync**:
    1. Create event with previousHash = null
    2. Insert as first event
- Tests: Unit tests with mocked ArangoDB

**Step 3.3: Implement ArangoSnapshotStore**

- Complexity: Medium
- File: `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoSnapshotStore.cs`
- Dependencies: Steps 1.3, 3.1
- Methods:
  - **SaveSnapshotAsync**: Serialize world state, save to snapshots collection
  - **GetNearestSnapshotAsync**: Query for snapshot with tick <= target, order by tick DESC, limit 1
- Tests: Unit tests with mocked ArangoDB

### Phase 4: Event Sourcing Patterns

**Step 4.1: Implement EventSourcedAggregate Base Class**

- Complexity: Medium
- File: `project/contracts/SimWorld.Abstractions/EventSourcing/EventSourcedAggregate.cs`
- Dependencies: Step 1.2
- Features:
  - `RaiseEvent`: Stage event in pending list, apply to in-memory state
  - `ApplyEvent`: Abstract method for subclasses to implement
  - `PendingEvents`: Read-only collection of staged events
  - `ClearPendingEvents`: Clear after persistence
- Tests: Create sample aggregate, test event staging and application

**Step 4.2: Create Domain Service Example**

- Complexity: Simple
- File: `docs/examples/LanguageEvolutionService.cs` (example only)
- Dependencies: Step 1.3
- Pattern:
  1. Load domain entity
  2. Apply business logic
  3. Emit event via IEventStore
  4. Persist updated entity
- Purpose: Demonstrate domain service pattern

### Phase 5: Advanced Features

**Step 5.1: Implement Multi-Chain Architecture**

- Complexity: Medium
- Files: Modify ArangoEventStore, ChainVerifier
- Dependencies: Steps 3.2, 2.3
- Changes:
  - GetLatestEventAsync: Filter by (worldId, domainLayer)
  - AppendAsync: Chain within same domain layer only
  - VerifyChainAsync: Verify each domain chain separately
  - Add ComputeWorldHash: Merkle root of all domain chain heads
- Tests: Multi-domain chains, cross-domain isolation

**Step 5.2: Implement Chain Verification Service**

- Complexity: Medium
- Files:
  - `project/contracts/SimWorld.Abstractions/Verification/IChainVerificationService.cs`
  - `project/contracts/SimWorld.Abstractions/Verification/ChainVerificationResult.cs`
  - `project/plugins/SimWorld.Core/Verification/ChainVerificationService.cs`
- Dependencies: Steps 2.3, 3.2
- Methods:
  - **VerifyWorldAsync**: Verify all domain chains for a world
  - **VerifyEventAsync**: Verify single event against predecessor
  - **GetMerkleProofAsync**: Generate proof for specific event
- Tests: Full world verification, single event verification, Merkle proofs

### Phase 6: Testing & Validation

**Step 6.1: Write Integration Tests**

- Complexity: Medium
- File: `project/tests/SimWorld.Tests.Integration/Storage/ArangoEventStoreTests.cs`
- Dependencies: Steps 3.2, 3.3
- Setup: Docker Compose with ArangoDB
- Tests:
  - Append events and verify chain
  - Query events with various filters
  - Verify chain integrity on real data
  - Test concurrent appends (race conditions)
  - Test snapshots
- Cleanup: Drop test collections after tests

**Step 6.2: Write Oracle Tests**

- Complexity: Complex
- File: `project/tests/SimWorld.Tests.Oracle/EventReplayTests.cs`
- Dependencies: Steps 3.2, 4.1
- Tests:
  - Same seed → same events (determinism)
  - Event replay → correct state reconstruction
  - Hash chain verification passes after replay
  - Multiple replays produce identical results
  - Snapshot + replay = full replay
- Verification: Bit-identical results across runs

---

## 3. Data Models

### 3.1 WorldEvent Entity

**JSON Schema**: `project/schemas/events/world-event.schema.json`

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://sim-world.local/schemas/world-event.schema.json",
  "title": "WorldEvent",
  "type": "object",
  "required": [
    "id",
    "worldId",
    "schemaVersion",
    "tick",
    "recordedAt",
    "eventType",
    "domainLayer",
    "entityType",
    "entityId",
    "payload",
    "hash"
  ],
  "properties": {
    "id": { "type": "string", "format": "uuid" },
    "worldId": { "type": "string" },
    "schemaVersion": { "type": "integer", "minimum": 1 },
    "tick": { "type": "integer", "minimum": 0 },
    "recordedAt": { "type": "string", "format": "date-time" },
    "eventType": { "type": "string" },
    "domainLayer": {
      "type": "string",
      "enum": [
        "World",
        "Spatial",
        "Geology",
        "Climate",
        "Hydrology",
        "Species",
        "Culture",
        "Settlement",
        "Political",
        "Language"
      ]
    },
    "entityType": { "type": "string" },
    "entityId": { "type": "string" },
    "payload": { "type": "object" },
    "previousHash": { "type": ["string", "null"] },
    "hash": { "type": "string", "pattern": "^[a-f0-9]{64}$" },
    "causalEventId": { "type": ["string", "null"], "format": "uuid" },
    "causalChainId": { "type": ["string", "null"], "format": "uuid" },
    "description": { "type": ["string", "null"] },
    "significanceScore": {
      "type": ["integer", "null"],
      "minimum": 1,
      "maximum": 10
    }
  }
}
```

**C# DTO** (generated from schema):

```csharp
namespace SimWorld.Events;

public sealed record WorldEvent
{
    public required string Id { get; init; }
    public required string WorldId { get; init; }
    public required int SchemaVersion { get; init; }
    public required long Tick { get; init; }
    public required DateTimeOffset RecordedAt { get; init; }
    public required string EventType { get; init; }
    public required string DomainLayer { get; init; }
    public required string EntityType { get; init; }
    public required string EntityId { get; init; }
    public required JsonDocument Payload { get; init; }
    public required string? PreviousHash { get; init; }
    public required string Hash { get; init; }
    public string? CausalEventId { get; init; }
    public string? CausalChainId { get; init; }
    public string? Description { get; init; }
    public int? SignificanceScore { get; init; }
}
```

### 3.2 WorldSnapshot Entity

**C# Record**:

```csharp
namespace SimWorld.Storage;

public sealed record WorldSnapshot
{
    public required string WorldId { get; init; }
    public required long Tick { get; init; }
    public required string ChainHash { get; init; }  // Merkle root of all domain chains
    public required DateTimeOffset CreatedAt { get; init; }
    public required JsonDocument State { get; init; }  // Full world state
}
```

### 3.3 ChainVerificationResult

**C# Record**:

```csharp
namespace SimWorld.Verification;

public sealed record ChainVerificationResult
{
    public required bool IsValid { get; init; }
    public required int TotalEvents { get; init; }
    public required int VerifiedEvents { get; init; }
    public string? FirstInvalidEventId { get; init; }
    public string? ErrorMessage { get; init; }
}
```

### 3.4 ArangoDB Collections

**events Collection**:

```json
{
  "name": "events",
  "type": "document",
  "schema": {
    "level": "moderate",
    "message": "Event must conform to WorldEvent schema",
    "rule": {
      "properties": {
        "_key": { "type": "string" },
        "worldId": { "type": "string" },
        "tick": { "type": "number" },
        "domainLayer": { "type": "string" },
        "hash": { "type": "string", "pattern": "^[a-f0-9]{64}$" }
      },
      "required": ["worldId", "tick", "domainLayer", "hash"]
    }
  },
  "indexes": [
    { "type": "persistent", "fields": ["worldId", "tick"] },
    { "type": "persistent", "fields": ["worldId", "domainLayer", "tick"] },
    { "type": "persistent", "fields": ["worldId"] },
    { "type": "persistent", "fields": ["eventType"] }
  ]
}
```

**snapshots Collection**:

```json
{
  "name": "snapshots",
  "type": "document",
  "indexes": [
    { "type": "persistent", "fields": ["worldId", "tick"] },
    { "type": "persistent", "fields": ["worldId"] }
  ]
}
```

---

## 4. Integration Points

### 4.1 Integration with Domain Systems

**Flow**: Domain System → IEventStore → ArangoDB

```csharp
// Example: Language evolution service emits sound shift event
public class LanguageEvolutionService
{
    private readonly IEventStore _events;

    public async Task ApplySoundShiftAsync(...)
    {
        // 1. Apply business logic
        var changes = ApplySoundChangeRule(language, rule);

        // 2. Emit event
        await _events.AppendAsync(
            worldId: worldId,
            eventType: "SoundShift",
            domainLayer: "Language",
            entityType: "Language",
            entityId: language.Id,
            payload: JsonDocument.Parse(JsonSerializer.Serialize(new {
                ruleId = rule.Id,
                changes = changes
            })),
            tick: tick
        );

        // 3. Persist state changes
        await _repository.UpdateAsync(language);
    }
}
```

### 4.2 Integration with ECS Systems

**Flow**: ECS System → Domain Service → IEventStore

```csharp
// Example: ECS system queries components and calls domain service
public class LanguageEvolutionSystem : ISystem
{
    private readonly IEventStore _events;
    private readonly LanguageEvolutionService _service;

    public void Update(World world)
    {
        // 1. Query components
        var query = new QueryDescription()
            .WithAll<LanguageComponent, CultureComponent>();

        world.Query(query, (Entity entity, ref LanguageComponent lang) =>
        {
            // 2. Call domain service (which emits events)
            _service.ApplySoundShiftAsync(
                worldId: world.Id,
                languageId: lang.Id,
                rule: SelectSoundChangeRule(lang),
                tick: world.CurrentTick
            ).Wait();
        });
    }
}
```

### 4.3 Integration with Replay Engine

**Flow**: Replay Engine → IEventStore → Domain Projectors → World State

```csharp
// Example: Replay engine reconstructs world state
public class ReplayEngine
{
    private readonly IEventStore _events;
    private readonly ISnapshotStore _snapshots;
    private readonly IProjectorRegistry _projectors;

    public async Task<World> ReplayToTickAsync(string worldId, long targetTick)
    {
        // 1. Load nearest snapshot
        var snapshot = await _snapshots.GetNearestSnapshotAsync(worldId, targetTick);
        var world = snapshot != null
            ? DeserializeWorld(snapshot.State)
            : new World(worldId);

        var fromTick = snapshot?.Tick ?? 0;

        // 2. Fetch events from snapshot to target
        var events = await _events.GetEventsAsync(
            worldId: worldId,
            fromTick: fromTick + 1,
            toTick: targetTick
        );

        // 3. Apply events via projectors
        foreach (var evt in events)
        {
            var projector = _projectors.GetProjector(evt.EventType);
            projector.Project(evt, world);
        }

        return world;
    }
}
```

### 4.4 Contracts and Interfaces Needed

**Core Contracts**:

- `IEventStore` - Event persistence and querying
- `ISnapshotStore` - Snapshot persistence
- `IChainVerificationService` - Chain verification operations
- `IProjector` - Event → State projection (for replay)

**Domain Service Pattern**:

- Domain services depend on `IEventStore`
- Domain services emit events after state changes
- Domain services handle business logic only

**ECS System Pattern**:

- Systems query ECS components
- Systems call domain services (which emit events)
- Systems NEVER write directly to ArangoDB
- Systems NEVER emit events directly

---

## 5. Testing Strategy

### 5.1 Unit Tests

**Components to Test**:

**CanonicalJson** (`SimWorld.Tests.Unit/Serialization/CanonicalJsonTests.cs`):

- [ ] Same object in different key orders → same output
- [ ] Nested objects serialize correctly
- [ ] Arrays preserve order
- [ ] Null values handled
- [ ] Special characters escaped
- [ ] Determinism (100 iterations with same input)

**EventHasher** (`SimWorld.Tests.Unit/Hashing/EventHasherTests.cs`):

- [ ] Same event → same hash (determinism)
- [ ] Different payload key orders → same hash
- [ ] Genesis event (previousHash = null)
- [ ] Chain event (previousHash set)
- [ ] Each field contributes to hash (change field → different hash)
- [ ] Hash is 64-character lowercase hex

**ChainVerifier** (`SimWorld.Tests.Unit/Verification/ChainVerifierTests.cs`):

- [ ] Valid chain returns true
- [ ] Broken chain (modified event) returns false
- [ ] Invalid previousHash reference returns false
- [ ] Genesis event edge case
- [ ] Empty chain
- [ ] Single-event chain

**EventSourcedAggregate** (`SimWorld.Tests.Unit/EventSourcing/EventSourcedAggregateTests.cs`):

- [ ] RaiseEvent stages event
- [ ] ApplyEvent updates state
- [ ] PendingEvents collection correct
- [ ] ClearPendingEvents works

### 5.2 Integration Tests

**ArangoEventStore** (`SimWorld.Tests.Integration/Storage/ArangoEventStoreTests.cs`):

Setup: Docker Compose with ArangoDB test instance

- [ ] **AppendAsync**: Creates event with correct hash and chain reference
- [ ] **AppendAsync**: Multiple events form valid chain
- [ ] **GetEventsAsync**: Returns events filtered by tick range
- [ ] **GetEventsAsync**: Returns events filtered by domain layer
- [ ] **GetEventsAsync**: Returns events filtered by entity type/id
- [ ] **GetEventsAsync**: Results ordered by tick
- [ ] **GetLatestEventAsync**: Returns most recent event for (worldId, domainLayer)
- [ ] **VerifyChainAsync**: Validates correct chain
- [ ] **VerifyChainAsync**: Detects corrupted chain
- [ ] **CreateGenesisAsync**: Creates first event with previousHash = null
- [ ] **Concurrent appends**: Handles race conditions correctly

**ArangoSnapshotStore** (`SimWorld.Tests.Integration/Storage/ArangoSnapshotStoreTests.cs`):

- [ ] SaveSnapshotAsync persists snapshot
- [ ] GetNearestSnapshotAsync finds correct snapshot
- [ ] Snapshot includes chain hash
- [ ] Multiple snapshots for same world handled

### 5.3 Oracle Tests

**Event Replay** (`SimWorld.Tests.Oracle/EventReplayTests.cs`):

Purpose: Verify determinism and replay correctness

- [ ] **Determinism**: Same seed → same events (bit-identical)
- [ ] **Replay**: Event replay → correct state reconstruction
- [ ] **Hash Chain**: Hash chain verification passes after replay
- [ ] **Idempotency**: Multiple replays produce identical results
- [ ] **Snapshot Replay**: Snapshot + replay = full replay
- [ ] **Multi-Domain**: Replay works across all domain layers
- [ ] **Causality**: Causal chains preserved in replay

### 5.4 Traceability and Hash-Chain Integrity Testing

**Verification Tests**:

- [ ] Tampered event detected (modify payload, hash breaks)
- [ ] Tampered hash detected (change hash, verification fails)
- [ ] Missing event detected (break chain reference)
- [ ] Merkle root changes when any domain chain changes
- [ ] Verification performance (< 1s for 10K events)

**Traceability Tests**:

- [ ] Every event traces back to genesis
- [ ] Causal chains form DAG (no cycles)
- [ ] Cross-domain causality works (e.g., Climate → Species)
- [ ] Event queries return complete history

---

## 6. Performance Considerations

### 6.1 Optimization Strategies

**Event Append**:

- Use batch inserts for multiple events (not in MVP, future)
- Index (worldId, domainLayer, tick) for fast latest event lookup
- Keep event payloads small (< 100KB recommended)

**Event Queries**:

- Use compound indexes for common query patterns
- Limit result sets (paginate if needed)
- Cache frequently accessed events (not in MVP, future)

**Chain Verification**:

- Verify per-domain chains in parallel
- Early exit on first error (fail-fast)
- Cache verification results (not in MVP, future)

**Snapshots**:

- Create snapshots every N ticks (configurable)
- Store snapshots compressed (future enhancement)
- Prune old snapshots (keep every 10th, future)

### 6.2 Performance Targets

| Operation                       | Target       | Notes                 |
| ------------------------------- | ------------ | --------------------- |
| Event Append                    | < 10ms (P95) | Single event insert   |
| Event Query (1K events)         | < 50ms       | With filters, ordered |
| Chain Verification (10K events) | < 1s         | Single domain chain   |
| Full World Verification         | < 10s        | All domain chains     |
| Snapshot Creation               | < 5s         | 100MB world state     |
| Snapshot Load + Replay          | < 2s         | To any tick           |

### 6.3 Scalability Limits

| Metric                  | Limit          | Mitigation            |
| ----------------------- | -------------- | --------------------- |
| Events per world        | 1M+            | Archival, compression |
| Event payload size      | 1MB hard limit | Split large payloads  |
| Concurrent worlds       | 100+           | Horizontal scaling    |
| Domain chains per world | 10             | Fixed by architecture |
| Snapshots per world     | 1000+          | Prune old snapshots   |

---

## 7. Migration and Rollout Plan

### 7.1 Phase 1: Foundation (Week 1)

- Create schemas and contracts
- Implement CanonicalJson, EventHasher, ChainVerifier
- Unit tests for all components

### 7.2 Phase 2: Storage (Week 2)

- Create ArangoDB collections
- Implement ArangoEventStore
- Integration tests with real ArangoDB

### 7.3 Phase 3: Patterns (Week 3)

- Implement EventSourcedAggregate
- Create domain service examples
- Multi-chain architecture

### 7.4 Phase 4: Advanced (Week 4)

- Implement snapshots
- Chain verification service
- Oracle tests

### 7.5 Phase 5: Integration (Week 5)

- Integrate with existing domain systems
- End-to-end testing
- Performance tuning

---

## 8. Open Questions and Decisions

### 8.1 To Be Decided

**Snapshot Frequency**:

- Option A: Every 1000 ticks (predictable)
- Option B: Every hour (time-based)
- Option C: On-demand only (user-triggered)
- **Recommendation**: Start with Option C, add A/B based on usage

**Event Significance Policy**:

- Option A: Domain systems decide (decentralized)
- Option B: Centralized policy service
- Option C: Configurable rules engine
- **Recommendation**: Option A for MVP, Option C for future

**Multi-Chain vs Single Chain**:

- Option A: Single global chain (simpler)
- Option B: Per-domain chains (parallel verification)
- **Recommendation**: Option B (better performance, specified in RFC-002)

**Error Handling**:

- Option A: Fail fast on hash mismatch (strict)
- Option B: Log and continue (lenient)
- **Recommendation**: Option A (data integrity is critical)

### 8.2 Assumptions

- ArangoDB is always available (no offline mode)
- Events are small enough to fit in memory during verification
- Hash collisions are negligible (SHA256)
- Clock synchronization is adequate for RecordedAt timestamps

---

## 9. References

- **RFC-002**: Event Sourcing and Hash Chain Implementation (technical specification)
- **RFC-001**: Sim-World Architecture (domain layers, event types)
- **.specify/memory/constitution.md**: Project principles
- **.agent/rules/event-sourcing.md**: Event-first design rules
- **.agent/rules/schema-management.md**: JSON Schema guidelines
- **Martin Fowler - Event Sourcing**: https://martinfowler.com/eaaDev/EventSourcing.html
- **Greg Young - CQRS and Event Sourcing**: https://www.youtube.com/watch?v=JHGkaShoyNs
