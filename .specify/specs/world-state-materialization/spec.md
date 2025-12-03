# Specification: World State Materialization & Snapshots

**Status**: Draft
**Author**: AI Agent (from RFC-009)
**RFC Reference**: [RFC-009](../../../docs/rfcs/009-world-state-materialization.md)
**Created**: 2025-12-02
**Last Updated**: 2025-12-02

---

## 1. Feature Overview

### What is Being Built?

A **World State Materialization System** that transforms append-only events (from RFC-002) into queryable current-state views, with snapshot capabilities for efficient time travel and state reconstruction.

Key capabilities:

1. **Projectors** - Transform events into materialized views
2. **Snapshots** - Periodic full-state captures for fast reconstruction
3. **Time Travel** - Reconstruct world state at any historical tick
4. **Incremental Updates** - Efficient state updates as new events arrive
5. **Verification** - Hash-based consistency checks between events and state

### Why is it Needed?

Event sourcing (RFC-002) stores **events**, not current state. While this provides complete history and integrity, most user queries need **current state**:

- "What is the current population of Rivendell?"
- "Which cultures border the Mountain Kingdom?"
- "Show all living species in the Tropical biome"
- "What languages are spoken in this region?"

Without materialization, every query would require replaying millions of events from genesis. Snapshots enable efficient time travel by reducing replay overhead.

### Who Will Use It?

| User                  | Usage                                                     |
| --------------------- | --------------------------------------------------------- |
| **End Users**         | Query current world state (populations, borders, species) |
| **AI Agents**         | Access materialized views for world analysis              |
| **Developers**        | Debug world state, verify event integrity                 |
| **Time Travel UI**    | Reconstruct historical states for visualization           |
| **Simulation Engine** | Efficient catch-up after restart                          |

---

## 2. Requirements

### 2.1 Functional Requirements

#### Must Have

- [ ] **REQ-1**: Projector interface that transforms events into materialized state
- [ ] **REQ-2**: Projector implementations for all domain layers (Settlement, Species, Language, Culture, etc.)
- [ ] **REQ-3**: Projection context for state CRUD operations
- [ ] **REQ-4**: Snapshot creation with configurable policies (tick interval, event count, force events)
- [ ] **REQ-5**: Snapshot storage with compression (Brotli)
- [ ] **REQ-6**: State reconstruction service (load snapshot + replay events to target tick)
- [ ] **REQ-7**: Incremental/live projection as events arrive
- [ ] **REQ-8**: Projection checkpoints to track progress
- [ ] **REQ-9**: Layer-ordered projection execution (per RFC-010 causality rules)
- [ ] **REQ-10**: State verification via collection hashes

#### Should Have

- [ ] **REQ-11**: Batch projection for efficient bulk processing
- [ ] **REQ-12**: Parallel projection for independent layers
- [ ] **REQ-13**: Incremental snapshots (changes since last snapshot)
- [ ] **REQ-14**: Layer-specific snapshots for targeted reconstruction
- [ ] **REQ-15**: Consistency checker for cross-domain validation

#### Could Have (Future)

- [ ] **REQ-16**: Snapshot pruning/retention policies
- [ ] **REQ-17**: Distributed projection across nodes
- [ ] **REQ-18**: Real-time streaming of projection updates
- [ ] **REQ-19**: Snapshot diff visualization

### 2.2 Non-Functional Requirements

- **Performance**:

  - Snapshot loading < 5 seconds for 1M entities
  - Event replay rate > 10,000 events/second
  - Single event projection < 10ms

- **Scalability**:

  - Handle 10M+ events per world
  - Support 100K+ entities per collection
  - Snapshot compression ratio > 5:1

- **Reliability**:

  - Atomic snapshot writes (no partial snapshots)
  - Crash recovery via checkpoints
  - Hash verification on snapshot load

- **Maintainability**:
  - New projector = new domain layer support
  - Configurable snapshot policies via JSON
  - Observable projection progress

### 2.3 Constraints

- Must integrate with existing event sourcing system (RFC-002)
- Must respect canonical layer order (RFC-010)
- Must maintain hash chain integrity (RFC-002)
- Must use ArangoDB for materialized state storage
- Must use existing `WorldEvent` structure
- Must support `CanonicalTick` time model (RFC-004)

---

## 3. User Stories

### Story 1: Query Current State

**As a** UI developer
**I want** to query the current population of a settlement
**So that** I can display it without replaying events

**Acceptance Criteria**:

- [ ] Settlement state is immediately queryable after event projection
- [ ] Query returns current population, status, culture, region
- [ ] Query time < 100ms for single entity lookup

---

### Story 2: Time Travel

**As a** world historian
**I want** to view the world as it was 1 million ticks ago
**So that** I can understand historical changes

**Acceptance Criteria**:

- [ ] Can specify target tick for reconstruction
- [ ] System finds nearest snapshot ≤ target tick
- [ ] Replays events from snapshot to target tick
- [ ] Returns read-only state accessor for target tick
- [ ] Reconstruction time < 30 seconds for 100K events

---

### Story 3: Automatic Snapshots

**As a** system administrator
**I want** snapshots taken automatically based on configurable policies
**So that** reconstruction time remains bounded

**Acceptance Criteria**:

- [ ] Snapshot taken every N events (configurable, default 10,000)
- [ ] Snapshot taken every N ticks (configurable, default 1,000,000)
- [ ] Snapshot forced on specific events (EpochEnd, Cataclysm)
- [ ] Snapshot includes hash of last event for verification

---

### Story 4: Projection Catch-up

**As a** simulation engine
**I want** to catch up projections after a restart
**So that** materialized state is consistent with events

**Acceptance Criteria**:

- [ ] System detects last processed event from checkpoint
- [ ] Replays all events since checkpoint
- [ ] Updates checkpoint after each batch
- [ ] Handles interruption gracefully (idempotent replay)

---

### Story 5: Verify State Integrity

**As a** developer
**I want** to verify that materialized state matches event replay
**So that** I can detect corruption or bugs

**Acceptance Criteria**:

- [ ] Can compute hash of any collection's current state
- [ ] Can verify hash matches expected value from snapshot
- [ ] Can run full consistency check across all collections
- [ ] Reports discrepancies with details

---

## 4. Success Criteria

This feature is complete when:

1. **All domain layers have projectors**: Settlement, Species, Language, Culture, State, Region, etc.
2. **Snapshots work end-to-end**: Create, store, load, verify
3. **Time travel is functional**: Reconstruct any tick within 30 seconds
4. **Live projection works**: Events immediately reflected in state
5. **Verification passes**: 100% hash consistency after replay
6. **Performance targets met**: Per non-functional requirements

### Metrics

| Metric                    | Target               | How to Measure       |
| ------------------------- | -------------------- | -------------------- |
| Snapshot load time        | < 5s for 1M entities | Benchmark test       |
| Event replay rate         | > 10K/s              | Benchmark test       |
| Single projection latency | < 10ms               | Unit test timing     |
| Compression ratio         | > 5:1                | Snapshot size vs raw |
| Hash consistency          | 100%                 | Oracle replay test   |

---

## 5. Sim-World Integration

### Event Sourcing

**Events Consumed** (projected into state):

- `SettlementFounded` - Creates settlement document
- `PopulationGrowth` / `PopulationDecline` - Updates population
- `SettlementDestroyed` - Marks settlement inactive
- `Speciation` - Creates species document
- `Extinction` - Marks species extinct
- `SoundShift` - Updates language phonology
- `LexemeCreated` - Adds lexeme to language
- `CultureFounded` - Creates culture document
- `StateFounded` - Creates state document
- And all other domain events...

**Events Emitted** (for observability):

- `SnapshotCreated` - When snapshot is taken
- `ProjectionCompleted` - When catch-up finishes

### Graph Model

**Materialized Collections**:

- `settlements` - Current settlement state
- `species` - Current species state
- `languages` - Current language state
- `lexemes` - Current lexeme state
- `cultures` - Current culture state
- `states` - Current state (political) state
- `regions` - Current region state

**Supporting Collections**:

- `snapshots` - Snapshot metadata
- `projection_checkpoints` - Projector progress

**Edges** (not directly managed by projection, but referenced):

- `evolves_from`, `derived_from`, `belongs_to`, etc.

### Domain Layer

- **Layers Affected**: All (Settlement, Species, Language, Culture, Political, Spatial, Geology, Climate, Hydrology)
- **Layer Order**: Projectors execute in RFC-010 order:
  1. World → 2. Spatial → 3. Geology → 4. Climate → 5. Hydrology → 6. Species → 7. Culture → 8. Settlement → 9. Political → 10. Language

### Canonical Time

- **Tick Reference**: All projections track `CanonicalTick` for state versioning
- **Snapshot Tick**: Each snapshot records the tick at which it was taken
- **Checkpoint Tick**: Each projector tracks last processed tick

---

## 6. Edge Cases

1. **Empty Event Stream**

   - **Scenario**: World with no events after genesis
   - **Handling**: Projectors handle empty stream gracefully, return empty collections

2. **Corrupt Snapshot**

   - **Scenario**: Snapshot file corrupted or hash mismatch
   - **Handling**: Fall back to previous snapshot or full replay from genesis

3. **Missing Projector**

   - **Scenario**: Event type has no registered projector
   - **Handling**: Log warning, skip event (don't fail), track unhandled events

4. **Out-of-Order Events**

   - **Scenario**: Events arrive out of tick order
   - **Handling**: Reject or buffer for reordering (policy decision)

5. **Interrupted Snapshot**

   - **Scenario**: System crashes during snapshot write
   - **Handling**: Atomic writes prevent partial snapshots, retry on next opportunity

6. **Referenced Entity Missing**

   - **Scenario**: Event references entity not yet projected (race condition)
   - **Handling**: Layer ordering prevents this; log error if it occurs

7. **Very Old Target Tick**
   - **Scenario**: Request to reconstruct tick older than all snapshots
   - **Handling**: Full replay from genesis (slow but correct)

---

## 7. Out of Scope

Explicitly NOT part of this feature:

- **Event Store Implementation** - Covered by RFC-002
- **Hash Chain Implementation** - Covered by RFC-002
- **Graph Edge Management** - Edges are managed by domain event handlers, not projectors
- **UI for Time Travel** - Separate feature consuming this API
- **Distributed Projection** - Future enhancement
- **Real-time Streaming** - Future enhancement (consider SignalR/WebSocket layer)
- **Snapshot Pruning** - Future enhancement (retention policies)

---

## 8. Dependencies

### Depends On

| Dependency | Type           | Description                                   |
| ---------- | -------------- | --------------------------------------------- |
| RFC-001    | Architecture   | Overall system design                         |
| RFC-002    | Foundation     | Event sourcing, hash chain, `WorldEvent`      |
| RFC-004    | Foundation     | `CanonicalTick` time model                    |
| RFC-008    | Related        | Region state materialization patterns         |
| RFC-010    | Ordering       | Cross-layer causality for projection order    |
| RFC-011    | Versioning     | Schema versioning for projector compatibility |
| ArangoDB   | Infrastructure | Materialized state storage                    |

### Blocks

| Blocked              | Description                       |
| -------------------- | --------------------------------- |
| Time Travel UI       | Needs reconstruction API          |
| Historical Analytics | Needs query access to past states |
| Debugging Tools      | Needs state verification API      |

---

## 9. Testing Strategy

### Unit Tests

- **Projector logic**: Test each projector with mock context
- **Snapshot serialization**: Test compress/decompress roundtrip
- **Policy evaluation**: Test snapshot policies with various inputs
- **Hash computation**: Test collection hash is deterministic

### Integration Tests

- **End-to-end projection**: Events → projector → ArangoDB
- **Snapshot lifecycle**: Create → store → load → verify
- **Catch-up**: Checkpoint → replay → updated state
- **Multi-layer projection**: Verify layer order is respected

### Oracle Tests

- **Determinism**: Same events → same materialized state
- **Replay consistency**: Live projection state == replay state
- **Hash verification**: Collection hashes match after reconstruction
- **Time travel accuracy**: State at tick T matches historical truth

### Performance Tests

- **Replay throughput**: Measure events/second
- **Snapshot size**: Measure compression ratio
- **Reconstruction time**: Measure time to reach target tick
- **Single projection latency**: Measure individual event processing

---

## 10. Open Questions

1. **Snapshot Storage Location**: File system vs object storage vs embedded in ArangoDB?

   - _Leaning_: File system for simplicity, object storage for cloud deployments

2. **Parallel Projection Granularity**: Project by layer or by entity type?

   - _Leaning_: By layer, respecting causality order within layer

3. **Checkpoint Persistence**: Per-projector or global checkpoint?

   - _Leaning_: Per-projector for fine-grained recovery

4. **Incremental Snapshot Format**: Delta encoding or full documents with version filter?

   - _Leaning_: Full documents initially, delta encoding as optimization

5. **Unhandled Event Policy**: Skip and log, or fail fast?
   - _Leaning_: Skip and log to allow forward compatibility

---

## 11. Glossary

| Term                  | Definition                                                 |
| --------------------- | ---------------------------------------------------------- |
| **Projector**         | Component that transforms events into materialized state   |
| **Projection**        | The process of applying events to update state             |
| **Materialized View** | Current state derived from events, stored for fast queries |
| **Snapshot**          | Full capture of world state at a specific tick             |
| **Checkpoint**        | Progress marker for projection (last processed tick/hash)  |
| **Reconstruction**    | Process of rebuilding state from snapshot + event replay   |
| **Time Travel**       | Reconstructing historical state at arbitrary tick          |
