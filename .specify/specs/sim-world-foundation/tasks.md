# Task List: Sim-World Foundation

**Based on Plan**: [plan.md](./plan.md)
**Created**: 2025-12-01
**Last Updated**: 2025-12-01

---

## Overview

**Total Tasks**: 35
**Estimated Effort**: Large (3-4 weeks)
**Current Phase**: Phase 1 - Schemas & Contracts

---

## Phase 1: Schemas & Contracts

### Task 1: Create WorldEvent JSON Schema

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Create the JSON schema definition for `WorldEvent` that includes all required fields with proper types and constraints.

#### Acceptance Criteria

- [ ] Schema file created at `project/schemas/world-event.schema.json`
- [ ] All fields defined: id, schemaVersion, tick, eventType, domainLayer, entityType, entityId, previousHash, hash, payload, causalEventId, causalChainId
- [ ] Proper types and constraints (e.g., tick >= 0)
- [ ] Enum values for eventType and domainLayer
- [ ] Schema validates successfully with JSON Schema validator

#### Files to Create

- `project/schemas/world-event.schema.json`

#### Testing

- Validate schema with online JSON Schema validator
- Generate sample event JSON and validate against schema

---

### Task 2: Create WorldParameters JSON Schema

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Create JSON schema for world creation parameters (seed, plate count, species count, etc.).

#### Acceptance Criteria

- [ ] Schema file created at `project/schemas/world-parameters.schema.json`
- [ ] Fields: seed (int), plateCount (int), speciesCount (int)
- [ ] Constraints: seed > 0, plateCount >= 4, speciesCount >= 1
- [ ] Schema validates successfully

#### Files to Create

- `project/schemas/world-parameters.schema.json`

#### Testing

- Validate schema
- Generate sample parameters and validate

---

### Task 2.5: Schema Validation Hardening

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 1, Task 2
**Estimated Effort**: Medium
**Status**: ❌ Deferred (post-foundation)

#### Description

Add automated tests to validate example JSON documents against their JSON Schemas (`world-event.schema.json`, `lexeme.schema.json`, `glyph.schema.json`) using a .NET JSON Schema validator.

#### Acceptance Criteria

- [ ] Test class created at `project/tests/SimWorld.Tests.Unit/Schemas/SchemaValidationTests.cs`
- [ ] Uses .NET JSON Schema validator (JsonSchema.Net or NJsonSchema)
- [ ] Validates example documents for all three schemas
- [ ] `dotnet test` fails if an example document deviates from its schema
- [ ] `docs/TESTING.md` updated with "Schema validation" section explaining:
  - How to run schema validation tests
  - What to do when validation fails
  - JSON Schema as source of truth principle

#### Files to Create

- `project/tests/SimWorld.Tests.Unit/Schemas/SchemaValidationTests.cs`
- Example JSON documents (if not already present)

#### Testing

- Run `dotnet test` - schema validation tests pass
- Deliberately break an example - test fails with clear error message
- Fix example - test passes again

---

### Task 3: Generate DTOs from JSON Schemas

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 1, Task 2
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Use QuickType to generate C# DTOs from the JSON schemas.

#### Acceptance Criteria

- [ ] DTOs generated for WorldEvent
- [ ] DTOs generated for WorldParameters
- [ ] Generated code compiles without errors
- [ ] DTOs are records (immutable)
- [ ] Placed in appropriate contract project

#### Files to Create

- `project/contracts/SimWorld.Abstractions/Generated/WorldEvent.cs` (if using generated)
- OR manually create based on schema

#### Testing

- Compile project
- Verify DTOs match schema

---

### Task 4: Create SimWorld.Abstractions Project

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Create the core abstractions project with base interfaces and models.

#### Acceptance Criteria

- [ ] Project created at `project/contracts/SimWorld.Abstractions/`
- [ ] Target framework: .NET 9
- [ ] No external dependencies (except System.\*)
- [ ] Project compiles

#### Files to Create

- `project/contracts/SimWorld.Abstractions/SimWorld.Abstractions.csproj`

#### Testing

- `dotnet build` succeeds

---

### Task 5: Define WorldEvent Record

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 3, Task 4
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Define the `WorldEvent` record in SimWorld.Abstractions based on the JSON schema.

#### Acceptance Criteria

- [ ] WorldEvent is a record (immutable)
- [ ] All fields from schema included
- [ ] Uses init-only properties
- [ ] XML documentation on all properties
- [ ] Follows naming conventions

#### Files to Create

- `project/contracts/SimWorld.Abstractions/WorldEvent.cs`

#### Testing

- Compiles without warnings
- Can create instances with object initializer

---

### Task 6: Define IEventStore Interface

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 5
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Define the event store interface with methods for appending, querying, and verifying events.

#### Acceptance Criteria

- [ ] Interface defined with methods: AppendEvent, GetLastEvent, QueryEvents, VerifyIntegrity
- [ ] Methods are async (return Task<T>)
- [ ] XML documentation on interface and all methods
- [ ] EventQuery class defined for querying

#### Files to Create

- `project/contracts/SimWorld.Abstractions/IEventStore.cs`
- `project/contracts/SimWorld.Abstractions/EventQuery.cs`
- `project/contracts/SimWorld.Abstractions/HashChainVerificationResult.cs`

#### Testing

- Compiles successfully
- Interface can be implemented

---

### Task 7: Define IWorldRepository Interface

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 4
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Define the world repository interface for CRUD operations on world records.

#### Acceptance Criteria

- [ ] Interface with methods: Create, GetById, Update, Exists
- [ ] Async methods
- [ ] XML documentation
- [ ] World record class defined

#### Files to Create

- `project/contracts/SimWorld.Abstractions/IWorldRepository.cs`
- `project/contracts/SimWorld.Abstractions/World.cs`

#### Testing

- Compiles successfully

---

### Task 8: Create SimWorld.Time Project

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 4
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Create the time contracts project for canonical time system.

#### Acceptance Criteria

- [ ] Project created at `project/contracts/SimWorld.Time/`
- [ ] References SimWorld.Abstractions
- [ ] No other external dependencies
- [ ] Compiles successfully

#### Files to Create

- `project/contracts/SimWorld.Time/SimWorld.Time.csproj`

#### Testing

- `dotnet build` succeeds

---

### Task 9: Define CanonicalTick Struct

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 8
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Define the CanonicalTick struct as a value type representing absolute simulation time.

#### Acceptance Criteria

- [ ] CanonicalTick is a readonly struct
- [ ] Contains single long Value property
- [ ] Implements IComparable<CanonicalTick>
- [ ] Provides operators: +, -, ==, !=, <, >
- [ ] XML documentation

#### Files to Create

- `project/contracts/SimWorld.Time/CanonicalTick.cs`

#### Testing

- Compiles successfully
- Can create and compare ticks
- Operators work correctly

---

### Task 10: Define ICanonicalClock Interface

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 9
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Define the canonical clock interface for managing simulation time.

#### Acceptance Criteria

- [ ] Interface with properties: CurrentTick, CurrentEpoch
- [ ] Method: Advance(long ticks)
- [ ] XML documentation
- [ ] EpochMarker class defined

#### Files to Create

- `project/contracts/SimWorld.Time/ICanonicalClock.cs`
- `project/contracts/SimWorld.Time/EpochMarker.cs`

#### Testing

- Compiles successfully

---

## Phase 2: Event Store Implementation

### Task 11: Create SimWorld.EventSourcing Project

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 4
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Create the event sourcing plugin project.

#### Acceptance Criteria

- [ ] Project created at `project/plugins/SimWorld.EventSourcing/`
- [ ] References SimWorld.Abstractions
- [ ] Includes System.Security.Cryptography
- [ ] Compiles successfully

#### Files to Create

- `project/plugins/SimWorld.EventSourcing/SimWorld.EventSourcing.csproj`

#### Testing

- `dotnet build` succeeds

---

### Task 12: Implement CanonicalJsonSerializer

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 11
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Implement canonical JSON serialization with sorted keys for deterministic hashing.

#### Acceptance Criteria

- [ ] Static class with Serialize method
- [ ] Serializes object to JSON with sorted keys
- [ ] Uses System.Text.Json
- [ ] Deterministic (same object → same JSON)
- [ ] Unit tests verify sorting

#### Files to Create

- `project/plugins/SimWorld.EventSourcing/CanonicalJsonSerializer.cs`
- `project/tests/SimWorld.Tests.Unit/EventSourcing/CanonicalJsonSerializerTests.cs`

#### Testing

- Unit test: Same object serialized twice → identical JSON
- Unit test: Keys are sorted alphabetically
- Unit test: Nested objects have sorted keys

---

### Task 13: Implement Hash Computation

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 12
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Implement SHA256 hash computation for events using canonical JSON.

#### Acceptance Criteria

- [ ] Static HashComputer class with ComputeHash method
- [ ] Uses SHA256 from System.Security.Cryptography
- [ ] Takes WorldEvent, returns hash string (hex)
- [ ] Includes previousHash in computation
- [ ] Unit tests verify correctness

#### Files to Create

- `project/plugins/SimWorld.EventSourcing/HashComputer.cs`
- `project/tests/SimWorld.Tests.Unit/EventSourcing/HashComputerTests.cs`

#### Testing

- Unit test: Same event → same hash
- Unit test: Different previousHash → different hash
- Unit test: Hash format is valid hex string

---

### Task 14: Implement EventStore.AppendEvent

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 13
**Estimated Effort**: Large
**Status**: ❌ Not Started

#### Description

Implement the core AppendEvent method that maintains the hash chain.

#### Acceptance Criteria

- [ ] Retrieves last event from repository
- [ ] Sets previousHash from last event (or null if genesis)
- [ ] Computes hash using HashComputer
- [ ] Sets hash on event
- [ ] Persists to repository
- [ ] Returns appended event
- [ ] Thread-safe (uses lock or transactional write)

#### Files to Create

- `project/plugins/SimWorld.EventSourcing/EventStore.cs`
- `project/tests/SimWorld.Tests.Unit/EventSourcing/EventStoreTests.cs`

#### Testing

- Unit test: Genesis event has null previousHash
- Unit test: Second event references genesis hash
- Unit test: Hash chain is correct for 100 events
- Unit test: Concurrent appends don't break chain

---

### Task 15: Implement HashChainVerifier

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 13
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Implement hash chain integrity verification.

#### Acceptance Criteria

- [ ] VerifyIntegrity method loads all events
- [ ] Recomputes hash for each event
- [ ] Compares computed vs stored hash
- [ ] Checks previousHash linkage
- [ ] Returns result with first corrupted event (if any)
- [ ] Performance: < 1 second for 100k events

#### Files to Create

- `project/plugins/SimWorld.EventSourcing/HashChainVerifier.cs`
- `project/tests/SimWorld.Tests.Unit/EventSourcing/HashChainVerifierTests.cs`

#### Testing

- Unit test: Valid chain returns true
- Unit test: Tampered event detected
- Unit test: Broken link detected
- Performance test: 100k events in < 1 second

---

### Task 16: Define IEventSignificancePolicy Interface

**Priority**: Low
**Complexity**: Simple
**Dependencies**: Task 5
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Define interface for event significance policies.

#### Acceptance Criteria

- [ ] Interface with ShouldEmit method
- [ ] Method takes WorldEvent and context
- [ ] Returns bool (emit or suppress)
- [ ] XML documentation

#### Files to Create

- `project/contracts/SimWorld.Abstractions/IEventSignificancePolicy.cs`

#### Testing

- Compiles successfully

---

## Phase 3: Canonical Time System

### Task 17: Create SimWorld.Time.Runtime Project

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 8
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Create the time runtime plugin project.

#### Acceptance Criteria

- [ ] Project created at `project/plugins/SimWorld.Time.Runtime/`
- [ ] References SimWorld.Time
- [ ] Compiles successfully

#### Files to Create

- `project/plugins/SimWorld.Time.Runtime/SimWorld.Time.Runtime.csproj`

#### Testing

- `dotnet build` succeeds

---

### Task 18: Implement CanonicalClock

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 17
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Implement the canonical clock with monotonic tick advancement.

#### Acceptance Criteria

- [ ] Implements ICanonicalClock
- [ ] CurrentTick property returns current tick
- [ ] Advance method increments tick
- [ ] Rejects rollback attempts (throws exception)
- [ ] Thread-safe (uses Interlocked)
- [ ] Unit tests verify correctness

#### Files to Create

- `project/plugins/SimWorld.Time.Runtime/CanonicalClock.cs`
- `project/tests/SimWorld.Tests.Unit/Time/CanonicalClockTests.cs`

#### Testing

- Unit test: Advance increases tick
- Unit test: Rollback throws exception
- Unit test: Thread-safe (concurrent advances)

---

## Phase 4: ArangoDB Integration

### Task 19: Create SimWorld.Storage.ArangoDB Project

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 4
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Create the ArangoDB storage plugin project.

#### Acceptance Criteria

- [ ] Project created at `project/plugins/SimWorld.Storage.ArangoDB/`
- [ ] References SimWorld.Abstractions
- [ ] Includes ArangoDB.Client NuGet package
- [ ] Compiles successfully

#### Files to Create

- `project/plugins/SimWorld.Storage.ArangoDB/SimWorld.Storage.ArangoDB.csproj`

#### Testing

- `dotnet build` succeeds

---

### Task 20: Implement ArangoDbContext

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 19
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Implement ArangoDB connection management.

#### Acceptance Criteria

- [ ] Connection string from configuration
- [ ] Connection pooling
- [ ] Database initialization (create if not exists)
- [ ] Disposal pattern
- [ ] Integration tests with Docker ArangoDB

#### Files to Create

- `project/plugins/SimWorld.Storage.ArangoDB/ArangoDbContext.cs`
- `project/tests/SimWorld.Tests.Integration/Storage/ArangoDbContextTests.cs`

#### Testing

- Integration test: Connect to ArangoDB
- Integration test: Create database
- Integration test: Connection pooling works

---

### Task 21: Create ArangoDB Collections Script

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Create AQL script to set up collections and indexes.

#### Acceptance Criteria

- [ ] Script creates `worlds` collection
- [ ] Script creates `events` collection
- [ ] Indexes on events: tick, domainLayer, eventType
- [ ] Compound index on tick+domainLayer
- [ ] Script is idempotent (can run multiple times)

#### Files to Create

- `project/scripts/arangodb/create-collections.aql`

#### Testing

- Run script on test ArangoDB instance
- Verify collections exist
- Verify indexes exist

---

### Task 22: Implement EventRepository

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 20, Task 21
**Estimated Effort**: Large
**Status**: ❌ Not Started

#### Description

Implement repository for persisting and querying events.

#### Acceptance Criteria

- [ ] Implements event persistence to `events` collection
- [ ] Implements GetLastEvent query
- [ ] Implements QueryEvents with filtering
- [ ] Uses indexes for performance
- [ ] Integration tests with ArangoDB

#### Files to Create

- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/EventRepository.cs`
- `project/tests/SimWorld.Tests.Integration/Storage/EventRepositoryTests.cs`

#### Testing

- Integration test: Persist event
- Integration test: Query events by domain
- Integration test: Query events by tick range
- Performance test: Query 10k events < 100ms

---

### Task 23: Implement WorldRepository

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 20, Task 21
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Implement repository for world CRUD operations.

#### Acceptance Criteria

- [ ] Implements IWorldRepository
- [ ] Create, GetById, Update, Exists methods
- [ ] Persists to `worlds` collection
- [ ] Integration tests

#### Files to Create

- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/WorldRepository.cs`
- `project/tests/SimWorld.Tests.Integration/Storage/WorldRepositoryTests.cs`

#### Testing

- Integration test: Create world
- Integration test: Get by ID
- Integration test: Update world
- Integration test: Exists check

---

## Phase 5: ECS Infrastructure

### Task 24: Create SimWorld.Ecs Project

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 4
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Create the ECS plugin project.

#### Acceptance Criteria

- [ ] Project created at `project/plugins/SimWorld.Ecs/`
- [ ] References SimWorld.Abstractions
- [ ] Includes Arch NuGet package
- [ ] Compiles successfully

#### Files to Create

- `project/plugins/SimWorld.Ecs/SimWorld.Ecs.csproj`

#### Testing

- `dotnet build` succeeds

---

### Task 25: Implement SimulationWorld

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 24
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Create wrapper around Arch.Core.World for simulation.

#### Acceptance Criteria

- [ ] Wraps Arch.Core.World
- [ ] Provides entity creation methods
- [ ] Provides component management
- [ ] Unit tests

#### Files to Create

- `project/plugins/SimWorld.Ecs/SimulationWorld.cs`
- `project/tests/SimWorld.Tests.Unit/Ecs/SimulationWorldTests.cs`

#### Testing

- Unit test: Create entity
- Unit test: Add component
- Unit test: Query entities

---

### Task 26: Implement BaseSystem

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 25
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Create abstract base class for ECS systems.

#### Acceptance Criteria

- [ ] Abstract class with Update method
- [ ] Access to World, EventStore, Clock
- [ ] Unit tests with mock system

#### Files to Create

- `project/plugins/SimWorld.Ecs/BaseSystem.cs`
- `project/tests/SimWorld.Tests.Unit/Ecs/BaseSystemTests.cs`

#### Testing

- Unit test: System can access world
- Unit test: System can emit events

---

### Task 27: Implement SystemScheduler

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 26
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Create scheduler for ordered system execution.

#### Acceptance Criteria

- [ ] Maintains ordered list of systems
- [ ] Executes systems in order
- [ ] Supports phase-based execution
- [ ] Unit tests

#### Files to Create

- `project/plugins/SimWorld.Ecs/SystemScheduler.cs`
- `project/tests/SimWorld.Tests.Unit/Ecs/SystemSchedulerTests.cs`

#### Testing

- Unit test: Systems execute in order
- Unit test: Phase transitions work

---

### Task 28: Create Base Components

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: Task 25
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Create base component structs (TickComponent, IdComponent).

#### Acceptance Criteria

- [ ] Components are structs (value types)
- [ ] TickComponent has CreatedAt, UpdatedAt
- [ ] IdComponent has Value string
- [ ] Unit tests

#### Files to Create

- `project/plugins/SimWorld.Ecs/Components/TickComponent.cs`
- `project/plugins/SimWorld.Ecs/Components/IdComponent.cs`
- `project/tests/SimWorld.Tests.Unit/Ecs/ComponentTests.cs`

#### Testing

- Unit test: Components can be created
- Unit test: Components are value types

---

## Phase 6: World Service & Genesis

### Task 29: Create SimWorld.Core Project

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 4
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Create the core plugin project for domain services.

#### Acceptance Criteria

- [ ] Project created at `project/plugins/SimWorld.Core/`
- [ ] References necessary contracts and plugins
- [ ] Compiles successfully

#### Files to Create

- `project/plugins/SimWorld.Core/SimWorld.Core.csproj`

#### Testing

- `dotnet build` succeeds

---

### Task 30: Implement WorldService.CreateWorld

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 29, Task 14, Task 23
**Estimated Effort**: Large
**Status**: ❌ Not Started

#### Description

Implement world creation with genesis event emission.

#### Acceptance Criteria

- [ ] Takes WorldParameters
- [ ] Creates World record
- [ ] Emits Genesis event with null previousHash
- [ ] Computes genesis hash
- [ ] Persists world and event
- [ ] Integration tests

#### Files to Create

- `project/plugins/SimWorld.Core/WorldService.cs`
- `project/tests/SimWorld.Tests.Integration/Core/WorldServiceTests.cs`

#### Testing

- Integration test: Create world end-to-end
- Integration test: Genesis event has null previousHash
- Integration test: World record persisted to ArangoDB
- Integration test: Genesis event persisted to ArangoDB

---

## Phase 7: Projectors & Replay

### Task 31: Create SimWorld.Projectors Project

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: Task 4
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Create the projectors plugin project.

#### Acceptance Criteria

- [ ] Project created at `project/plugins/SimWorld.Projectors/`
- [ ] References SimWorld.Abstractions
- [ ] Compiles successfully

#### Files to Create

- `project/plugins/SimWorld.Projectors/SimWorld.Projectors.csproj`

#### Testing

- `dotnet build` succeeds

---

### Task 32: Define IProjector Interface

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: Task 31
**Estimated Effort**: Small
**Status**: ❌ Not Started

#### Description

Define projector interface for event → state transformation.

#### Acceptance Criteria

- [ ] Interface with Apply method
- [ ] Takes WorldEvent
- [ ] Updates state
- [ ] XML documentation

#### Files to Create

- `project/contracts/SimWorld.Abstractions/IProjector.cs`

#### Testing

- Compiles successfully

---

### Task 33: Implement WorldStateProjector

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 32
**Estimated Effort**: Medium
**Status**: ❌ Not Started

#### Description

Implement projector for world state (Genesis, EpochStart, etc.).

#### Acceptance Criteria

- [ ] Implements IProjector
- [ ] Handles Genesis events
- [ ] Handles EpochStart events
- [ ] Handles PhaseTransition events
- [ ] Unit tests

#### Files to Create

- `project/plugins/SimWorld.Projectors/WorldStateProjector.cs`
- `project/tests/SimWorld.Tests.Unit/Projectors/WorldStateProjectorTests.cs`

#### Testing

- Unit test: Genesis event initializes world state
- Unit test: EpochStart sets current epoch
- Unit test: PhaseTransition changes phase

---

### Task 34: Implement ReplayEngine

**Priority**: Medium
**Complexity**: Complex
**Dependencies**: Task 33
**Estimated Effort**: Large
**Status**: ❌ Not Started

#### Description

Implement replay mechanism to rebuild state from events.

#### Acceptance Criteria

- [ ] Loads all events from event store
- [ ] Applies events to projectors in order
- [ ] Returns final state
- [ ] Oracle tests verify determinism
- [ ] Performance: < 5 minutes for 1M events

#### Files to Create

- `project/plugins/SimWorld.Projectors/ReplayEngine.cs`
- `project/tests/SimWorld.Tests.Oracle/ReplayEngineTests.cs`

#### Testing

- Oracle test: Same events → same state
- Oracle test: Replay matches original state
- Performance test: 1M events < 5 minutes

---

---

### Task 34.5: Performance Benchmarking Infrastructure

**Priority**: Low
**Complexity**: Complex
**Dependencies**: Task 14, Task 22, Task 34
**Estimated Effort**: Large
**Status**: ❌ Deferred (post-foundation)

#### Description

Create a performance benchmarking project using BenchmarkDotNet to establish baseline performance characteristics for core primitives (EventStore, EventRepository, ReplayEngine).

#### Acceptance Criteria

- [ ] Benchmarks project created at `project/tests/SimWorld.Tests.Perf/` or `project/benchmarks/SimWorld.Benchmarks/`
- [ ] Uses BenchmarkDotNet NuGet package
- [ ] Benchmarks implemented for:
  - `EventStore.AppendEvent` - Single world, many sequential events
  - `EventRepository.QueryAsync` - Tick range filters, domain/entity filters
  - `ReplayEngine.RebuildAsync` - Small history (100 events), medium history (10k events), large history (100k+ events)
- [ ] Benchmarks use fixed random seeds and deterministic event streams for reproducible results
- [ ] Results documented in `docs/PERFORMANCE.md` with:
  - Rough throughput numbers on Mac mini target hardware
  - How to run benchmarks (`dotnet run --project SimWorld.Benchmarks -c Release`)
  - Interpretation guidelines
- [ ] **Not run on every CI build** (too slow) - run on demand for performance investigations

#### Files to Create

- `project/tests/SimWorld.Tests.Perf/SimWorld.Tests.Perf.csproj` or `project/benchmarks/SimWorld.Benchmarks/SimWorld.Benchmarks.csproj`
- `project/tests/SimWorld.Tests.Perf/EventStoreBenchmarks.cs`
- `project/tests/SimWorld.Tests.Perf/EventRepositoryBenchmarks.cs`
- `project/tests/SimWorld.Tests.Perf/ReplayEngineBenchmarks.cs`
- `docs/PERFORMANCE.md`

#### Testing

- Run benchmarks locally with BenchmarkDotNet
- Verify results are deterministic (same benchmark run twice → similar numbers)
- Ensure benchmark harness connects to ArangoDB test instance correctly

## Phase 8: Testing & Documentation

### Task 35: Comprehensive Testing & Documentation

**Priority**: High
**Complexity**: Medium
**Dependencies**: All previous tasks
**Estimated Effort**: Large
**Status**: ❌ Not Started

#### Description

Complete test coverage, documentation, and quality checks.

#### Acceptance Criteria

- [ ] 80%+ unit test coverage
- [ ] All integration tests passing
- [ ] All oracle tests passing
- [ ] XML documentation on all public APIs
- [ ] README updated with examples
- [ ] Pre-commit hooks passing
- [ ] No compiler warnings

#### Files to Create/Modify

- Various test files
- README.md updates
- XML comments

#### Testing

- Run `dotnet test` - all pass
- Run `dotnet test --collect:"XPlat Code Coverage"` - 80%+
- Run `pre-commit run --all-files` - all pass

---

## Summary

### Phase Completion Checklist

#### Phase 1: Schemas & Contracts (Tasks 1-10)

- [ ] All schemas created
- [ ] All contracts defined
- [ ] All projects compile

#### Phase 2: Event Store (Tasks 11-16)

- [ ] Hash computation works
- [ ] Event appending works
- [ ] Hash chain verification works

#### Phase 3: Canonical Time (Tasks 17-18)

- [ ] Canonical clock implemented
- [ ] Tick advancement works

#### Phase 4: ArangoDB (Tasks 19-23)

- [ ] Connection established
- [ ] Collections created
- [ ] Repositories work

#### Phase 5: ECS (Tasks 24-28)

- [ ] ECS infrastructure ready
- [ ] Base systems work
- [ ] Components defined

#### Phase 6: World Service (Tasks 29-30)

- [ ] Worlds can be created
- [ ] Genesis events emitted

#### Phase 7: Replay (Tasks 31-34)

- [ ] Projectors work
- [ ] Replay is deterministic

#### Phase 8: Quality (Task 35)

- [ ] Tests pass
- [ ] Documentation complete
- [ ] Pre-commit hooks pass

---

## Next Steps

1. **Start with Phase 1** (Tasks 1-10): Define schemas and contracts
2. **Verify contracts compile** before moving to implementations
3. **Implement in order**: Respect task dependencies
4. **Mark tasks complete** as you finish them
5. **Run tests frequently**: Don't wait until the end
6. **Update this file**: Add new tasks if you discover gaps

---

## Notes for Implementation Agent

- This is the **foundation** - no domain logic yet (geology, language, etc.)
- Focus on **correctness** over performance initially
- **Hash chain integrity** is critical - test thoroughly
- **Determinism** is critical - no `DateTime.Now`, no unseeded `Random()`
- **Contract/Plugin separation** is strict - no behavior in contracts
- **ECS systems** never write directly to ArangoDB - always through event store
- **Reference the constitution** when making design decisions

Good luck! 🚀
