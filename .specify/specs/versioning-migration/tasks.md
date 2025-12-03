# Tasks: Versioning & Migration Strategy

**Feature**: Versioning & Migration Strategy
**RFC**: RFC-011
**Total Tasks**: 25
**Estimated Timeline**: 8-10 weeks

---

## Phase 1: Core Versioning Infrastructure (Tasks 1-5)

### Task 1: Add SchemaVersion field to WorldEvent

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small

**Description**:
Add `SchemaVersion` property to the `WorldEvent` record to track which schema version was used when the event was created. This is the foundation of the entire versioning system.

**Acceptance Criteria**:

- [ ] `SchemaVersion` field added to `WorldEvent` record as required int property
- [ ] Field is set during event creation (defaults to latest version)
- [ ] Field is serialized/deserialized correctly with System.Text.Json
- [ ] Existing event creation code updated to include schema version
- [ ] Unit tests verify schema version is preserved in round-trip serialization

**Files to Create/Modify**:

- `project/contracts/SimWorld.Abstractions/WorldEvent.cs`
- `project/plugins/SimWorld.Core/EventSourcing/EventStore.cs` (set version on append)
- `project/tests/SimWorld.Tests.Unit/EventSourcing/WorldEventTests.cs`

**Testing**:

- Unit test: `WorldEvent_Serialization_PreservesSchemaVersion`
- Unit test: `EventStore_AppendEvent_SetsSchemaVersion`

---

### Task 2: Create EventSchemaInfo and SchemaChangeSeverity types

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small

**Description**:
Create the `EventSchemaInfo` record to hold metadata about each schema version, and the `SchemaChangeSeverity` enum to categorize the impact of schema changes.

**Acceptance Criteria**:

- [ ] `EventSchemaInfo` record created with all required properties
- [ ] `SchemaChangeSeverity` enum created with three values (NonBreaking, MigrationRecommended, MigrationRequired)
- [ ] XML documentation added for all types and members
- [ ] Types are in `SimWorld.Abstractions.Versioning` namespace

**Files to Create/Modify**:

- `project/contracts/SimWorld.Abstractions/Versioning/EventSchemaInfo.cs` (new)
- `project/contracts/SimWorld.Abstractions/Versioning/SchemaChangeSeverity.cs` (new)

**Testing**:

- Unit test: `EventSchemaInfo_RequiredProperties_AreEnforced`
- Unit test: `SchemaChangeSeverity_HasExpectedValues`

---

### Task 3: Create EventSchemaRegistry

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 2
**Estimated Effort**: Medium

**Description**:
Implement the `EventSchemaRegistry` class that maintains a central registry of all event schema versions. This registry provides lookup and query capabilities for schema information.

**Acceptance Criteria**:

- [ ] `EventSchemaRegistry` class created with registration and lookup methods
- [ ] `Register(EventSchemaInfo)` method adds schemas to registry
- [ ] `GetSchema(eventType, version)` retrieves specific schema version
- [ ] `GetLatestVersion(eventType)` returns highest version number
- [ ] Thread-safe implementation (concurrent reads)
- [ ] Duplicate registration throws exception

**Files to Create/Modify**:

- `project/plugins/SimWorld.Core/Versioning/EventSchemaRegistry.cs` (new)
- `project/tests/SimWorld.Tests.Unit/Versioning/EventSchemaRegistryTests.cs` (new)

**Testing**:

- Unit test: `Register_ValidSchema_AddsToRegistry`
- Unit test: `GetLatestVersion_ReturnsHighestVersion`
- Unit test: `Register_DuplicateSchema_ThrowsException`
- Unit test: `GetSchema_UnknownEventType_ReturnsNull`

---

### Task 4: Create versioned JSON schema file structure

**Status**: ⏳ Pending
**Priority**: Medium
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small

**Description**:
Set up the directory structure for versioned JSON schemas and create the schema registry JSON file that maps versions to files.

**Acceptance Criteria**:

- [ ] Directory structure created: `schemas/events/`, `schemas/entities/`
- [ ] Example versioned schemas created (e.g., `speciation.v1.schema.json`)
- [ ] `schemas/registry.json` file created with metadata
- [ ] Schema naming convention documented
- [ ] QuickType configuration updated to handle versioned schemas

**Files to Create/Modify**:

- `project/schemas/events/speciation.v1.schema.json` (example)
- `project/schemas/events/speciation.v2.schema.json` (example)
- `project/schemas/registry.json` (new)
- `project/schemas/README.md` (document versioning conventions)

**Testing**:

- Manual verification: Schema files are valid JSON Schema
- Task validation: `task validate-schemas` passes

---

### Task 5: Update WorldEvent serialization for SchemaVersion

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 1
**Estimated Effort**: Small

**Description**:
Ensure that `SchemaVersion` field is correctly serialized and deserialized when events are written to and read from the event store.

**Acceptance Criteria**:

- [ ] JSON serialization includes `schemaVersion` field
- [ ] JSON deserialization reads `schemaVersion` field
- [ ] Legacy events without `schemaVersion` default to version 1
- [ ] Serialization roundtrip preserves schema version
- [ ] Integration test verifies persistence to ArangoDB

**Files to Create/Modify**:

- `project/plugins/SimWorld.Core/EventSourcing/EventStore.cs`
- `project/tests/SimWorld.Tests.Integration/EventSourcing/EventStoreSerializationTests.cs` (new)

**Testing**:

- Integration test: `AppendEvent_WithSchemaVersion_PersistsCorrectly`
- Integration test: `ReadEvent_WithSchemaVersion_DeserializesCorrectly`
- Integration test: `ReadLegacyEvent_DefaultsToVersion1`

---

## Phase 2: Event Migration System (Tasks 6-10)

### Task 6: Create IEventMigrator interface

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small

**Description**:
Define the `IEventMigrator` interface that all event migrators must implement. This contract specifies how to migrate an event payload from one version to another.

**Acceptance Criteria**:

- [ ] `IEventMigrator` interface created with required properties and methods
- [ ] Interface includes `EventType`, `FromVersion`, `ToVersion` properties
- [ ] Interface includes `Migrate(JsonDocument)` method
- [ ] XML documentation explains contract and requirements (deterministic, idempotent)
- [ ] Interface is in `SimWorld.Abstractions.Versioning` namespace

**Files to Create/Modify**:

- `project/contracts/SimWorld.Abstractions/Versioning/IEventMigrator.cs` (new)

**Testing**:

- No direct tests (interface only)
- Will be tested via implementations

---

### Task 7: Create MigrationChain class

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 6
**Estimated Effort**: Large

**Description**:
Implement the `MigrationChain` class that orchestrates multi-version migrations by chaining migrators together. This is the core of the migration system.

**Acceptance Criteria**:

- [ ] `MigrationChain` class created with registration and migration methods
- [ ] `Register(IEventMigrator)` adds migrator to chain
- [ ] `MigrateToLatest(eventType, fromVersion, payload, registry)` applies sequential migrations
- [ ] Multi-hop migrations work (v1 → v2 → v3)
- [ ] Missing migrator throws `MigrationException` with clear message
- [ ] Already-latest version returns payload unchanged (no-op)
- [ ] Thread-safe for concurrent migrations

**Files to Create/Modify**:

- `project/plugins/SimWorld.Core/Versioning/MigrationChain.cs` (new)
- `project/plugins/SimWorld.Core/Versioning/MigrationException.cs` (new)
- `project/tests/SimWorld.Tests.Unit/Versioning/MigrationChainTests.cs` (new)

**Testing**:

- Unit test: `MigrateToLatest_SingleHop_AppliesMigration`
- Unit test: `MigrateToLatest_MultiHop_ChainsSequentially`
- Unit test: `MigrateToLatest_MissingMigrator_ThrowsException`
- Unit test: `MigrateToLatest_AlreadyLatest_ReturnsUnchanged`
- Unit test: `Register_DuplicateMigrator_ThrowsException`

---

### Task 8: Create MigrationChainBuilder with auto-discovery

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 7
**Estimated Effort**: Medium

**Description**:
Implement the `MigrationChainBuilder` that uses reflection to automatically discover and register all `IEventMigrator` implementations from specified assemblies.

**Acceptance Criteria**:

- [ ] `MigrationChainBuilder` class created
- [ ] `Build(Assembly[])` method scans assemblies for migrators
- [ ] All non-abstract `IEventMigrator` implementations are discovered
- [ ] Migrators are instantiated and registered in chain
- [ ] Validation ensures no gaps in migration chain (all versions covered)
- [ ] Builder reports discovered migrators via logging

**Files to Create/Modify**:

- `project/plugins/SimWorld.Core/Versioning/MigrationChainBuilder.cs` (new)
- `project/tests/SimWorld.Tests.Unit/Versioning/MigrationChainBuilderTests.cs` (new)

**Testing**:

- Unit test: `Build_DiscoversMigratorsFromAssembly`
- Unit test: `Build_IgnoresAbstractClasses`
- Unit test: `Build_RegistersAllDiscoveredMigrators`
- Unit test: `Build_ValidatesNoGapsInChain`

---

### Task 9: Implement example migrator (SpeciationV1ToV2)

**Status**: ⏳ Pending
**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 6
**Estimated Effort**: Medium

**Description**:
Create a concrete migrator implementation as an example and for testing the migration system. Migrates the Speciation event from v1 (flat structure) to v2 (nested genomeDiff).

**Acceptance Criteria**:

- [ ] `SpeciationV1ToV2Migrator` class implements `IEventMigrator`
- [ ] Migrator transforms flat fields to nested `genomeDiff` object
- [ ] Migration preserves all required fields
- [ ] Migration handles optional fields gracefully
- [ ] Migration is deterministic (same input → same output)
- [ ] Comprehensive unit tests verify correctness

**Files to Create/Modify**:

- `project/plugins/SimWorld.Core/Versioning/Migrators/SpeciationV1ToV2Migrator.cs` (new)
- `project/schemas/events/speciation.v1.schema.json`
- `project/schemas/events/speciation.v2.schema.json`
- `project/tests/SimWorld.Tests.Unit/Versioning/SpeciationV1ToV2MigratorTests.cs` (new)

**Testing**:

- Unit test: `Migrate_PreservesRequiredFields`
- Unit test: `Migrate_TransformsToNestedStructure`
- Unit test: `Migrate_HandlesOptionalFieldsMissing`
- Unit test: `Migrate_IsDeterministic`

---

### Task 10: Integrate migration into ProjectorBase

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 7
**Estimated Effort**: Medium

**Description**:
Update the projector base class to automatically migrate event payloads to the latest schema before delegating to concrete projectors. This makes migration transparent to all projectors.

**Acceptance Criteria**:

- [ ] `ProjectorBase` class created or updated
- [ ] `ApplyAsync` method migrates payload before delegation
- [ ] All concrete projectors now receive latest schema version
- [ ] Migration is logged for observability
- [ ] Performance overhead is minimal (< 5%)
- [ ] Existing projector tests still pass

**Files to Create/Modify**:

- `project/plugins/SimWorld.Projectors/ProjectorBase.cs` (new or update)
- `project/tests/SimWorld.Tests.Unit/Projectors/ProjectorBaseTests.cs` (new)

**Testing**:

- Unit test: `ApplyAsync_MigratesEventBeforeDelegation`
- Unit test: `ApplyAsync_LatestVersion_SkipsMigration`
- Integration test: `Projector_WithOldEvent_ProcessesCorrectly`

---

## Phase 3: World Compatibility System (Tasks 11-14)

### Task 11: Create WorldMetadata model

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small

**Description**:
Define the `WorldMetadata` record that tracks versioning information for each world, including creation version, schema versions, and migration history.

**Acceptance Criteria**:

- [ ] `WorldMetadata` record created with all required properties
- [ ] `MigrationRecord` record created for history tracking
- [ ] XML documentation added
- [ ] Serialization/deserialization tested
- [ ] Types in `SimWorld.Abstractions` namespace

**Files to Create/Modify**:

- `project/contracts/SimWorld.Abstractions/WorldMetadata.cs` (new)
- `project/contracts/SimWorld.Abstractions/Versioning/MigrationRecord.cs` (new)
- `project/tests/SimWorld.Tests.Unit/WorldMetadataTests.cs` (new)

**Testing**:

- Unit test: `WorldMetadata_Serialization_PreservesAllFields`
- Unit test: `WorldMetadata_RequiredProperties_AreEnforced`

---

### Task 12: Create CompatibilityChecker

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 11, Task 3
**Estimated Effort**: Medium

**Description**:
Implement the `CompatibilityChecker` that analyzes world metadata and determines if a world can be loaded, requires migration, or is incompatible.

**Acceptance Criteria**:

- [ ] `CompatibilityChecker` class created
- [ ] `Check(WorldMetadata)` method returns `Compatibility` enum
- [ ] Checks all event schema versions against current registry
- [ ] Considers `SchemaChangeSeverity` when determining compatibility
- [ ] NonBreaking changes → FullyCompatible
- [ ] MigrationRecommended → MigrationRequired
- [ ] MigrationRequired → MigrationRequired
- [ ] Future schemas → Incompatible

**Files to Create/Modify**:

- `project/plugins/SimWorld.Core/WorldLoading/CompatibilityChecker.cs` (new)
- `project/plugins/SimWorld.Core/WorldLoading/Compatibility.cs` (new enum)
- `project/tests/SimWorld.Tests.Unit/WorldLoading/CompatibilityCheckerTests.cs` (new)

**Testing**:

- Unit test: `Check_NonBreakingChanges_ReturnsFullyCompatible`
- Unit test: `Check_MigrationRequired_ReturnsMigrationRequired`
- Unit test: `Check_FutureSchema_ReturnsIncompatible`
- Unit test: `Check_MultipleEventTypes_AggregatesCorrectly`

---

### Task 13: Create WorldMetadata storage repository

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 11
**Estimated Effort**: Medium

**Description**:
Implement storage and retrieval of `WorldMetadata` in ArangoDB. Create the `world_metadata` collection and repository interface.

**Acceptance Criteria**:

- [ ] `IWorldMetadataRepository` interface created
- [ ] ArangoDB collection `world_metadata` created
- [ ] `GetAsync(worldId)` retrieves metadata
- [ ] `UpsertAsync(metadata)` saves/updates metadata
- [ ] Metadata is created when world is initialized
- [ ] Metadata is updated during migration
- [ ] Integration tests verify persistence

**Files to Create/Modify**:

- `project/contracts/SimWorld.Abstractions/Storage/IWorldMetadataRepository.cs` (new)
- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/WorldMetadataRepository.cs` (new)
- `project/plugins/SimWorld.Storage.ArangoDB/WorldMetadata.Collection.cs` (new)
- `project/tests/SimWorld.Tests.Integration/Storage/WorldMetadataRepositoryTests.cs` (new)

**Testing**:

- Integration test: `UpsertAsync_NewMetadata_Persists`
- Integration test: `GetAsync_ExistingMetadata_Retrieves`
- Integration test: `UpsertAsync_UpdatesExisting_OverwritesCorrectly`

---

### Task 14: Update WorldLoader for compatibility checks

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 12, Task 13
**Estimated Effort**: Medium

**Description**:
Extend the `WorldLoader` to check world compatibility before loading and handle incompatible worlds gracefully with clear error messages.

**Acceptance Criteria**:

- [ ] `WorldLoader.LoadAsync` checks compatibility before loading
- [ ] FullyCompatible → load directly
- [ ] MigrationRequired → proceed with migration
- [ ] Incompatible → throw `WorldIncompatibleException` with version info
- [ ] Exception message includes required Sim-World version
- [ ] Compatibility check is logged

**Files to Create/Modify**:

- `project/plugins/SimWorld.Core/WorldLoading/WorldLoader.cs`
- `project/plugins/SimWorld.Core/WorldLoading/WorldIncompatibleException.cs` (new)
- `project/tests/SimWorld.Tests.Integration/WorldLoading/WorldLoaderCompatibilityTests.cs` (new)

**Testing**:

- Integration test: `LoadAsync_CompatibleWorld_LoadsSuccessfully`
- Integration test: `LoadAsync_IncompatibleWorld_ThrowsException`
- Integration test: `LoadAsync_MigrationRequired_LogsWarning`

---

## Phase 4: Snapshot Migration (Tasks 15-17)

### Task 15: Add versioning to WorldSnapshot

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small

**Description**:
Extend the `WorldSnapshot` record to include versioning information: Sim-World version and collection schema versions.

**Acceptance Criteria**:

- [ ] `SimWorldVersion` property added to `WorldSnapshot`
- [ ] `CollectionSchemaVersions` dictionary added
- [ ] Snapshot creation populates version fields
- [ ] Serialization preserves version fields
- [ ] Existing snapshots without version default gracefully

**Files to Create/Modify**:

- `project/contracts/SimWorld.Abstractions/WorldSnapshot.cs`
- `project/plugins/SimWorld.Core/Snapshots/SnapshotCreator.cs`
- `project/tests/SimWorld.Tests.Unit/Snapshots/WorldSnapshotTests.cs`

**Testing**:

- Unit test: `WorldSnapshot_Serialization_PreservesVersionFields`
- Integration test: `CreateSnapshot_IncludesCurrentVersions`

---

### Task 16: Create SnapshotMigrator

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 15
**Estimated Effort**: Large

**Description**:
Implement the `SnapshotMigrator` that upgrades old snapshot collections to current entity schemas. Includes in-place migration logic.

**Acceptance Criteria**:

- [ ] `SnapshotMigrator` class created
- [ ] `MigrateAsync(snapshot)` migrates all collections
- [ ] Entity migrators discovered via reflection (similar to event migrators)
- [ ] Collection-by-collection migration
- [ ] Progress reporting during migration
- [ ] Migrated snapshot validated for correctness
- [ ] Performance acceptable for typical worlds (< 30 seconds)

**Files to Create/Modify**:

- `project/plugins/SimWorld.Core/Snapshots/SnapshotMigrator.cs` (new)
- `project/contracts/SimWorld.Abstractions/Versioning/IEntityMigrator.cs` (new)
- `project/tests/SimWorld.Tests.Unit/Snapshots/SnapshotMigratorTests.cs` (new)

**Testing**:

- Unit test: `MigrateAsync_OldSnapshot_UpgradesAllCollections`
- Unit test: `MigrateAsync_CurrentSnapshot_NoOp`
- Integration test: `MigrateAsync_RealSnapshot_UpgradesCorrectly`

---

### Task 17: Implement fallback to rebuild-from-events

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 16, Task 14
**Estimated Effort**: Medium

**Description**:
Add fallback logic to `WorldLoader` that rebuilds world state from events if snapshot migration fails. This ensures reliability even when migrations are problematic.

**Acceptance Criteria**:

- [ ] `WorldLoader` attempts snapshot migration first
- [ ] On `MigrationException`, falls back to rebuild
- [ ] Fallback is logged with warning
- [ ] Rebuild-from-events uses event migration (projectors)
- [ ] Fallback tested with intentionally failing migration
- [ ] Performance acceptable for medium-sized worlds

**Files to Create/Modify**:

- `project/plugins/SimWorld.Core/WorldLoading/WorldLoader.cs`
- `project/tests/SimWorld.Tests.Integration/WorldLoading/WorldLoaderFallbackTests.cs` (new)

**Testing**:

- Integration test: `LoadAsync_SnapshotMigrationFails_FallsBackToRebuild`
- Integration test: `LoadAsync_FallbackRebuild_ProducesCorrectState`
- Integration test: `LoadAsync_FallbackLogged_WarningEmitted`

---

## Phase 5: CLI Commands (Tasks 18-19)

### Task 18: Implement schema CLI commands

**Status**: ⏳ Pending
**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 3
**Estimated Effort**: Medium

**Description**:
Create CLI commands for schema management: list versions, show schema details, validate schemas, and generate migrator stubs.

**Acceptance Criteria**:

- [ ] `schema list` command lists all event types and versions
- [ ] `schema show --event <type> --version <n>` displays schema details
- [ ] `schema validate` validates all schema files against JSON Schema spec
- [ ] `schema generate-migrator --event <type> --from <v> --to <v>` creates stub
- [ ] Commands use colorized output for readability
- [ ] Help text is clear and includes examples

**Files to Create/Modify**:

- `project/scripts/schema-list.ps1` (new)
- `project/scripts/schema-show.ps1` (new)
- `project/scripts/schema-validate.ps1` (new)
- `project/scripts/schema-generate-migrator.ps1` (new)
- Documentation in `docs/CLI_COMMANDS.md`

**Testing**:

- Manual test: Run each command and verify output
- Integration test: CLI returns expected exit codes

---

### Task 19: Implement migration CLI commands

**Status**: ⏳ Pending
**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 14, Task 17
**Estimated Effort**: Medium

**Description**:
Create CLI commands for migration operations: check compatibility, preview migration, execute migration, and validate migrated world.

**Acceptance Criteria**:

- [ ] `check-compatibility --world <id>` reports compatibility status
- [ ] `migrate --world <id> --dry-run` shows migration plan without executing
- [ ] `migrate --world <id>` executes migration and updates metadata
- [ ] `validate --world <id>` verifies world integrity after migration
- [ ] Progress reporting during long migrations
- [ ] Clear success/failure messages

**Files to Create/Modify**:

- `project/scripts/check-compatibility.ps1` (new)
- `project/scripts/migrate-world.ps1` (new)
- `project/scripts/validate-world.ps1` (new)
- Documentation in `docs/CLI_COMMANDS.md`

**Testing**:

- Integration test: `check-compatibility` returns correct status
- Integration test: `migrate --dry-run` does not modify world
- Integration test: `migrate` updates world metadata
- Integration test: `validate` detects corrupted worlds

---

## Phase 6: Testing Framework (Tasks 20-25)

### Task 20: Create MigrationTestBase abstract class

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 6
**Estimated Effort**: Medium

**Description**:
Create a base test class that provides common testing utilities for migration tests. This standardizes migration testing across all migrators.

**Acceptance Criteria**:

- [ ] `MigrationTestBase` abstract class created
- [ ] Provides `CreateMigrator()` abstract method
- [ ] Includes test for required field preservation
- [ ] Includes test for determinism
- [ ] Includes test for idempotency
- [ ] Helper methods for creating test payloads
- [ ] Clear documentation on how to use

**Files to Create/Modify**:

- `project/tests/SimWorld.Tests.Unit/Versioning/MigrationTestBase.cs` (new)
- `project/tests/SimWorld.Tests.Unit/Versioning/ExampleMigratorTests.cs` (usage example)

**Testing**:

- Unit test: Tests within MigrationTestBase itself
- Verify example usage compiles and runs

---

### Task 21: Write comprehensive migrator unit tests

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 20, Task 9
**Estimated Effort**: Medium

**Description**:
Ensure 100% test coverage for all event migrators. Each migrator must have tests for field preservation, transformation, optional fields, and edge cases.

**Acceptance Criteria**:

- [ ] Every migrator has a test class inheriting from `MigrationTestBase`
- [ ] Tests cover all required fields preservation
- [ ] Tests cover structural transformations
- [ ] Tests cover optional field handling (present/absent)
- [ ] Tests verify determinism (same input → same output)
- [ ] Tests verify idempotency (migrate twice → same result)
- [ ] Code coverage > 95% for all migrators

**Files to Create/Modify**:

- `project/tests/SimWorld.Tests.Unit/Versioning/SpeciationV1ToV2MigratorTests.cs`
- Additional test files for other migrators
- Update existing migrators if coverage gaps found

**Testing**:

- Run all migrator tests: `dotnet test --filter Category=Migration`
- Verify code coverage: `dotnet test --collect:"XPlat Code Coverage"`

---

### Task 22: Write roundtrip integration tests

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 14, Task 17
**Estimated Effort**: Large

**Description**:
Create integration tests that verify entire migration workflow: create world with old events, load in new version, verify state correctness, continue simulation.

**Acceptance Criteria**:

- [ ] Test creates world with v1 events (simulates old save)
- [ ] Test loads world with current version (triggers migration)
- [ ] Test verifies world state matches expected values
- [ ] Test continues simulation (appends new events)
- [ ] Test verifies hash chain integrity maintained
- [ ] Test covers multiple version jumps (v1 → v2 → v3)
- [ ] Test includes all major event types

**Files to Create/Modify**:

- `project/tests/SimWorld.Tests.Integration/Versioning/RoundtripTests.cs` (new)
- `project/tests/SimWorld.Tests.Integration/Versioning/Fixtures/OldWorldFixture.cs` (helper)

**Testing**:

- Integration test: `LoadWorld_WithV1Events_MigratesAndLoadsCorrectly`
- Integration test: `LoadWorld_MultiVersionJump_V1ToV3_Works`
- Integration test: `LoadWorld_ContinueSimulation_AppendsNewEvents`

---

### Task 23: Write hash chain integrity verification tests

**Status**: ⏳ Pending
**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 22
**Estimated Effort**: Medium

**Description**:
Create tests that explicitly verify the hash chain is never modified during migration. This is a critical guarantee of the migration system.

**Acceptance Criteria**:

- [ ] Test captures all event hashes before migration
- [ ] Test loads world (triggering migration)
- [ ] Test re-reads events and verifies hashes unchanged
- [ ] Test verifies hash chain continuity (each hash references previous)
- [ ] Test verifies no events added/removed
- [ ] Test fails if ANY hash changes

**Files to Create/Modify**:

- `project/tests/SimWorld.Tests.Unit/Versioning/ImmutabilityTests.cs` (new)
- `project/tests/SimWorld.Tests.Oracle/HashChainIntegrityTests.cs` (oracle version)

**Testing**:

- Unit test: `Migration_DoesNotModifyHashChain`
- Oracle test: `Migration_PreservesHashChainIntegrity_Deterministic`

---

### Task 24: Write compatibility matrix tests

**Status**: ⏳ Pending
**Priority**: Medium
**Complexity**: Complex
**Dependencies**: Task 12
**Estimated Effort**: Large

**Description**:
Create comprehensive tests that verify all version combinations work correctly. This ensures no gaps or failures in the migration chain.

**Acceptance Criteria**:

- [ ] Test matrix covers all schema version pairs (v1→v2, v1→v3, v2→v3, etc.)
- [ ] Test verifies each migration path produces correct result
- [ ] Test includes all event types
- [ ] Test runs in CI on every schema change
- [ ] Test generates compatibility report
- [ ] Failures clearly indicate which version pair failed

**Files to Create/Modify**:

- `project/tests/SimWorld.Tests.Integration/Versioning/CompatibilityMatrixTests.cs` (new)
- CI configuration to run compatibility tests

**Testing**:

- Integration test: `CompatibilityMatrix_AllVersionPairs_Succeed`
- Integration test: `CompatibilityMatrix_GeneratesReport`

---

### Task 25: Write migration performance benchmarks

**Status**: ⏳ Pending
**Priority**: Low
**Complexity**: Medium
**Dependencies**: Task 22
**Estimated Effort**: Medium

**Description**:
Create performance benchmarks to ensure migration overhead stays within acceptable limits (< 5% of load time). Track performance over time.

**Acceptance Criteria**:

- [ ] Benchmark measures migration time for various world sizes (small, medium, large)
- [ ] Benchmark measures baseline (no migration) vs with migration
- [ ] Overhead is < 5% for typical worlds
- [ ] Benchmark results tracked over time
- [ ] Benchmark runs in CI (performance regression detection)
- [ ] Results documented in `docs/PERFORMANCE.md`

**Files to Create/Modify**:

- `project/tests/SimWorld.Tests.Performance/Versioning/MigrationBenchmarks.cs` (new)
- `docs/PERFORMANCE.md` (document results)

**Testing**:

- Run benchmarks: `dotnet run --project SimWorld.Tests.Performance`
- Verify overhead < 5%

---

## Task Dependencies Visualization

```
Phase 1: Foundation
1 → 5
2 → 3
3 → 4

Phase 2: Migration
6 → 7 → 8
6 → 9
7 → 10

Phase 3: Compatibility
11 → 12 → 14
11 → 13 → 14

Phase 4: Snapshots
15 → 16 → 17
14 → 17

Phase 5: CLI
3 → 18
14, 17 → 19

Phase 6: Testing
6 → 20 → 21
14, 17 → 22 → 23
12 → 24
22 → 25
```

---

## Implementation Order Recommendation

### Week 1-2: Foundation

- Tasks 1-5 (SchemaVersion, Registry, JSON schemas)

### Week 3-4: Migration Core

- Tasks 6-10 (Migrators, MigrationChain, Projector integration)

### Week 5-6: World Loading

- Tasks 11-14 (WorldMetadata, Compatibility, WorldLoader)

### Week 7-8: Snapshots & CLI

- Tasks 15-17 (Snapshot migration, fallback)
- Tasks 18-19 (CLI commands)

### Week 9-10: Testing & Polish

- Tasks 20-25 (Test framework, roundtrip, benchmarks)

---

## Acceptance Checklist

Before marking the entire feature complete:

- [ ] All 25 tasks completed
- [ ] All acceptance criteria met
- [ ] Build passes: `dotnet build SimWorld.sln`
- [ ] All tests pass: `dotnet test`
- [ ] Code coverage > 80%
- [ ] At least one real migration deployed (e.g., Species v1 → v2)
- [ ] Roundtrip test passes for full version upgrade
- [ ] Hash chain integrity verified
- [ ] Performance benchmarks within targets
- [ ] Documentation complete (upgrade guide, API docs)
- [ ] CLI commands functional and documented
- [ ] Code review completed
- [ ] QA testing on real save files

---

## Notes

- Tasks are ordered for logical dependencies, but some can be parallelized
- Each task should be completed, tested, and committed before moving to the next
- Update this file's task status (⏳ Pending → 🔄 In Progress → ✅ Done) as work progresses
- If a task is blocked, document the blocker and move to another task
- Migration is a cross-cutting concern - coordinate with other feature work
- Hash chain immutability is non-negotiable - verify in every test
