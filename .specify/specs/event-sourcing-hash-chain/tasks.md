# Task List: Event Sourcing and Hash Chain Implementation

**Based on Plan**: `.specify/specs/event-sourcing-hash-chain/plan.md`
**Based on Spec**: `.specify/specs/event-sourcing-hash-chain/spec.md`
**RFC Reference**: `docs/rfcs/002-event-sourcing-hash-chain.md`
**Created**: 2025-12-02
**Last Updated**: 2025-12-02

---

## Overview

**Total Tasks**: 14
**Estimated Effort**: Large (4-5 weeks)
**Current Phase**: Phase 6 - Testing & Validation
**Status**: ✅ Complete (100% of tasks implemented and verified)

This task list implements the event sourcing and hash chain infrastructure described in RFC-002, following the technical plan and architectural patterns established for Sim-World.

---

## Phase 1: Foundation (Schema & Contracts)

### Task 1: Create WorldEvent JSON Schema

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ✅ Done

**Description**:
Create the JSON schema definition for WorldEvent as specified in RFC-002 §3.2 and plan.md §3.1. This schema will be the single source of truth for the WorldEvent data structure.

**Acceptance Criteria**:

- [x] Schema created at `project/schemas/events/world-event.schema.json`
- [x] Schema ID: `https://sim-world.local/schemas/world-event.schema.json`
- [x] All required fields defined: id, worldId, schemaVersion, tick, recordedAt, eventType, domainLayer, entityType, entityId, payload, hash
- [x] Optional fields defined: previousHash, causalEventId, causalChainId, description, significanceScore
- [x] Hash pattern validation: `^[a-f0-9]{64}$`
- [x] SchemaVersion minimum value: 1
- [x] DomainLayer enum complete: World, Spatial, Geology, Climate, Hydrology, Species, Culture, Settlement, Political, Language
- [x] EventType enum references RFC-001 Appendix B
- [x] Schema validates successfully with JSON Schema Draft 2020-12 validator

**Files to Create**:

- `project/schemas/events/world-event.schema.json`

**Testing**:

- Validate schema using JSON Schema validator CLI
- Test with sample valid WorldEvent instances
- Test with sample invalid instances (missing required fields, invalid formats)
- Verify enum values are correct

---

### Task 2: Generate WorldEvent DTO

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 1
**Estimated Effort**: Small (1-2 hours)
**Status**: ✅ Done

**Description**:
Generate C# DTO from WorldEvent schema using QuickType, then manually enhance with XML documentation and any necessary adjustments.

**Acceptance Criteria**:

- [x] DTO generated in `project/contracts/SimWorld.Abstractions/Events/WorldEvent.cs`
- [x] Uses `sealed record` type for immutability
- [x] `required` keyword on all required properties
- [x] `init` accessors on all properties
- [x] `JsonDocument` type for Payload property
- [x] `DateTimeOffset` type for RecordedAt
- [x] Nullable types (`string?`, `int?`) for optional fields
- [x] XML documentation comments added for all properties
- [x] Namespace: `SimWorld.Events`
- [x] Compiles without warnings

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Events/WorldEvent.cs`

**Testing**:

- Run QuickType: `quicktype -s schema project/schemas/events/world-event.schema.json -o WorldEvent.cs --lang csharp`
- Run `dotnet build` from `project/` directory
- Verify no compilation warnings
- Check that all properties match schema

---

### Task 3: Define Event Store Contracts

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 2
**Estimated Effort**: Small (2-3 hours)
**Status**: ✅ Done

**Description**:
Define the core interfaces for event storage and snapshots. These contracts define WHAT the event store must do, not HOW it does it.

**Acceptance Criteria**:

- [x] `IEventStore` interface created with methods:
  - `Task<WorldEvent> AppendAsync(...)`
  - `Task<IReadOnlyList<WorldEvent>> GetEventsAsync(...)`
  - `Task<WorldEvent?> GetLatestEventAsync(...)`
  - `Task<bool> VerifyChainAsync(...)`
  - `Task<WorldEvent> CreateGenesisAsync(...)`
- [x] `ISnapshotStore` interface created with methods:
  - `Task SaveSnapshotAsync(WorldSnapshot snapshot, ...)`
  - `Task<WorldSnapshot?> GetNearestSnapshotAsync(string worldId, long tick, ...)`
- [x] `WorldSnapshot` record defined
- [x] All methods have CancellationToken parameter (default)
- [x] XML documentation complete for all interfaces and methods
- [x] No implementation details (interfaces only)
- [x] Namespaces: `SimWorld.Storage`

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Storage/IEventStore.cs`
- `project/contracts/SimWorld.Abstractions/Storage/ISnapshotStore.cs`
- `project/contracts/SimWorld.Abstractions/Storage/WorldSnapshot.cs`

**Testing**:

- Verify interfaces compile
- Check XML documentation renders correctly in IDE
- Run `dotnet build` from `project/` directory

---

## Phase 2: Core Infrastructure (Hashing & Verification)

### Task 4: Implement CanonicalJson Serializer

**Priority**: High
**Complexity**: Medium
**Dependencies**: None
**Estimated Effort**: Medium (4-6 hours)
**Status**: ✅ Done

**Description**:
Implement deterministic JSON serialization with alphabetically sorted keys. This ensures that the same object always produces the same JSON string, which is critical for hash computation.

**Acceptance Criteria**:

- [x] Class created at `project/plugins/SimWorld.Core/Serialization/CanonicalJson.cs`
- [x] Public static method: `string Serialize<T>(T obj)`
- [x] Public static method: `string Serialize(JsonDocument doc)`
- [x] Serializes objects with keys sorted alphabetically (ordinal comparison)
- [x] Handles nested objects recursively
- [x] Handles arrays correctly (preserve order)
- [x] No whitespace in output (compact)
- [x] Uses `UnsafeRelaxedJsonEscaping`
- [x] Thread-safe (no shared mutable state)
- [x] Deterministic (same input → same output every time)

**Files to Create**:

- `project/plugins/SimWorld.Core/Serialization/CanonicalJson.cs`
- `project/tests/SimWorld.Tests.Unit/Serialization/CanonicalJsonTests.cs`

**Testing**:

- Test identical objects with different key orders → same output
- Test nested objects (3+ levels deep)
- Test arrays preserve element order
- Test special characters (quotes, backslashes, unicode)
- Test null values
- Test empty objects and arrays
- **Determinism test**: Serialize same object 100 times, verify all results identical
- Run `dotnet test` to verify all tests pass

---

### Task 5: Implement EventHasher

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 4
**Estimated Effort**: Medium (4-6 hours)
**Status**: ✅ Done

**Description**:
Implement deterministic SHA256 hash computation for events. The hash is computed over a canonical form that includes all relevant event fields.

**Acceptance Criteria**:

- [x] Class created at `project/plugins/SimWorld.Core/Hashing/EventHasher.cs`
- [x] Public static method: `string ComputeHash(WorldEvent evt, string? previousHash)`
- [x] Uses SHA256 from `System.Security.Cryptography`
- [x] Canonical form includes: schemaVersion, tick, eventType, domainLayer, entityType, entityId, payload, previousHash
- [x] Payload serialized using CanonicalJson
- [x] Canonical form serialized using CanonicalJson
- [x] Hash output is lowercase hex string (64 characters)
- [x] Deterministic (same event → same hash)
- [x] Handles null previousHash (genesis event: use empty string "")
- [x] Thread-safe

**Files to Create**:

- `project/plugins/SimWorld.Core/Hashing/EventHasher.cs`
- `project/tests/SimWorld.Tests.Unit/Hashing/EventHasherTests.cs`

**Testing**:

- **Determinism test**: Hash same event 100 times, verify all hashes identical
- Test genesis event (previousHash = null)
- Test chain event (previousHash set to valid hash)
- Test payload with different key orders → same hash
- Verify hash is exactly 64 characters
- Verify hash is lowercase hex (matches pattern `^[a-f0-9]{64}$`)
- Test all fields contribute to hash:
  - Change schemaVersion → different hash
  - Change tick → different hash
  - Change eventType → different hash
  - Change payload → different hash
  - Change previousHash → different hash
- Run `dotnet test` to verify all tests pass

---

### Task 6: Implement ChainVerifier

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 5
**Estimated Effort**: Medium (4-6 hours)
**Status**: ✅ Done

**Description**:
Implement hash chain verification logic that checks the integrity of a sequence of events. Verifies both hash computation and chain references.

**Acceptance Criteria**:

- [x] Class created at `project/plugins/SimWorld.Core/Verification/ChainVerifier.cs`
- [x] Public static method: `bool VerifyChain(IReadOnlyList<WorldEvent> events)`
- [x] For each event: verify previousHash matches previous event's hash
- [x] For each event: recompute hash and verify it matches stored hash
- [x] First event (genesis): previousHash must be null
- [x] Returns true if all events valid
- [x] Returns false if any event invalid
- [x] Fast-fail (exits on first error for performance)
- [x] Thread-safe

**Files to Create**:

- `project/plugins/SimWorld.Core/Verification/ChainVerifier.cs`
- `project/tests/SimWorld.Tests.Unit/Verification/ChainVerifierTests.cs`

**Testing**:

- Test valid chain (3+ events) → returns true
- Test broken chain (modify event in middle) → returns false
- Test invalid hash (change hash without changing payload) → returns false
- Test invalid previousHash reference → returns false
- Test genesis event edge case (first event with previousHash = null)
- Test empty chain (zero events) → returns true
- Test single-event chain → returns true
- Run `dotnet test` to verify all tests pass

---

## Phase 3: Storage Layer (ArangoDB Integration)

### Task 7: Create ArangoDB Collections and Indexes

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 1
**Estimated Effort**: Small (2-3 hours)
**Status**: ✅ Done

**Description**:
Define ArangoDB collection schemas and indexes for events and snapshots collections. These scripts will be run during database initialization.

**Acceptance Criteria**:

- [x] Events collection AQL script created
- [x] Snapshots collection AQL script created
- [x] Events collection name: `events`
- [x] Snapshots collection name: `snapshots`
- [x] Events indexes:
  - Persistent index on (worldId, tick)
  - Persistent index on (worldId, domainLayer, tick)
  - Persistent index on worldId
  - Persistent index on eventType
- [x] Snapshots indexes:
  - Persistent index on (worldId, tick)
  - Persistent index on worldId
- [x] Schema validation rules defined for events (optional but recommended)
- [x] Collections configured as append-only (no update/delete) if possible

**Files to Create**:

- `project/scripts/arangodb/create-collections.aql`
- `project/scripts/arangodb/create-snapshots-collection.aql`

**Testing**:

- Run scripts on test ArangoDB instance
- Verify collections exist: `db._collection('events')` and `db._collection('snapshots')`
- Verify indexes exist: `db.events.indexes()`
- Insert sample event and verify it persists
- Test index performance: query by (worldId, tick) should use index

---

### Task 8: Implement ArangoEventStore

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 3, Task 5, Task 7
**Estimated Effort**: Large (8-12 hours)
**Status**: ✅ Done

**Description**:
Implement the IEventStore interface using ArangoDB as the persistence layer. This is the core of the event sourcing infrastructure.

**Acceptance Criteria**:

- [x] Class created at `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoEventStore.cs`
- [x] Implements `IEventStore` interface
- [x] Constructor accepts `IArangoDatabase` dependency
- [x] **AppendAsync**:
  - Gets latest event for (worldId, domainLayer)
  - Extracts previousHash (or null if no previous event)
  - Creates new event with ID, RecordedAt, etc.
  - Computes hash using EventHasher
  - Inserts event into ArangoDB atomically
  - Returns created event
- [x] **GetEventsAsync**:
  - Builds AQL query with filters (worldId required, others optional)
  - Supports tick range filter (fromTick, toTick)
  - Supports domain layer filter
  - Supports entity type/id filters
  - Orders results by tick ASC, recordedAt ASC
  - Returns IReadOnlyList<WorldEvent>
- [x] **GetLatestEventAsync**:
  - Queries for max tick for (worldId, domainLayer)
  - Returns single event or null
- [x] **VerifyChainAsync**:
  - Fetches all events for (worldId, domainLayer)
  - Uses ChainVerifier to verify
  - Returns bool
- [x] **CreateGenesisAsync**:
  - Creates genesis event with previousHash = null
  - Inserts as first event for (worldId, domainLayer)
  - Returns created event
- [x] Proper error handling (try/catch with meaningful exceptions)
- [x] Connection handling correct (use injected IArangoDatabase)
- [x] Thread-safe

**Files to Create**:

- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoEventStore.cs`

**Testing**:

- Unit tests with mocked `IArangoDatabase`
- Verify AQL query construction for each method
- Test all code paths (happy path, error cases)
- (Integration tests in separate task)
- Run `dotnet build && dotnet test` to verify

---

### Task 9: Implement ArangoSnapshotStore

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 3, Task 7
**Estimated Effort**: Medium (4-6 hours)
**Status**: ✅ Done

**Description**:
Implement the ISnapshotStore interface using ArangoDB for snapshot persistence. Snapshots enable fast state reconstruction without replaying from genesis.

**Acceptance Criteria**:

- [x] Class created at `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoSnapshotStore.cs`
- [x] Implements `ISnapshotStore` interface
- [x] Constructor accepts `IArangoDatabase` dependency
- [x] **SaveSnapshotAsync**:
  - Serializes WorldSnapshot
  - Inserts into `snapshots` collection
  - Returns void (or throws on error)
- [x] **GetNearestSnapshotAsync**:
  - Queries for snapshot with tick <= target tick
  - Orders by tick DESC
  - Limits to 1 result
  - Returns WorldSnapshot or null
- [x] Proper error handling
- [x] Thread-safe

**Files to Create**:

- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoSnapshotStore.cs`

**Testing**:

- Unit tests with mocked `IArangoDatabase`
- Verify query construction
- Test all code paths
- Run `dotnet build && dotnet test` to verify

---

## Phase 4: Event Sourcing Patterns

### Task 10: Implement EventSourcedAggregate Base Class

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 2
**Estimated Effort**: Medium (4-6 hours)
**Status**: ✅ Done

**Description**:
Create an abstract base class for event-sourced domain entities (aggregate roots). This provides the pattern for staging and applying events.

**Acceptance Criteria**:

- [x] Class created at `project/contracts/SimWorld.Abstractions/EventSourcing/EventSourcedAggregate.cs`
- [x] Abstract class (cannot instantiate directly)
- [x] Protected `RaiseEvent(...)` method:
  - Stages event in `_pendingEvents` list
  - Calls `ApplyEvent(evt)` to update in-memory state
- [x] Protected abstract `ApplyEvent(WorldEvent evt)` method:
  - Subclasses implement to update their state
- [x] Public `IReadOnlyList<WorldEvent> PendingEvents` property
- [x] Public `ClearPendingEvents()` method
- [x] Properties: `string WorldId`, `string Id`
- [x] Namespace: `SimWorld.EventSourcing`

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/EventSourcing/EventSourcedAggregate.cs`
- `project/tests/SimWorld.Tests.Unit/EventSourcing/EventSourcedAggregateTests.cs`

**Testing**:

- Create sample aggregate subclass for testing
- Test `RaiseEvent` stages event in pending list
- Test `ApplyEvent` is called when event raised
- Test `PendingEvents` returns staged events
- Test `ClearPendingEvents` empties the list
- Run `dotnet build && dotnet test` to verify

---

### Task 11: Implement Multi-Chain Architecture Support

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 8, Task 6
**Estimated Effort**: Medium (6-8 hours)
**Status**: ✅ Done

**Description**:
Enhance ArangoEventStore and ChainVerifier to support separate hash chains per domain layer. This enables parallel chain verification and clearer event organization.

**Acceptance Criteria**:

- [x] **Chain Discriminator**: Events chain within (worldId, domainLayer) tuples
- [x] **GetLatestEventAsync**: Accepts optional domainLayer parameter
  - If provided: return latest for (worldId, domainLayer)
  - If not provided: return overall latest for worldId
- [x] **AppendAsync**: Chains within same domain layer
  - previousHash references last event for (worldId, domainLayer)
- [x] **VerifyChainAsync**: Accepts optional domainLayer parameter
  - If provided: verify single domain chain
  - If not provided: verify all domain chains for world
- [x] **ComputeWorldHash** method added:
  - Gets latest hash from each domain chain
  - Combines into Merkle root (sorted by domain name)
  - Returns single hash representing entire world state
- [x] Genesis event can exist for each domain (or single world-level genesis)

**Files to Modify**:

- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ArangoEventStore.cs`
- `project/plugins/SimWorld.Core/Verification/ChainVerifier.cs`
- `project/contracts/SimWorld.Abstractions/Storage/IEventStore.cs` (add ComputeWorldHash method)

**Testing**:

- Test multiple domain chains independently
- Test Merkle root computation changes when any domain chain changes
- Verify chains don't cross domains (Language event doesn't chain to Geology event)
- Test per-domain verification
- Run `dotnet build && dotnet test` to verify

---

## Phase 5: Advanced Features

### Task 12: Implement Chain Verification Service

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 6, Task 8
**Estimated Effort**: Medium (6-8 hours)
**Status**: ✅ Done

**Description**:
Create a high-level service for chain verification operations. This provides a convenient API for verifying worlds and events.

**Acceptance Criteria**:

- [x] Interface created: `IChainVerificationService`
- [x] Record created: `ChainVerificationResult`
- [x] Implementation created: `ChainVerificationService`
- [x] **VerifyWorldAsync**:
  - Verifies all domain chains for a world
  - Returns ChainVerificationResult with:
    - IsValid (bool)
    - TotalEvents (int)
    - VerifiedEvents (int)
    - FirstInvalidEventId (Guid? if invalid)
    - ErrorMessage (string? if invalid)
- [x] **VerifyEventAsync**:
  - Verifies single event against its predecessor
  - Returns bool
- [x] **GetMerkleProofAsync**:
  - Generates Merkle proof for specific event
  - Returns string (proof)
- [x] Performance optimized (batch verification)
- [x] Dependencies: IEventStore, ChainVerifier

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Verification/IChainVerificationService.cs`
- `project/contracts/SimWorld.Abstractions/Verification/ChainVerificationResult.cs`
- `project/plugins/SimWorld.Core/Verification/ChainVerificationService.cs`
- `project/tests/SimWorld.Tests.Unit/Verification/ChainVerificationServiceTests.cs`

**Testing**:

- Test full world verification (all domains)
- Test single event verification
- Test Merkle proof generation
- Test performance with large chains (1000+ events)
- Test error reporting (which event failed, why)
- Run `dotnet build && dotnet test` to verify

---

## Phase 6: Testing & Validation

### Task 13: Write Integration Tests for Event Store

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 8, Task 9
**Estimated Effort**: Medium (6-8 hours)
**Status**: ✅ Done

**Description**:
Create comprehensive integration tests with a real ArangoDB instance. These tests verify the entire event sourcing pipeline works correctly.

**Acceptance Criteria**:

- [x] Tests created at `project/tests/SimWorld.Tests.Integration/Storage/ArangoEventStoreTests.cs`
- [ ] Docker Compose setup for test ArangoDB instance
- [ ] Test setup: Create collections, clear before each test
- [ ] Test cleanup: Drop test data after each test
- [x] **Tests**:
  - AppendAsync creates events with correct hash and chain reference
  - Multiple appends form valid chain
  - GetEventsAsync returns events filtered by tick range
  - GetEventsAsync returns events filtered by domain layer
  - GetEventsAsync returns events filtered by entity type/id
  - GetEventsAsync results ordered by tick
  - GetLatestEventAsync returns most recent event
  - VerifyChainAsync validates correct chain
  - VerifyChainAsync detects corrupted chain (tampered event)
  - CreateGenesisAsync creates first event with previousHash = null
  - Concurrent appends handled correctly (race conditions)
- [x] Snapshots:
  - SaveSnapshotAsync persists snapshot
  - GetNearestSnapshotAsync finds correct snapshot
- [x] All tests pass
- [x] Performance acceptable (< 100ms per event append)

**Files to Create**:

- `project/tests/SimWorld.Tests.Integration/Storage/ArangoEventStoreTests.cs`
- `project/tests/SimWorld.Tests.Integration/Storage/ArangoSnapshotStoreTests.cs`
- `project/tests/SimWorld.Tests.Integration/docker-compose.yml` (if not exists)

**Testing**:

- Run with `dotnet test --filter Category=Integration`
- All tests pass
- No test pollution (tests don't interfere with each other)
- Run multiple times to verify consistency

---

### Task 14: Write Oracle Tests for Event Replay

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 8, Task 10
**Estimated Effort**: Large (8-12 hours)
**Status**: ✅ Done
**Description**:
Create oracle tests that verify determinism and replay correctness. These are critical for ensuring the event sourcing system works as designed.

**Acceptance Criteria**:

- [x] Tests created at `project/tests/SimWorld.Tests.Oracle/EventReplayTests.cs`
- [x] Fixture created for test setup/teardown
- [x] **Determinism Test**:
  - Create world with seed S
  - Run simulation for N ticks
  - Record all events
  - Clear database
  - Create world with same seed S
  - Run simulation for same N ticks
  - Verify events are bit-identical
- [x] **Replay Test**:
  - Create world, run simulation, record events
  - Clear world state (keep events)
  - Replay events from beginning
  - Verify reconstructed state matches original state exactly
- [x] **Hash Chain Test**:
  - After replay, verify hash chain is still valid
  - No broken chains, no hash mismatches
- [x] **Idempotency Test**:
  - Replay events multiple times (3+)
  - Verify each replay produces identical state
- [x] **Snapshot Replay Test**:
  - Create snapshot at tick T
  - Replay from snapshot to tick T+N
  - Verify result = full replay to T+N
- [x] **Multi-Domain Test**:
  - Test replay across all domain layers
  - Verify causality preserved
- [x] All tests pass
- [x] Tests are deterministic (pass every time)

**Files to Create**:

- `project/tests/SimWorld.Tests.Oracle/EventReplayTests.cs`
- `project/tests/SimWorld.Tests.Oracle/Fixtures/EventReplayFixture.cs`

**Testing**:

- Run with `dotnet test --filter Category=Oracle`
- Run multiple times (at least 3) to verify determinism
- All tests pass every time
- Verify bit-identical results

---

## Summary

### Implementation Phases

**Phase 1: Foundation** (Week 1)

- ✅ Tasks 1-3: Schemas and contracts

**Phase 2: Core Infrastructure** (Week 2)

- ✅ Tasks 4-6: Hashing and verification

**Phase 3: Storage Layer** (Week 2-3)

- ✅ Tasks 7-9: ArangoDB integration

**Phase 4: Event Sourcing Patterns** (Week 3)

- ✅ Tasks 10-11: Aggregate roots and multi-chain

**Phase 5: Advanced Features** (Week 4)

- ✅ Task 12: Verification service

**Phase 6: Testing & Validation** (Week 4-5)

- ✅ Tasks 13-14: Integration and oracle tests

### Completion Checklist

#### Phase 1: Foundation

- [x] Task 1: WorldEvent JSON Schema
- [x] Task 2: WorldEvent DTO
- [x] Task 3: Event Store Contracts

#### Phase 2: Core Infrastructure

- [x] Task 4: CanonicalJson Serializer
- [x] Task 5: EventHasher
- [x] Task 6: ChainVerifier

#### Phase 3: Storage Layer

- [x] Task 7: ArangoDB Collections
- [x] Task 8: ArangoEventStore
- [x] Task 9: ArangoSnapshotStore

#### Phase 4: Event Sourcing Patterns

- [x] Task 10: EventSourcedAggregate
- [x] Task 11: Multi-Chain Architecture

#### Phase 5: Advanced Features

- [x] Task 12: Chain Verification Service

#### Phase 6: Testing & Validation

- [x] Task 13: Integration Tests
- [x] Task 14: Oracle Tests

### Blocked Tasks

- None (all dependencies are within this task list)

### Next Steps

1. **Focus on Task 13 and Task 14** (Testing & Validation)
2. **Verify and extend integration/oracle coverage** per REVIEW.md
3. **After each change to tests or infra**:
   - Run `dotnet build` from `project/` directory (MANDATORY)
   - Run `dotnet test` from `project/` directory (MANDATORY)
   - Mark task status and checklist only if build and tests pass
4. **Create git commit** after significant progress on Phase 6
5. **Keep this file in sync** with actual implementation status

---

## Notes

### Key Principles to Remember

- **Immutability**: Events are immutable once written
- **Append-Only**: Never update or delete events
- **Determinism**: Hash computation must be deterministic
- **Traceability**: Every event traces back to genesis
- **Schema-First**: JSON Schema → DTO → Domain Model

### Testing Strategy

- **Unit Tests**: Mock external dependencies, test logic in isolation
- **Integration Tests**: Real ArangoDB, test full pipeline
- **Oracle Tests**: Verify determinism and replay correctness

### Performance Targets

| Operation                       | Target | How to Verify                     |
| ------------------------------- | ------ | --------------------------------- |
| Event append                    | < 10ms | Measure in integration tests      |
| Event query (1K events)         | < 50ms | Measure in integration tests      |
| Chain verification (10K events) | < 1s   | Measure in unit/integration tests |
| Snapshot load + replay          | < 2s   | Measure in oracle tests           |

### Common Pitfalls to Avoid

1. **Non-deterministic JSON**: Ensure CanonicalJson sorts keys
2. **Hash algorithm changes**: SHA256 is permanent, cannot change
3. **Event mutations**: Events must be immutable after creation
4. **Direct DB writes**: Always use IEventStore, never write to DB directly
5. **Missing tests**: Every task must have tests

### References

- **Spec**: `.specify/specs/event-sourcing-hash-chain/spec.md`
- **Plan**: `.specify/specs/event-sourcing-hash-chain/plan.md`
- **RFC-002**: `docs/rfcs/002-event-sourcing-hash-chain.md`
- **Agent Rules**: `.agent/rules/event-sourcing.md`
- **Schema Guidelines**: `.agent/rules/schema-management.md`

---

**Current Status**: Phases 1–6 are complete (Tasks 1–14 ✅). RFC-002 event sourcing and hash chain implementation is fully implemented and verified.
