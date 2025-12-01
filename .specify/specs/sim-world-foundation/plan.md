# Implementation Plan: Sim-World Foundation

**Based on Spec**: [spec.md](./spec.md)
**Author**: Spec-Kit Workflow
**Created**: 2025-12-01
**Last Updated**: 2025-12-01

---

## 1. Technical Approach

### 1.1 Architecture Overview

The foundation consists of **four major subsystems**:

```
┌─────────────────────────────────────────────────────────────┐
│                     FOUNDATION LAYERS                        │
├─────────────────────────────────────────────────────────────┤
│ 1. Event Sourcing (WorldEvent, EventStore, HashChain)       │
│ 2. Canonical Time (CanonicalTick, ICanonicalClock)          │
│ 3. ECS Infrastructure (Arch ECS, Systems, Components)       │
│ 4. Storage Layer (ArangoDB, Repositories)                   │
└─────────────────────────────────────────────────────────────┘
```

**Data Flow**:

```
ECS System → Domain Service → EventStore → Repository → ArangoDB
    ↓             ↓               ↓
Components   WorldEvent      Hash Chain
```

### 1.2 Key Components

#### Component 1: Event Sourcing Core

- **Location**: `project/contracts/SimWorld.Abstractions/`
- **Responsibility**: Define `WorldEvent` record, `IEventStore` interface, hash chain contracts
- **Type**: Contract (interfaces + models, no behavior)

#### Component 2: Event Store Implementation

- **Location**: `project/plugins/SimWorld.EventSourcing/`
- **Responsibility**: Implement event appending, hash computation, chain verification
- **Type**: Plugin (has behavior)

#### Component 3: Canonical Time System

- **Location**:
  - Contract: `project/contracts/SimWorld.Time/`
  - Plugin: `project/plugins/SimWorld.Time.Runtime/`
- **Responsibility**: Manage canonical ticks, epochs, monotonic clock
- **Type**: Contract + Plugin

#### Component 4: ECS Infrastructure

- **Location**: `project/plugins/SimWorld.Ecs/`
- **Responsibility**: Wrap Arch ECS, provide simulation world, system scheduler
- **Type**: Plugin (has behavior)

#### Component 5: ArangoDB Storage

- **Location**: `project/plugins/SimWorld.Storage.ArangoDB/`
- **Responsibility**: Persist events, worlds, provide repository pattern
- **Type**: Plugin (has behavior)

#### Component 6: Base Projectors

- **Location**: `project/plugins/SimWorld.Projectors/`
- **Responsibility**: Rebuild state from event stream (replay mechanism)
- **Type**: Plugin (has behavior)

### 1.3 Technology Choices

| Choice        | Technology               | Rationale                                        |
| ------------- | ------------------------ | ------------------------------------------------ |
| ECS Framework | Arch ECS                 | High-performance, cache-friendly, C# 11+ support |
| Database      | ArangoDB Community       | Graph + document, Apache 2.0 license             |
| Hashing       | SHA256                   | Standard, well-tested, deterministic             |
| Serialization | System.Text.Json         | Built-in, fast, schema support                   |
| JSON Schema   | QuickType                | Generate DTOs from schemas                       |
| Testing       | xUnit + FluentAssertions | Industry standard                                |

---

## 2. Implementation Phases

### Phase 1: Schemas & Contracts (Complexity: Simple)

**Goal**: Define JSON schemas and contract interfaces

**Steps**:

1. Create `WorldEvent` JSON schema
2. Create `WorldParameters` JSON schema
3. Generate DTOs using QuickType
4. Define `IEventStore` interface
5. Define `ICanonicalClock` interface
6. Define `IWorldRepository` interface

**Dependencies**: None

**Deliverables**:

- [ ] `project/schemas/world-event.schema.json`
- [ ] `project/schemas/world-parameters.schema.json`
- [ ] `project/contracts/SimWorld.Abstractions/WorldEvent.cs`
- [ ] `project/contracts/SimWorld.Abstractions/IEventStore.cs`
- [ ] `project/contracts/SimWorld.Time/ICanonicalClock.cs`
- [ ] `project/contracts/SimWorld.Abstractions/IWorldRepository.cs`

**Estimated Time**: 2-3 days

---

### Phase 2: Event Store Implementation (Complexity: Medium)

**Goal**: Implement event sourcing with hash chaining

**Steps**:

1. Implement hash computation (SHA256 with canonical JSON)
2. Implement `EventStore.AppendEvent()`
3. Implement `EventStore.GetLastEvent()`
4. Implement hash chain verification
5. Add event significance policy interface
6. Write unit tests (80%+ coverage)

**Dependencies**: Phase 1

**Deliverables**:

- [ ] `project/plugins/SimWorld.EventSourcing/EventStore.cs`
- [ ] `project/plugins/SimWorld.EventSourcing/HashChainVerifier.cs`
- [ ] `project/plugins/SimWorld.EventSourcing/CanonicalJsonSerializer.cs`
- [ ] `project/plugins/SimWorld.EventSourcing/IEventSignificancePolicy.cs`
- [ ] Unit tests with 80%+ coverage

**Estimated Time**: 3-4 days

---

### Phase 3: Canonical Time System (Complexity: Simple)

**Goal**: Implement canonical tick system

**Steps**:

1. Create `CanonicalTick` struct
2. Implement `CanonicalClock` with monotonic increment
3. Add rollback protection
4. Implement epoch markers
5. Write unit tests

**Dependencies**: Phase 1

**Deliverables**:

- [ ] `project/contracts/SimWorld.Time/CanonicalTick.cs`
- [ ] `project/contracts/SimWorld.Time/EpochMarker.cs`
- [ ] `project/plugins/SimWorld.Time.Runtime/CanonicalClock.cs`
- [ ] Unit tests

**Estimated Time**: 2 days

---

### Phase 4: ArangoDB Integration (Complexity: Medium)

**Goal**: Persist events and world state to ArangoDB

**Steps**:

1. Set up ArangoDB connection management
2. Create `events` collection schema
3. Create `worlds` collection schema
4. Define indexes (tick, domainLayer, eventType)
5. Implement `WorldRepository`
6. Implement `EventRepository`
7. Write integration tests (requires Docker ArangoDB)

**Dependencies**: Phase 1, Phase 2

**Deliverables**:

- [ ] `project/plugins/SimWorld.Storage.ArangoDB/ArangoDbContext.cs`
- [ ] `project/plugins/SimWorld.Storage.ArangoDB/Repositories/WorldRepository.cs`
- [ ] `project/plugins/SimWorld.Storage.ArangoDB/Repositories/EventRepository.cs`
- [ ] `project/scripts/arangodb/create-collections.aql`
- [ ] Integration tests with Docker Compose

**Estimated Time**: 3-4 days

---

### Phase 5: ECS Infrastructure (Complexity: Medium)

**Goal**: Wrap Arch ECS for simulation

**Steps**:

1. Create `SimulationWorld` wrapper around Arch.Core.World
2. Create `BaseSystem` abstract class
3. Implement `SystemScheduler` for ordered execution
4. Create base component types (`TickComponent`, `IdComponent`)
5. Integrate with canonical clock
6. Write unit tests

**Dependencies**: Phase 3

**Deliverables**:

- [ ] `project/plugins/SimWorld.Ecs/SimulationWorld.cs`
- [ ] `project/plugins/SimWorld.Ecs/BaseSystem.cs`
- [ ] `project/plugins/SimWorld.Ecs/SystemScheduler.cs`
- [ ] `project/plugins/SimWorld.Ecs/Components/TickComponent.cs`
- [ ] Unit tests

**Estimated Time**: 3 days

---

### Phase 6: World Service & Genesis (Complexity: Medium)

**Goal**: Create worlds with genesis events

**Steps**:

1. Implement `WorldService.CreateWorld()`
2. Emit genesis event with null previous hash
3. Compute genesis hash
4. Persist world record and genesis event
5. Write integration tests

**Dependencies**: Phase 2, Phase 4

**Deliverables**:

- [ ] `project/plugins/SimWorld.Core/WorldService.cs`
- [ ] Genesis event emission
- [ ] Integration tests (world creation end-to-end)

**Estimated Time**: 2 days

---

### Phase 7: Projectors & Replay (Complexity: Complex)

**Goal**: Rebuild state from event stream

**Steps**:

1. Define `IProjector` interface
2. Implement `WorldStateProjector` (handles Genesis, EpochStart, etc.)
3. Implement `ReplayEngine` (loads events, applies to projectors)
4. Add snapshot support (optional, for performance)
5. Write oracle tests (determinism verification)

**Dependencies**: Phase 2, Phase 4, Phase 6

**Deliverables**:

- [ ] `project/contracts/SimWorld.Abstractions/IProjector.cs`
- [ ] `project/plugins/SimWorld.Projectors/WorldStateProjector.cs`
- [ ] `project/plugins/SimWorld.Projectors/ReplayEngine.cs`
- [ ] Oracle tests (same seed → same events)

**Estimated Time**: 4-5 days

---

### Phase 8: Testing & Documentation (Complexity: Medium)

**Goal**: Comprehensive test coverage and documentation

**Steps**:

1. Write remaining unit tests (80%+ coverage)
2. Write integration tests (ArangoDB, ECS, event flow)
3. Write oracle tests (determinism, replay, hash integrity)
4. Add XML comments to all public APIs
5. Update README with examples
6. Run pre-commit hooks

**Dependencies**: All previous phases

**Deliverables**:

- [ ] 80%+ test coverage
- [ ] All oracle tests passing
- [ ] XML documentation complete
- [ ] README updated
- [ ] Pre-commit hooks passing

**Estimated Time**: 3-4 days

---

## 3. Data Models

### 3.1 Event Schemas

#### WorldEvent Schema

**File**: `project/schemas/world-event.schema.json`

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "title": "WorldEvent",
  "description": "Immutable event in the world's hash-chained event log",
  "type": "object",
  "properties": {
    "id": { "type": "string", "format": "uuid" },
    "schemaVersion": { "type": "integer", "minimum": 1 },
    "tick": { "type": "integer", "minimum": 0 },
    "eventType": {
      "type": "string",
      "enum": ["Genesis", "EpochStart", "EpochEnd", "PhaseTransition"]
    },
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
    "previousHash": { "type": ["string", "null"] },
    "hash": { "type": "string" },
    "payload": { "type": "object" },
    "causalEventId": { "type": ["string", "null"] },
    "causalChainId": { "type": ["string", "null"] }
  },
  "required": [
    "id",
    "schemaVersion",
    "tick",
    "eventType",
    "domainLayer",
    "entityType",
    "entityId",
    "hash",
    "payload"
  ]
}
```

**When Emitted**: Every significant world change

**Significance Policy**:

- Genesis: Always emit
- EpochStart/End: Always emit
- PhaseTransition: Always emit

---

### 3.2 Entity Models

#### World Record

**Collection**: `worlds`

```csharp
public record World
{
    public string Id { get; init; }             // "world_001"
    public int Seed { get; init; }              // 12345
    public long CurrentTick { get; init; }      // 0 to ∞
    public string CurrentPhase { get; init; }   // "Geological", "Biological", etc.
    public string GenesisHash { get; init; }    // Hash of genesis event
    public string CurrentHash { get; init; }    // Hash of latest event
    public long CreatedAt { get; init; }        // Unix timestamp
    public long UpdatedAt { get; init; }        // Unix timestamp
}
```

---

### 3.3 Graph Relationships

For Phase 1 (foundation), there are **no edges** yet. Edges will be added by domain layers:

**Future edges** (not in this feature):

- `evolves_from` (species → species, language → language)
- `derived_from` (lexeme → lexeme)
- `belongs_to` (settlement → culture)
- `located_in` (entity → region)

**Collections for Phase 1**:

- `worlds` - World records
- `events` - WorldEvent documents

**Indexes**:

```aql
-- Index on tick for range queries
CREATE INDEX events_tick ON events (tick)

-- Index on domainLayer for filtering
CREATE INDEX events_domain ON events (domainLayer)

-- Index on eventType for filtering
CREATE INDEX events_type ON events (eventType)

-- Compound index for common queries
CREATE INDEX events_tick_domain ON events (tick, domainLayer)
```

---

## 4. ECS Architecture

### 4.1 Components (Data Only)

#### TickComponent

```csharp
public struct TickComponent
{
    public long CreatedAt;    // Tick when entity was created
    public long UpdatedAt;    // Tick when entity was last modified
}
```

#### IdComponent

```csharp
public struct IdComponent
{
    public string Value;      // Unique entity ID ("plate_001", "species_042")
}
```

**Note**: More components will be added by domain layers (GeologyComponent, LanguageComponent, etc.)

---

### 4.2 Systems (Behavior Only)

For Phase 1, we create the **infrastructure** for systems, but no domain-specific systems yet.

#### BaseSystem (Abstract)

```csharp
public abstract class BaseSystem<TWorld, TDelta>
{
    protected TWorld World { get; init; }
    protected IEventStore EventStore { get; init; }
    protected ICanonicalClock Clock { get; init; }

    public abstract void Update(in TDelta deltaTime);
}
```

**Usage by domain layers**:

```csharp
public class GeologyEvolutionSystem : BaseSystem<Arch.Core.World, float>
{
    public override void Update(in float deltaTime)
    {
        // Query geology components
        // Emit PlateUplift, PlateCollision events
    }
}
```

---

### 4.3 Query Patterns

#### Query All Entities with Tick Component

```csharp
var query = new QueryDescription().WithAll<TickComponent>();

World.Query(in query, (ref TickComponent tick) => {
    // Process entities
});
```

#### Query Entities Created After Specific Tick

```csharp
var query = new QueryDescription().WithAll<TickComponent>();

World.Query(in query, (ref TickComponent tick) => {
    if (tick.CreatedAt > 1000)
    {
        // Process
    }
});
```

---

## 5. Integration Points

### 5.1 Event Flow

```
┌─────────────┐
│  ECS System │
└──────┬──────┘
       │ (calls)
       ▼
┌─────────────────┐
│ Domain Service  │ (e.g., WorldService.CreateWorld())
└────────┬────────┘
         │ (creates)
         ▼
   ┌──────────┐
   │WorldEvent│
   └─────┬────┘
         │ (appends to)
         ▼
┌──────────────────┐
│   EventStore     │ (computes hash, links chain)
└────────┬─────────┘
         │ (persists via)
         ▼
┌──────────────────┐
│  EventRepository │
└────────┬─────────┘
         │ (writes to)
         ▼
    ┌─────────┐
    │ArangoDB │
    └─────────┘
```

---

### 5.2 Required Contracts

#### IEventStore

```csharp
public interface IEventStore
{
    Task<WorldEvent> AppendEvent(WorldEvent evt);
    Task<WorldEvent?> GetLastEvent(string worldId);
    Task<IEnumerable<WorldEvent>> QueryEvents(EventQuery query);
    Task<HashChainVerificationResult> VerifyIntegrity(string worldId);
}
```

#### ICanonicalClock

```csharp
public interface ICanonicalClock
{
    CanonicalTick CurrentTick { get; }
    void Advance(long ticks = 1);
    EpochMarker CurrentEpoch { get; }
}
```

#### IWorldRepository

```csharp
public interface IWorldRepository
{
    Task<World> Create(WorldParameters parameters);
    Task<World?> GetById(string id);
    Task Update(World world);
    Task<bool> Exists(string id);
}
```

---

### 5.3 Dependencies

**Contract Projects** (no external dependencies):

- `SimWorld.Abstractions` - Base interfaces, WorldEvent
- `SimWorld.Time` - CanonicalTick, ICanonicalClock

**Plugin Projects** (external dependencies allowed):

- `SimWorld.EventSourcing` - Depends on: Abstractions, System.Security.Cryptography
- `SimWorld.Time.Runtime` - Depends on: SimWorld.Time
- `SimWorld.Ecs` - Depends on: Arch (NuGet), Abstractions
- `SimWorld.Storage.ArangoDB` - Depends on: ArangoDB.Client (NuGet), Abstractions
- `SimWorld.Core` - Depends on: EventSourcing, Time.Runtime, Storage.ArangoDB

---

## 6. Testing Strategy

### 6.1 Unit Tests

**Test Project**: `SimWorld.Tests.Unit/`

#### EventStore Tests

```csharp
[Fact]
public void AppendEvent_ShouldComputeCorrectHash()
{
    // Arrange
    var evt = new WorldEvent { /* ... */ };
    var eventStore = new EventStore(mockRepo);

    // Act
    var result = eventStore.AppendEvent(evt);

    // Assert
    result.Hash.Should().Be(ComputeExpectedHash(evt));
}

[Fact]
public void AppendEvent_ShouldLinkPreviousHash()
{
    // Test hash chaining
}
```

#### Hash Chain Verification Tests

```csharp
[Fact]
public async Task VerifyIntegrity_WithValidChain_ReturnsTrue()
{
    // Create chain of 100 events
    // Verify all pass
}

[Fact]
public async Task VerifyIntegrity_WithTamperedEvent_DetectsCorruption()
{
    // Create chain, mutate event 50
    // Verify detection
}
```

---

### 6.2 Integration Tests

**Test Project**: `SimWorld.Tests.Integration/`

#### End-to-End World Creation

```csharp
[Fact]
public async Task CreateWorld_ShouldEmitGenesisAndPersist()
{
    // Requires Docker Compose with ArangoDB

    // Arrange
    var worldService = GetIntegrationTestService();

    // Act
    var world = await worldService.CreateWorld(new WorldParameters { Seed = 12345 });

    // Assert
    world.Should().NotBeNull();
    world.GenesisHash.Should().NotBeNullOrEmpty();

    // Verify in ArangoDB
    var events = await eventRepo.QueryEvents(new EventQuery { WorldId = world.Id });
    events.Should().ContainSingle(e => e.EventType == "Genesis");
}
```

---

### 6.3 Oracle Tests

**Test Project**: `SimWorld.Tests.Oracle/`

#### Determinism Test

```csharp
[Fact]
public async Task SameSeed_ProducesSameEvents()
{
    // Create world with seed 12345, emit 1000 events
    var world1 = await CreateAndSimulate(seed: 12345, ticks: 1000);

    // Create world with same seed, emit 1000 events
    var world2 = await CreateAndSimulate(seed: 12345, ticks: 1000);

    // Assert event sequences are identical
    world1.Events.Should().BeEquivalentTo(world2.Events);
    world1.CurrentHash.Should().Be(world2.CurrentHash);
}
```

#### Replay Test

```csharp
[Fact]
public async Task ReplayFromGenesis_RebuildsCorrectState()
{
    // Create world, emit 10k events, snapshot state
    var originalState = await CreateAndSnapshot(ticks: 10000);

    // Replay from genesis
    var replayedState = await ReplayFromGenesis(originalState.WorldId);

    // Assert states match
    replayedState.Should().BeEquivalentTo(originalState);
}
```

---

## 7. File Structure

```
sim-world/
├── project/
│   ├── schemas/
│   │   ├── world-event.schema.json
│   │   └── world-parameters.schema.json
│   │
│   ├── contracts/
│   │   ├── SimWorld.Abstractions/
│   │   │   ├── WorldEvent.cs
│   │   │   ├── IEventStore.cs
│   │   │   ├── IWorldRepository.cs
│   │   │   └── IEventSignificancePolicy.cs
│   │   │
│   │   └── SimWorld.Time/
│   │       ├── CanonicalTick.cs
│   │       ├── ICanonicalClock.cs
│   │       └── EpochMarker.cs
│   │
│   ├── plugins/
│   │   ├── SimWorld.EventSourcing/
│   │   │   ├── EventStore.cs
│   │   │   ├── HashChainVerifier.cs
│   │   │   └── CanonicalJsonSerializer.cs
│   │   │
│   │   ├── SimWorld.Time.Runtime/
│   │   │   └── CanonicalClock.cs
│   │   │
│   │   ├── SimWorld.Ecs/
│   │   │   ├── SimulationWorld.cs
│   │   │   ├── BaseSystem.cs
│   │   │   ├── SystemScheduler.cs
│   │   │   └── Components/
│   │   │       ├── TickComponent.cs
│   │   │       └── IdComponent.cs
│   │   │
│   │   ├── SimWorld.Storage.ArangoDB/
│   │   │   ├── ArangoDbContext.cs
│   │   │   └── Repositories/
│   │   │       ├── WorldRepository.cs
│   │   │       └── EventRepository.cs
│   │   │
│   │   ├── SimWorld.Core/
│   │   │   └── WorldService.cs
│   │   │
│   │   └── SimWorld.Projectors/
│   │       ├── IProjector.cs (interface)
│   │       ├── WorldStateProjector.cs
│   │       └── ReplayEngine.cs
│   │
│   ├── scripts/
│   │   └── arangodb/
│   │       └── create-collections.aql
│   │
│   └── tests/
│       ├── SimWorld.Tests.Unit/
│       ├── SimWorld.Tests.Integration/
│       └── SimWorld.Tests.Oracle/
```

---

## 8. Risks & Mitigations

### Risk 1: Hash Chain Performance Degradation

**Impact**: High
**Likelihood**: Medium

**Description**: As event count grows (10M+), hash verification becomes slow

**Mitigation**:

- Use batch verification (verify in chunks)
- Add periodic checkpoints (verify from last checkpoint)
- Consider Merkle tree for layer-wise verification
- Benchmark early and often

---

### Risk 2: ArangoDB Connection Issues

**Impact**: High
**Likelihood**: Low

**Description**: Network issues between Windows dev machine and Mac Mini

**Mitigation**:

- Use connection pooling
- Implement retry logic with exponential backoff
- Add circuit breaker pattern
- Test with Docker Compose locally

---

### Risk 3: Non-Deterministic Event Emission

**Impact**: Critical
**Likelihood**: Medium

**Description**: Random values or timestamps leak into events, breaking replay

**Mitigation**:

- Strict rule: No `DateTime.Now`, no `Random()` without seed
- All randomness seeded from world seed + tick
- Oracle tests catch non-determinism early
- Code review checklist includes determinism check

---

### Risk 4: Schema Evolution Breaks Replay

**Impact**: High
**Likelihood**: Medium

**Description**: Changing event schema breaks replay of old events

**Mitigation**:

- Version all event schemas (`schemaVersion` field)
- Write migration logic for schema upgrades
- Test replay across schema versions
- Document breaking changes in RFC

---

## 9. Performance Considerations

### Event Volume

**Expected**: 10M+ events for full world simulation

**Optimization**:

- Index on `tick`, `domainLayer`, `eventType`
- Consider partitioning events by tick range
- Archive old events (optional)

---

### Query Complexity

**Expected**: Graph traversals of 10+ generations

**Optimization**:

- Indexes on edge collections (`_from`, `_to`)
- Limit traversal depth in queries
- Cache frequently accessed paths

---

### Memory Usage

**Expected**: 100k+ entities in ECS at peak

**Optimization**:

- Arch ECS is cache-friendly (contiguous memory)
- Use structs for components (value types)
- Limit component size (< 64 bytes ideal)

---

### Hash Computation

**Expected**: 1000s of events per second during simulation

**Optimization**:

- Use `SHA256` (fast, hardware-accelerated on modern CPUs)
- Canonical JSON serialization is O(n log n) (sorting keys)
- Consider pre-computing hashes in batches

---

## 10. Migration Strategy

### Breaking Changes

This is **Phase 1** - no breaking changes yet (greenfield)

### Schema Evolution

**Event Schema Versioning**:

```csharp
public record WorldEvent
{
    public int SchemaVersion { get; init; } = 1; // Start at v1
    // ...
}
```

**Migration Path**:

1. Add new schema version (v2)
2. Write migration logic (v1 → v2)
3. Replay old events with migration
4. Document in RFC-011

---

## 11. Open Questions

### Resolved

- [x] Event storage: Documents ✅
- [x] Hash algorithm: SHA256 ✅
- [x] ECS framework: Arch ✅

### Still Open

- [ ] Event retention: Keep all or archive after N ticks?
- [ ] Snapshot frequency: Every 1M ticks? On-demand?
- [ ] Multi-world: Same database or separate databases?
- [ ] Real blockchain: Anchor hashes to Ethereum/Solana?

---

## Appendix

### Architecture Diagram

```
┌──────────────────────────────────────────────────────────────┐
│                      Sim-World Foundation                     │
├──────────────────────────────────────────────────────────────┤
│                                                               │
│  ┌─────────────┐      ┌──────────────┐     ┌──────────────┐ │
│  │ ECS System  │─────▶│Domain Service│────▶│  EventStore  │ │
│  └─────────────┘      └──────────────┘     └──────┬───────┘ │
│         │                                          │         │
│         │                                          ▼         │
│         │                                   ┌──────────────┐ │
│         │                                   │ Repository   │ │
│         │                                   └──────┬───────┘ │
│         ▼                                          │         │
│  ┌─────────────┐                                  ▼         │
│  │ Components  │                            ┌──────────────┐ │
│  └─────────────┘                            │  ArangoDB    │ │
│                                             └──────────────┘ │
│  ┌─────────────┐      ┌──────────────┐                      │
│  │Canonical    │─────▶│Simulation    │                      │
│  │Clock        │      │Scheduler     │                      │
│  └─────────────┘      └──────────────┘                      │
│                                                               │
└──────────────────────────────────────────────────────────────┘
```

---

### AQL Query Examples

#### Query All Events for a World

```aql
FOR evt IN events
  FILTER evt.worldId == @worldId
  SORT evt.tick ASC
  RETURN evt
```

#### Query Events by Domain and Tick Range

```aql
FOR evt IN events
  FILTER evt.worldId == @worldId
    AND evt.domainLayer == @domain
    AND evt.tick >= @tickStart
    AND evt.tick <= @tickEnd
  SORT evt.tick ASC
  RETURN evt
```

#### Verify Hash Chain

```aql
// Load all events in order
FOR evt IN events
  FILTER evt.worldId == @worldId
  SORT evt.tick ASC
  RETURN {
    id: evt.id,
    hash: evt.hash,
    previousHash: evt.previousHash
  }
```

---

### References

- [Spec](./spec.md)
- [RFC-001: Architecture](../../../docs/rfcs/001-sim-world-architecture.md)
- [RFC-002: Event Sourcing](../../../docs/rfcs/002-event-sourcing-hash-chain.md)
- [Constitution](../../memory/constitution.md)
- [Arch ECS Documentation](https://github.com/genaray/Arch)
- [ArangoDB C# Driver](https://github.com/ra0o0f/arangoclient.net)
