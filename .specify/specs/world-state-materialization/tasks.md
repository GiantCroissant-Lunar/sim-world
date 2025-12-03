# Task List: World State Materialization & Snapshots

**Based on Plan**: [plan.md](./plan.md)
**Based on Spec**: [spec.md](./spec.md)
**RFC Reference**: [RFC-009](../../../docs/rfcs/009-world-state-materialization.md)
**Created**: 2025-12-02
**Last Updated**: 2025-12-02

---

## Overview

**Total Tasks**: 25
**Estimated Effort**: Large
**Current Phase**: Phase 1 - Core Contracts

---

## Phase 1: Core Contracts

### Task 1.1: Create Projector Contracts

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small
**Status**: ✅ Completed

#### Description

Define the core interfaces for event projection: `IEventProjector`, `IProjectionContext`, and supporting types.

#### Acceptance Criteria

- [ ] `IEventProjector` interface with `HandledEventTypes`, `DomainLayer`, `ApplyAsync`, `RebuildAsync`
- [ ] `IProjectionContext` interface with `WorldId`, `CurrentTick`, `GetAsync`, `UpsertAsync`, `DeleteAsync`
- [ ] XML documentation on all public members
- [ ] No external dependencies (pure C#)

#### Files to Create

- `project/contracts/SimWorld.Core.Events/Materialization/IEventProjector.cs`
- `project/contracts/SimWorld.Core.Events/Materialization/IProjectionContext.cs`

#### Testing

- Compiles without warnings
- Interfaces are implementable

---

### Task 1.2: Create Snapshot Contracts

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small
**Status**: ✅ Completed

#### Description

Define interfaces and models for snapshot storage and management.

#### Acceptance Criteria

- [ ] `ISnapshotStore` interface with `SaveSnapshotAsync`, `GetNearestSnapshotAsync`, `LoadSnapshotAsync`, `ListSnapshotsAsync`
- [ ] `ISnapshotPolicy` interface with `ShouldSnapshot` method
- [ ] `WorldSnapshot` record with all metadata fields
- [ ] `ProjectionCheckpoint` record for tracking projector progress
- [ ] `SnapshotType` enum (Full, Incremental, LayerSpecific)

#### Files to Create

- `project/contracts/SimWorld.Core.Events/Materialization/ISnapshotStore.cs`
- `project/contracts/SimWorld.Core.Events/Materialization/ISnapshotPolicy.cs`
- `project/contracts/SimWorld.Core.Events/Materialization/Models/WorldSnapshot.cs`
- `project/contracts/SimWorld.Core.Events/Materialization/Models/ProjectionCheckpoint.cs`
- `project/contracts/SimWorld.Core.Events/Materialization/Models/SnapshotType.cs`

#### Testing

- Compiles without warnings
- Records have proper init-only properties

---

### Task 1.3: Create Reconstruction Contracts

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small
**Status**: ✅ Completed

#### Description

Define interfaces for time travel and state reconstruction.

#### Acceptance Criteria

- [ ] `IWorldStateReconstructor` interface with `ReconstructAtTickAsync`, `VerifyStateIntegrityAsync`
- [ ] `IWorldStateReader` interface with read-only state access
- [ ] `ReconstructedWorld` record with state reader and metadata
- [ ] `ReconstructionOptions` record with layer filtering, verification settings

#### Files to Create

- `project/contracts/SimWorld.Core.Events/Materialization/IWorldStateReconstructor.cs`
- `project/contracts/SimWorld.Core.Events/Materialization/IWorldStateReader.cs`
- `project/contracts/SimWorld.Core.Events/Materialization/Models/ReconstructedWorld.cs`
- `project/contracts/SimWorld.Core.Events/Materialization/Models/ReconstructionOptions.cs`

#### Testing

- Compiles without warnings
- Interfaces cover all RFC-009 reconstruction scenarios

---

### Task 1.4: Create Verification Contracts

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small
**Status**: ✅ Completed

#### Description

Define interfaces for state verification and consistency checking.

#### Acceptance Criteria

- [ ] `IStateVerifier` interface with `ComputeCollectionHashAsync`, `VerifyReplayConsistencyAsync`
- [ ] `VerificationResult` record with success status and errors
- [ ] `ConsistencyReport` record with errors and warnings lists

#### Files to Create

- `project/contracts/SimWorld.Core.Events/Materialization/IStateVerifier.cs`
- `project/contracts/SimWorld.Core.Events/Materialization/Models/VerificationResult.cs`
- `project/contracts/SimWorld.Core.Events/Materialization/Models/ConsistencyReport.cs`

#### Testing

- Compiles without warnings

---

### Task 1.5: Create JSON Schemas for Snapshot Metadata

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: Task 1.2
**Estimated Effort**: Small
**Status**: ✅ Completed

#### Description

Define JSON schemas for snapshot metadata to enable schema-first development.

#### Acceptance Criteria

- [ ] `world-snapshot.schema.json` matching `WorldSnapshot` record
- [ ] `projection-checkpoint.schema.json` matching `ProjectionCheckpoint` record
- [ ] Schemas validate with JSON Schema draft-07
- [ ] DTOs can be generated via QuickType

#### Files to Create

- `project/schemas/materialization/world-snapshot.schema.json`
- `project/schemas/materialization/projection-checkpoint.schema.json`

#### Testing

- Validate schemas with JSON Schema validator
- Generate DTOs with QuickType

---

## Phase 2: Projection Engine

### Task 2.1: Implement ProjectionContext

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 1.1
**Estimated Effort**: Medium
**Status**: ✅ Completed

#### Description

Implement the projection context that wraps ArangoDB operations.

#### Acceptance Criteria

- [ ] Implements `IProjectionContext`
- [ ] Wraps ArangoDB document operations (get, upsert, delete)
- [ ] Handles connection errors gracefully
- [ ] Thread-safe for concurrent operations
- [ ] Supports transaction boundaries

#### Files to Create

- `project/plugins/SimWorld.Infrastructure.Materialization/ProjectionContext.cs`
- `project/tests/SimWorld.Infrastructure.Materialization.Tests/ProjectionContextTests.cs`

#### Testing

- Unit tests with mocked ArangoDB client
- Integration tests with real ArangoDB

---

### Task 2.2: Implement LiveProjectionService

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 2.1
**Estimated Effort**: Large
**Status**: ✅ Completed

#### Description

Implement the service that processes events as they arrive and updates materialized state.

#### Acceptance Criteria

- [ ] Routes events to appropriate projectors based on event type
- [ ] Executes projectors in layer order (RFC-010)
- [ ] Updates checkpoints after successful projection
- [ ] Handles errors gracefully (log and skip or retry)
- [ ] Supports catch-up from checkpoint

#### Files to Create

- `project/plugins/SimWorld.Infrastructure.Materialization/LiveProjectionService.cs`
- `project/tests/SimWorld.Infrastructure.Materialization.Tests/LiveProjectionServiceTests.cs`

#### Testing

- Unit tests with mock projectors
- Test layer ordering
- Test checkpoint updates
- Test error handling

---

### Task 2.3: Implement CheckpointManager

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 1.2, Task 2.1
**Estimated Effort**: Small
**Status**: ✅ Completed

#### Description

Implement checkpoint management for tracking projector progress.

#### Acceptance Criteria

- [ ] Get checkpoint for projector/world combination
- [ ] Update checkpoint atomically
- [ ] Handle missing checkpoints (first run)
- [ ] Store in ArangoDB `projection_checkpoints` collection

#### Files to Create

- `project/plugins/SimWorld.Infrastructure.Materialization/CheckpointManager.cs`
- `project/tests/SimWorld.Infrastructure.Materialization.Tests/CheckpointManagerTests.cs`

#### Testing

- Unit tests for checkpoint CRUD
- Integration tests with ArangoDB

---

### Task 2.4: Implement BatchProjector

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 2.2
**Estimated Effort**: Medium
**Status**: ✅ Completed

#### Description

Implement batch processing for efficient bulk event projection.

#### Acceptance Criteria

- [ ] Process events in configurable batch sizes
- [ ] Group operations by collection for bulk upserts
- [ ] Maintain ordering guarantees within batch
- [ ] Checkpoint after each batch

#### Files to Create

- `project/plugins/SimWorld.Infrastructure.Materialization/BatchProjector.cs`
- `project/tests/SimWorld.Infrastructure.Materialization.Tests/BatchProjectorTests.cs`

#### Testing

- Unit tests for batching logic
- Performance tests for throughput

---

## Phase 3: Snapshot System

### Task 3.1: Implement SnapshotCompressor

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 1.2
**Estimated Effort**: Small
**Status**: ✅ Completed

#### Description

Implement Brotli compression for snapshot data.

#### Acceptance Criteria

- [ ] Compress stream to Brotli format
- [ ] Decompress Brotli stream
- [ ] Configurable compression level
- [ ] Measure and log compression ratio

#### Files to Create

- `project/plugins/SimWorld.Infrastructure.Materialization/Snapshots/SnapshotCompressor.cs`
- `project/tests/SimWorld.Infrastructure.Materialization.Tests/Snapshots/SnapshotCompressorTests.cs`

#### Testing

- Roundtrip compress/decompress test
- Test with various data sizes
- Verify compression ratio > 5:1 for typical data

---

### Task 3.2: Implement FileSnapshotStore

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 3.1, Task 1.2
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Implement file system-based snapshot storage.

#### Acceptance Criteria

- [ ] Implements `ISnapshotStore`
- [ ] Store snapshots in structured directory layout
- [ ] Atomic writes (write to temp, then rename)
- [ ] Store metadata separately from data
- [ ] List snapshots sorted by tick

#### Files to Create

- `project/plugins/SimWorld.Infrastructure.Materialization/Snapshots/FileSnapshotStore.cs`
- `project/tests/SimWorld.Infrastructure.Materialization.Tests/Snapshots/FileSnapshotStoreTests.cs`

#### Testing

- Unit tests for file operations
- Test atomic write behavior
- Test listing and filtering

---

### Task 3.3: Implement DefaultSnapshotPolicy

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: Task 1.2
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Implement the default snapshot policy based on event count, tick interval, and force events.

#### Acceptance Criteria

- [ ] Implements `ISnapshotPolicy`
- [ ] Configurable event interval (default 10,000)
- [ ] Configurable tick interval (default 1,000,000)
- [ ] Force snapshot on specified events (EpochEnd, Cataclysm, etc.)
- [ ] Load configuration from JSON

#### Files to Create

- `project/plugins/SimWorld.Infrastructure.Materialization/Snapshots/DefaultSnapshotPolicy.cs`
- `project/plugins/SimWorld.Infrastructure.Materialization/Snapshots/snapshot-policy.json`
- `project/tests/SimWorld.Infrastructure.Materialization.Tests/Snapshots/DefaultSnapshotPolicyTests.cs`

#### Testing

- Test event interval trigger
- Test tick interval trigger
- Test force events

---

### Task 3.4: Implement CollectionHasher

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 2.1
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Implement hash computation for collection state to enable verification.

#### Acceptance Criteria

- [ ] Compute deterministic hash of collection documents
- [ ] Sort documents by ID for consistent ordering
- [ ] Use canonical JSON serialization
- [ ] Use SHA-256 for hashing
- [ ] Handle large collections efficiently (streaming)

#### Files to Create

- `project/plugins/SimWorld.Infrastructure.Materialization/Snapshots/CollectionHasher.cs`
- `project/tests/SimWorld.Infrastructure.Materialization.Tests/Snapshots/CollectionHasherTests.cs`

#### Testing

- Test determinism (same data = same hash)
- Test ordering independence
- Test with empty collection

---

## Phase 4: State Reconstruction

### Task 4.1: Implement WorldStateReconstructor

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 2.2, Task 3.2
**Estimated Effort**: Large
**Status**: ❌ Not Started

#### Description

Implement the time travel service that reconstructs world state at any tick.

#### Acceptance Criteria

- [ ] Implements `IWorldStateReconstructor`
- [ ] Find nearest snapshot ≤ target tick
- [ ] Load snapshot into temporary state
- [ ] Replay events from snapshot tick to target tick
- [ ] Support layer filtering (reconstruct subset)
- [ ] Verify hashes during reconstruction (optional)

#### Files to Create

- `project/plugins/SimWorld.Infrastructure.Materialization/Reconstruction/WorldStateReconstructor.cs`
- `project/tests/SimWorld.Infrastructure.Materialization.Tests/Reconstruction/WorldStateReconstructorTests.cs`

#### Testing

- Test with snapshot + events
- Test without snapshot (full replay)
- Test layer filtering
- Test hash verification

---

### Task 4.2: Implement WorldStateReader

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 1.3
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Implement read-only access to reconstructed world state.

#### Acceptance Criteria

- [ ] Implements `IWorldStateReader`
- [ ] Get single entity by ID
- [ ] Query entities with filter
- [ ] Read-only (no mutations allowed)
- [ ] Include tick information

#### Files to Create

- `project/plugins/SimWorld.Infrastructure.Materialization/Reconstruction/WorldStateReader.cs`
- `project/tests/SimWorld.Infrastructure.Materialization.Tests/Reconstruction/WorldStateReaderTests.cs`

#### Testing

- Test get and query operations
- Test read-only enforcement

---

## Phase 5: Domain Projectors

### Task 5.1: Implement SettlementProjector

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 2.2
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Implement projector for settlement-related events.

#### Acceptance Criteria

- [ ] Handle `SettlementFounded` → create settlement
- [ ] Handle `PopulationGrowth`, `PopulationDecline` → update population
- [ ] Handle `SettlementDestroyed` → mark inactive
- [ ] Handle `SettlementRebuilt` → mark active

#### Files to Create

- `project/plugins/SimWorld.Settlement.Evolution/Projectors/SettlementProjector.cs`
- `project/tests/SimWorld.Settlement.Evolution.Tests/Projectors/SettlementProjectorTests.cs`

#### Testing

- Unit test each event handler
- Test state transitions

---

### Task 5.2: Implement SpeciesProjector

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 2.2
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Implement projector for species-related events.

#### Acceptance Criteria

- [ ] Handle `Speciation` → create species
- [ ] Handle `Extinction` → mark extinct
- [ ] Handle `Migration` → update range
- [ ] Handle `PopulationChange` → update population

#### Files to Create

- `project/plugins/SimWorld.Species.Evolution/Projectors/SpeciesProjector.cs`
- `project/tests/SimWorld.Species.Evolution.Tests/Projectors/SpeciesProjectorTests.cs`

#### Testing

- Unit test each event handler

---

### Task 5.3: Implement LanguageProjector

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 2.2
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Implement projector for language-related events.

#### Acceptance Criteria

- [ ] Handle `LanguageCreated` → create language
- [ ] Handle `SoundShift` → update phonology
- [ ] Handle `LexemeCreated` → add lexeme
- [ ] Handle `LanguageSplit` → create child language

#### Files to Create

- `project/plugins/SimWorld.Language.Evolution/Projectors/LanguageProjector.cs`
- `project/tests/SimWorld.Language.Evolution.Tests/Projectors/LanguageProjectorTests.cs`

#### Testing

- Unit test each event handler

---

### Task 5.4: Implement Remaining Domain Projectors

**Priority**: Medium
**Complexity**: Medium (each)
**Dependencies**: Task 2.2
**Estimated Effort**: Large (aggregate)
**Status**: ❌ Not Started

#### Description

Implement projectors for remaining domain layers.

#### Acceptance Criteria

- [ ] CultureProjector (CultureFounded, TraitAdoption, etc.)
- [ ] PoliticalProjector (StateFounded, BorderChange, etc.)
- [ ] SpatialProjector (RegionCreated, RegionSplit, etc.)
- [ ] GeologyProjector (PlateUplift, Erosion, etc.)
- [ ] ClimateProjector (TemperatureShift, RainfallChange, etc.)
- [ ] HydrologyProjector (RiverCreated, LakeDrained, etc.)

#### Files to Create

- `project/plugins/SimWorld.[Domain].Evolution/Projectors/[Domain]Projector.cs` (for each domain)
- Corresponding test files

#### Testing

- Unit tests for each projector

---

## Phase 6: Verification

### Task 6.1: Implement StateVerifier

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 3.4, Task 4.1
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Implement state verification to check integrity between events and materialized state.

#### Acceptance Criteria

- [ ] Implements `IStateVerifier`
- [ ] Compute collection hash on demand
- [ ] Verify hash matches expected (from snapshot)
- [ ] Report verification result with details

#### Files to Create

- `project/plugins/SimWorld.Infrastructure.Materialization/Verification/StateVerifier.cs`
- `project/tests/SimWorld.Infrastructure.Materialization.Tests/Verification/StateVerifierTests.cs`

#### Testing

- Test verification success
- Test verification failure detection

---

### Task 6.2: Implement ConsistencyChecker

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 6.1
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Implement consistency checking for cross-domain validation.

#### Acceptance Criteria

- [ ] Check entity references exist
- [ ] Check population sums are consistent
- [ ] Check region hierarchies are valid
- [ ] Check event chain is unbroken
- [ ] Return detailed report

#### Files to Create

- `project/plugins/SimWorld.Infrastructure.Materialization/Verification/ConsistencyChecker.cs`
- `project/tests/SimWorld.Infrastructure.Materialization.Tests/Verification/ConsistencyCheckerTests.cs`

#### Testing

- Test each consistency check type
- Test with known inconsistencies

---

## Phase 7: Testing & Validation

### Task 7.1: Write Integration Tests

**Priority**: High
**Complexity**: Medium
**Dependencies**: All Phase 1-6 tasks
**Estimated Effort**: Large
**Status**: ❌ Not Started

#### Description

Write end-to-end integration tests for the materialization system.

#### Acceptance Criteria

- [ ] Test events → projection → ArangoDB
- [ ] Test snapshot lifecycle (create → store → load → verify)
- [ ] Test catch-up from checkpoint
- [ ] Test multi-layer projection ordering
- [ ] Test time travel with snapshots

#### Files to Create

- `project/tests/SimWorld.Infrastructure.Materialization.Tests/Integration/ProjectionIntegrationTests.cs`
- `project/tests/SimWorld.Infrastructure.Materialization.Tests/Integration/SnapshotIntegrationTests.cs`
- `project/tests/SimWorld.Infrastructure.Materialization.Tests/Integration/ReconstructionIntegrationTests.cs`

#### Testing

- Run against test ArangoDB instance

---

### Task 7.2: Write Oracle Tests

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 7.1
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Write oracle tests to verify determinism and replay consistency.

#### Acceptance Criteria

- [ ] Same events → same materialized state
- [ ] Live projection state == replay state
- [ ] Collection hashes match after reconstruction
- [ ] Snapshot + replay == direct projection

#### Files to Create

- `project/tests/SimWorld.Infrastructure.Materialization.Tests/Oracle/DeterminismTests.cs`
- `project/tests/SimWorld.Infrastructure.Materialization.Tests/Oracle/ReplayConsistencyTests.cs`

#### Testing

- Run multiple times with same seed
- Verify hash equality

---

### Task 7.3: Write Performance Benchmarks

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: Task 7.1
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Write performance benchmarks to verify targets are met.

#### Acceptance Criteria

- [ ] Measure event replay rate (target: > 10K/s)
- [ ] Measure snapshot load time (target: < 5s for 1M entities)
- [ ] Measure single projection latency (target: < 10ms)
- [ ] Measure compression ratio (target: > 5:1)

#### Files to Create

- `project/benchmarks/SimWorld.Materialization.Benchmarks/ProjectionBenchmarks.cs`
- `project/benchmarks/SimWorld.Materialization.Benchmarks/SnapshotBenchmarks.cs`

#### Testing

- Run with BenchmarkDotNet

---

### Task 7.4: Create ArangoDB Collections and Indexes

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 1.2
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Define ArangoDB collections and indexes for materialization infrastructure.

#### Acceptance Criteria

- [ ] Create `projection_checkpoints` collection
- [ ] Create index on (ProjectorId, WorldId)
- [ ] Document collection setup in migration script

#### Files to Create

- `project/scripts/arangodb/create-materialization-collections.aql`
- `project/scripts/arangodb/README.md` (update)

#### Testing

- Run script against test ArangoDB

---

### Task 7.5: Documentation

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: All previous tasks
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Document the materialization system for developers.

#### Acceptance Criteria

- [ ] API documentation with examples
- [ ] Configuration guide
- [ ] Troubleshooting guide
- [ ] Performance tuning guide

#### Files to Create

- `docs/MATERIALIZATION.md`
- Update `docs/QUICK_REFERENCE.md`

#### Testing

- Review for completeness

---

## Summary

| Phase                         | Tasks  | Effort    |
| ----------------------------- | ------ | --------- |
| Phase 1: Core Contracts       | 5      | Small     |
| Phase 2: Projection Engine    | 4      | Large     |
| Phase 3: Snapshot System      | 4      | Medium    |
| Phase 4: State Reconstruction | 2      | Medium    |
| Phase 5: Domain Projectors    | 4      | Large     |
| Phase 6: Verification         | 2      | Medium    |
| Phase 7: Testing & Validation | 5      | Medium    |
| **Total**                     | **25** | **Large** |

---

## Execution Notes

### Recommended Order

1. Complete all Phase 1 (contracts) first - enables parallel work
2. Phase 2 + Phase 3 can be partially parallelized
3. Phase 4 depends on Phase 2 + 3
4. Phase 5 can start after Task 2.2 completes
5. Phase 6 depends on Phase 4 + 5
6. Phase 7 runs last

### Quality Gates

Before marking complete:

- [ ] All unit tests pass
- [ ] 80%+ code coverage
- [ ] No build warnings
- [ ] XML documentation complete
- [ ] Code review approved

### Dependencies on Other RFCs

- RFC-002: Event store must be implemented
- RFC-004: CanonicalTick must be available
- RFC-010: Layer ordering must be defined
- RFC-011: Schema versioning for projector compatibility
