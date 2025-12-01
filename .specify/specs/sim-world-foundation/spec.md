# Specification: Sim-World Foundation

**Status**: Draft
**Author**: Spec-Kit Workflow
**Created**: 2025-12-01
**Last Updated**: 2025-12-01
**Based On**: RFC-001 Sim-World Architecture

---

## 1. Feature Overview

### What is Being Built?

The **foundational infrastructure** for Sim-World that enables event-sourced, hash-chained, traceable procedural world simulation. This is the core layer upon which all domain systems (geology, language, species, etc.) will be built.

### Why is it Needed?

Without this foundation, we cannot:

- Track the complete history of world changes
- Verify integrity of world state
- Replay worlds deterministically from seed
- Query relationships through graph traversal
- Evolve the world through time-stepping

This is **Phase 1** of the migration from Build-World to Sim-World.

### Who Will Use It?

- **Domain Layer Developers**: Use event store, ECS, and graph storage to build geology, language, species systems
- **End Users**: Indirectly benefit from traceable, verifiable world generation
- **AI Agents**: Query world state and history through well-defined APIs

---

## 2. Requirements

### 2.1 Functional Requirements

#### Must Have

- [ ] **Event Sourcing Infrastructure**

  - `WorldEvent` record with schema versioning
  - Event store that appends events to hash chain
  - Hash computation using SHA256 with canonical JSON
  - Event significance policy interface

- [ ] **Hash Chain Integrity**

  - Each event contains `previousHash` and computed `hash`
  - Genesis events have `previousHash = null`
  - Tamper detection through hash verification
  - Merkle tree for layer hash aggregation

- [ ] **ECS Foundation (Arch ECS)**

  - Simulation world container
  - Base component types
  - Base system architecture
  - Query pattern infrastructure

- [ ] **ArangoDB Integration**

  - Connection management
  - Event collection (`events`)
  - Base entity collections (`worlds`)
  - Repository pattern for persistence

- [ ] **Canonical Time System**

  - `CanonicalTick` struct (absolute, monotonic)
  - Canonical clock interface and implementation
  - Epoch markers for geological/historical eras

- [ ] **Base Event Types**
  - `Genesis` - World creation
  - `EpochStart` - Era begins
  - `EpochEnd` - Era ends
  - `PhaseTransition` - Simulation phase change

#### Should Have

- [ ] Event replay mechanism (rebuild state from events)
- [ ] Snapshot system for performance (save/load world state)
- [ ] Event query API (search events by type, tick, domain)
- [ ] Basic projector interface (event → state)

#### Could Have (Future)

- [ ] Event archival/compression for old events
- [ ] Multi-world support (parallel simulations)
- [ ] Real blockchain anchoring (optional)

### 2.2 Non-Functional Requirements

- **Performance**:

  - Event append: < 10ms per event
  - Hash computation: < 1ms
  - Event query: < 100ms for 10k events

- **Scalability**:

  - Support 10M+ events without degradation
  - Efficient graph queries (< 100ms for 10-generation traversal)

- **Reliability**:

  - Hash chain integrity always verified
  - No data loss on crash (transactional writes)
  - Deterministic replay (same seed → same events)

- **Maintainability**:
  - Clear separation: Contracts (interfaces) vs Plugins (implementations)
  - 80%+ test coverage
  - XML documentation on all public APIs

### 2.3 Constraints

- Must use .NET 9
- Must use Arch ECS for entity-component system
- Must use ArangoDB Community Edition
- Must use SHA256 for hashing (no custom algorithms)
- Must maintain backward compatibility for event schemas (versioning)

---

## 3. User Stories

### Story 1: Initialize World with Genesis Event

**As a** simulation host
**I want** to create a new world with a genesis event
**So that** all subsequent events have a traceable root

**Acceptance Criteria**:

- [ ] Genesis event created with `previousHash = null`
- [ ] World seed is included in genesis payload
- [ ] Genesis hash is computed correctly
- [ ] World record created in ArangoDB `worlds` collection
- [ ] Genesis event stored in ArangoDB `events` collection

---

### Story 2: Emit Domain Events with Hash Chaining

**As a** domain layer (geology, language, etc.)
**I want** to emit events that are automatically hash-chained
**So that** world integrity is maintained without manual tracking

**Acceptance Criteria**:

- [ ] Domain service calls `IEventStore.Append(event)`
- [ ] Event store retrieves previous hash
- [ ] Event hash computed using canonical JSON (sorted keys)
- [ ] Event appended to ArangoDB with correct hash
- [ ] Hash chain verification passes

---

### Story 3: Query Events by Domain and Tick Range

**As a** developer or AI agent
**I want** to query events by domain layer and tick range
**So that** I can understand what happened in a specific era

**Acceptance Criteria**:

- [ ] Query API accepts: `domainLayer`, `tickStart`, `tickEnd`
- [ ] Results returned in chronological order
- [ ] Query completes in < 100ms for 10k events
- [ ] Results include full event payload

---

### Story 4: Verify Hash Chain Integrity

**As a** simulation host
**I want** to verify that the hash chain hasn't been tampered with
**So that** world authenticity is guaranteed

**Acceptance Criteria**:

- [ ] Verification starts from genesis event
- [ ] Each event's hash is recomputed and compared
- [ ] Each event's `previousHash` matches previous event's `hash`
- [ ] Verification returns true/false + first broken event (if any)
- [ ] Performance: < 1 second for 100k events

---

### Story 5: Replay World from Genesis

**As a** simulation host
**I want** to replay all events from genesis to rebuild world state
**So that** I can verify determinism and recover from corruption

**Acceptance Criteria**:

- [ ] Load all events from ArangoDB in order
- [ ] Apply each event to projectors
- [ ] Rebuilt state matches current state
- [ ] Replay is deterministic (same events → same state)
- [ ] Performance: < 5 minutes for 1M events

---

### Story 6: Advance Simulation by Ticks

**As a** simulation host
**I want** to advance the simulation by N ticks
**So that** the world evolves over time

**Acceptance Criteria**:

- [ ] Canonical clock advances by N ticks
- [ ] ECS systems execute in order
- [ ] Events emitted during tick are hash-chained
- [ ] Tick count persisted in world record
- [ ] Performance: > 1000 ticks/second (without domain logic)

---

## 4. Success Criteria

This feature is complete when:

1. ✅ Genesis event can be created with valid hash
2. ✅ Domain events can be emitted and hash-chained
3. ✅ Events can be queried by domain, tick range, type
4. ✅ Hash chain integrity can be verified
5. ✅ World state can be replayed from genesis events
6. ✅ Simulation can advance by ticks using Arch ECS
7. ✅ All tests pass (unit, integration, oracle)
8. ✅ Pre-commit hooks pass
9. ✅ Test coverage >= 80%

### Metrics

- **Event Append Time**: < 10ms (measured)
- **Hash Verification Time**: < 1 second for 100k events (measured)
- **Replay Time**: < 5 minutes for 1M events (measured)
- **Test Coverage**: >= 80% (measured by dotnet test)

---

## 5. Sim-World Integration

### Event Sourcing

**Events to Emit**:

#### `Genesis` Event

```json
{
  "eventType": "Genesis",
  "domainLayer": "World",
  "entityType": "World",
  "entityId": "world_001",
  "tick": 0,
  "payload": {
    "seed": 12345,
    "parameters": {
      "plateCount": 12,
      "speciesCount": 50
    }
  },
  "previousHash": null,
  "hash": "computed_sha256"
}
```

#### `EpochStart` Event

```json
{
  "eventType": "EpochStart",
  "domainLayer": "World",
  "entityType": "Epoch",
  "entityId": "epoch_geological",
  "tick": 0,
  "payload": {
    "epochName": "Geological",
    "description": "Plate tectonics and terrain formation"
  },
  "previousHash": "genesis_hash",
  "hash": "computed_sha256"
}
```

#### `PhaseTransition` Event

```json
{
  "eventType": "PhaseTransition",
  "domainLayer": "World",
  "entityType": "World",
  "entityId": "world_001",
  "tick": 1000000,
  "payload": {
    "fromPhase": "Geological",
    "toPhase": "Biological",
    "reason": "Terrain stable, ready for life"
  },
  "previousHash": "previous_hash",
  "hash": "computed_sha256"
}
```

### Graph Model

**Collections**:

- `worlds` - World root documents

  - Fields: `id`, `seed`, `currentTick`, `currentPhase`, `genesisHash`, `currentHash`

- `events` - WorldEvent documents (hash-chained)
  - Fields: `id`, `schemaVersion`, `tick`, `eventType`, `domainLayer`, `entityType`, `entityId`, `previousHash`, `hash`, `payload`, `causalEventId`, `causalChainId`

**Edges**:

- None yet (will be added by domain layers)

**Indexes**:

- `events`: Index on `tick` (for range queries)
- `events`: Index on `domainLayer` (for filtering)
- `events`: Index on `eventType` (for filtering)
- `events`: Compound index on `tick + domainLayer` (for common queries)

### Domain Layer

- **Layer**: World (layer 1 - root of all causality)
- **Causality**: Genesis event has no cause, all other events trace back to genesis

### Canonical Time

- **Tick Range**: 0 (genesis) to ∞
- **Simulation Phases**:
  - Geological (0 - 1M ticks)
  - Biological (1M - 10M ticks)
  - Cultural (10M - 100M ticks)
  - Political (100M+ ticks)

---

## 6. Edge Cases

### Edge Case 1: Genesis Event Already Exists

**Scenario**: Attempt to create genesis when world already exists

**Handling**:

- Check if world record exists in ArangoDB
- If exists, throw `WorldAlreadyExistsException`
- If creating from existing seed, load existing world instead

---

### Edge Case 2: Hash Chain Break Detected

**Scenario**: Event with mismatched `previousHash` or invalid `hash`

**Handling**:

- Reject event append
- Throw `HashChainIntegrityException` with details
- Log corrupted event for analysis
- Do NOT allow simulation to continue

---

### Edge Case 3: Event with Duplicate Tick in Same Domain

**Scenario**: Two events with same tick in same domain layer

**Handling**:

- Allow (events are ordered by append order, not just tick)
- Use event `id` (GUID) as tiebreaker for ordering
- Document that tick is not a unique constraint

---

### Edge Case 4: Clock Rollback Attempt

**Scenario**: Attempt to set canonical tick to earlier value

**Handling**:

- Reject with `ClockRollbackException`
- Canonical time is strictly monotonic
- Only allow forward progression

---

### Edge Case 5: Replay with Missing Events

**Scenario**: Event chain has gaps (events deleted or lost)

**Handling**:

- Detect gap by checking `previousHash` references
- Throw `IncompleteEventChainException`
- Do NOT allow partial replay (all-or-nothing)

---

## 7. Out of Scope

Explicitly NOT part of this feature:

- **Domain Logic**: No geology, language, species, culture (future features)
- **GPU Compute**: No WebGPU integration yet (future)
- **Multi-Script Language**: Foundation only, language system is separate
- **Voronoi Graphs**: Spatial topology is future feature
- **Climate Simulation**: Domain layer for future
- **UI/Visualization**: Avalonia host is separate feature
- **MCP Server**: API host is separate feature
- **Rule Engine**: Microsoft.RulesEngine integration is future

**Future Enhancements**:

- Event compression/archival for performance
- Multi-world simulation support
- Real blockchain anchoring (optional)
- Event forking ("what-if" timelines)

---

## 8. Dependencies

### Depends On

- ✅ RFC-001: Sim-World Architecture
- ✅ RFC-002: Event Sourcing & Hash Chain
- ✅ RFC-004: Canonical Time & Primordial Language (time portion)
- ✅ Constitution defined

### Blocks

- RFC-005: Traceable Geology & Climate (needs event store)
- RFC-006: Traceable Culture & Politics (needs event store)
- RFC-007: Traceable Species Evolution (needs event store)
- RFC-003: Multi-Script Language Evolution (needs foundation)

---

## 9. Testing Strategy

### Unit Tests

**Test Project**: `SimWorld.Tests.Unit/`

- **Event Store Tests**:

  - Test genesis event creation
  - Test event append with hash chain
  - Test hash computation correctness
  - Test canonical JSON serialization (sorted keys)
  - Test previous hash linking

- **Hash Chain Tests**:

  - Test integrity verification
  - Test tamper detection
  - Test genesis event (null previous hash)
  - Test hash recomputation

- **Canonical Clock Tests**:

  - Test tick advancement
  - Test rollback rejection
  - Test epoch transitions

- **Repository Tests**:
  - Test event persistence (mocked ArangoDB)
  - Test event querying
  - Test world record CRUD

### Integration Tests

**Test Project**: `SimWorld.Tests.Integration/`

- **End-to-End Event Flow**:

  - Create world → emit events → verify in ArangoDB
  - Query events by domain and tick range
  - Verify hash chain across multiple events

- **ArangoDB Integration**:

  - Test connection management
  - Test event persistence
  - Test querying with indexes
  - Test transactions

- **ECS Integration**:
  - Test system execution
  - Test event emission from systems
  - Test tick advancement

### Oracle Tests

**Test Project**: `SimWorld.Tests.Oracle/`

- **Determinism Test**:

  - Create world with seed 12345
  - Emit 1000 events
  - Recreate world with same seed
  - Verify identical event sequence (including hashes)

- **Replay Test**:

  - Create world, emit 10k events
  - Snapshot final state
  - Replay from genesis
  - Verify final state matches snapshot

- **Hash Integrity Test**:
  - Create event chain of 100k events
  - Verify all hashes
  - Mutate one event
  - Verify detection

---

## 10. Open Questions

- [x] ~~Event storage format: Documents or edges?~~ → Documents in `events` collection
- [x] ~~Hash algorithm: SHA256 or Blake2?~~ → SHA256 (standard, well-tested)
- [ ] Event retention policy: Keep all forever or archive old events?
- [ ] Snapshot frequency: Every N ticks or on-demand?
- [ ] Multi-world: Single ArangoDB database or separate databases per world?
- [ ] Event schema versioning: How to handle breaking changes?

---

## Appendix

### References

- [RFC-001: Sim-World Architecture](../../../docs/rfcs/001-sim-world-architecture.md)
- [RFC-002: Event Sourcing & Hash Chain](../../../docs/rfcs/002-event-sourcing-hash-chain.md)
- [Constitution](.specify/memory/constitution.md)
- [Arch ECS](https://github.com/genaray/Arch)
- [ArangoDB Manual](https://www.arangodb.com/docs/)

### Examples

#### Creating a World

```csharp
var worldService = serviceProvider.GetRequiredService<IWorldService>();
var world = await worldService.CreateWorld(new WorldParameters
{
    Seed = 12345,
    PlateCount = 12,
    SpeciesCount = 50
});

// Genesis event automatically emitted
// Hash: SHA256(canonical JSON of genesis event)
```

#### Emitting an Event

```csharp
var eventStore = serviceProvider.GetRequiredService<IEventStore>();

var evt = new WorldEvent
{
    Id = Guid.NewGuid(),
    SchemaVersion = 1,
    Tick = clock.CurrentTick,
    EventType = "PlateUplift",
    DomainLayer = "Geology",
    EntityType = "Plate",
    EntityId = "plate_001",
    Payload = JsonDocument.Parse(@"{""height"": 1000, ""location"": ""45.0,-122.0""}")
};

await eventStore.AppendEvent(evt);
// Hash chain automatically maintained
```

#### Querying Events

```csharp
var events = await eventStore.QueryEvents(new EventQuery
{
    DomainLayer = "Geology",
    TickStart = 0,
    TickEnd = 1000000,
    EventTypes = new[] { "PlateUplift", "PlateCollision" }
});

foreach (var evt in events)
{
    Console.WriteLine($"Tick {evt.Tick}: {evt.EventType}");
}
```

#### Verifying Hash Chain

```csharp
var verifier = serviceProvider.GetRequiredService<IHashChainVerifier>();
var result = await verifier.VerifyIntegrity(worldId);

if (result.IsValid)
{
    Console.WriteLine("Hash chain integrity verified!");
}
else
{
    Console.WriteLine($"CORRUPTION DETECTED at event: {result.FirstCorruptedEventId}");
}
```
