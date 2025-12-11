# RFC-022: Domain-Sliced Project Organization (Contracts, Plugins, ECS)

## Status: Draft

## Author: (TBD)

## Created: 2025-12-03

---

## 1. Executive Summary

This RFC defines a **domain-sliced project organization** for Sim-World that combines:

- The existing **`contracts/` vs `plugins/` layering** from RFC-001, and
- A consistent **vertical slice per domain** (e.g., Climate, Geology, Species).

It uses **Climate** as the concrete example and establishes patterns that other domains (Geology, Species, Culture, etc.) should follow.

---

## 2. Motivation

### 2.1 Current Pain Points

The current layout under `project/contracts` and `project/plugins` exhibits:

- **Scattered domain code**:
  - Events, ECS components, and systems are spread across multiple assemblies (`SimWorld.Abstractions`, `SimWorld.Events`, `SimWorld.Ecs`, `SimWorld.Core`, etc.).
  - It is not obvious where to put new domain-specific code (e.g., Climate-related events or systems).
- **Weak discoverability**:
  - There is no single place to browse "everything related to Climate" or any other domain.
- **Drift from RFC-001 project structure**:
  - RFC-001 defines `contracts/` vs `plugins/` clearly, but does not prescribe how to organize **per-domain ECS components vs systems**.

### 2.2 Goals

This RFC aims to:

1. **Clarify "what goes where" for each domain** (Climate, Geology, Species, Culture, etc.).
2. **Align domain code with the contracts/plugins split** from RFC-001.
3. **Standardize ECS placement**:
   - ECS components, entities, and systems live in **plugins**.
   - Contracts remain ECS-agnostic (domain models + service interfaces).
4. Provide a **repeatable pattern** that can be piloted for Climate and then applied to other domains.

---

## 3. Design Overview

### 3.1 Two Axes of Organization

This RFC combines two orthogonal axes:

1. **Layering (from RFC-001)**

   - `contracts/` = **What**
     - Interfaces, models, DTOs, service contracts.
     - No external dependencies (beyond low-level libraries like `System.*`).
   - `plugins/` = **How**
     - Implementations, ECS systems, storage adapters, orchestration.
     - May depend on external libraries (Arch ECS, RulesEngine, ArangoDB client, etc.).

2. **Domain Vertical Slice**
   - Each domain has a logical root such as:
     - `SimWorld.Climate`
     - `SimWorld.Geology`
     - `SimWorld.Species`
     - `SimWorld.Settlement`
     - `SimWorld.Culture`
   - Under each domain, we partition code into:
     - `Abstractions` (contracts)
     - `Events` (domain-specific events)
     - `Ecs` (ECS-related artifacts living in plugins)

### 3.2 Climate Example Layout

The proposed layout for **Climate** is:

```text
project/
  contracts/
    SimWorld.Climate/
      Abstractions/
      Events/
      Services/
        IService.cs
        ProxyService.cs

  plugins/
    SimWorld.Climate/
      Ecs/
        Components/
        Entities/
        Systems/
      Services/
        Service.cs
```

Key points:

- **Contracts side (`project/contracts`)**

  - `SimWorld.Climate/Abstractions`:
    - Domain contracts (e.g., `IClimateProfile`, `ClimateBand`, `PrecipitationPattern`).
    - Pure models and interfaces.
  - `SimWorld.Climate/Events`:
    - Domain-specific events for the Climate layer (e.g., `IceAgeStarted`, `WarmingPeriod`, `ClimateBandShift`).
    - Built on top of the core `WorldEvent` definition from RFC-002 and core abstractions from `SimWorld.Abstractions`.
  - `SimWorld.Climate/Ecs/Components`:
    - ECS components expressed as Arch-compatible data types (e.g., `TemperatureComponent`, `ClimateZoneComponent`).
  - `SimWorld.Climate/Ecs/Entities`:
    - Entity definitions / archetypes, i.e., which components make up which logical entity types.
    - No Arch runtime usage here; this is still part of the contracts layer.

- **Plugins side (`project/plugins`)**
  - `SimWorld.Climate/Ecs/Systems`:
    - ECS systems and scheduling logic that operate on the Climate components and entities.
    - Depend on:
      - `SimWorld.Abstractions`
      - `SimWorld.Time`
      - `SimWorld.Climate` contracts (Abstractions, Events, Ecs/Components, Ecs/Entities)
      - ECS runtime (`SimWorld.Ecs`).
  - `SimWorld.Climate/Services`:
    - Domain service implementations (e.g., `ClimateService`) that act as the **top-level façade** for hosts and APIs.
    - Orchestrate ECS worlds and systems and coordinate with the event store.

---

## 4. Detailed Rules

### 4.1 Contracts: `SimWorld.{Domain}`

For each domain `{Domain}` (Climate, Geology, Species, Culture, etc.), contracts are placed under:

```text
project/contracts/SimWorld.{Domain}/
  Abstractions/
  Events/
  Services/
```

**Rules:**

- **No external dependencies** beyond the common Sim-World contract assemblies and standard library.
- **No side effects or behavior**:
  - No direct persistence.
  - No network calls.
  - No ECS runtime usage (no `World`, `SystemScheduler`, etc.).
- Contracts define domain models, DTOs, and service interfaces; **all ECS details live in plugins**.

Contracts may depend on:

- `SimWorld.Abstractions` (core primitives, base interfaces, `WorldEvent` envelope, ECS markers).
- Other **contract assemblies** where necessary (e.g., `SimWorld.Time`, `SimWorld.Spatial`).

### 4.2 Plugins: `SimWorld.{Domain}`

Plugins for each domain `{Domain}` live under:

```text
project/plugins/SimWorld.{Domain}/
  Ecs/
    Components/
    Entities/
    Systems/
  Services/
    Service.cs
  (future: Pipelines/, Materializers/, etc.)
```

**Rules:**

- May depend on external libraries (Arch ECS, RulesEngine, ArangoDB client, logging, DI, etc.).
- Implement **behavior**:
  - ECS components, entities, and systems that together model the simulation state and behavior for the domain.
  - Domain services that encapsulate complex orchestration logic and expose a stable entry point for hosts/APIs.
- Must **not** write directly to storage (follows RFC-001 §3.5 data flow):
  - **Clients/hosts** call domain services.
  - **Domain services** orchestrate ECS runtime (worlds + systems) and interact with the event store.
  - **ECS systems** never talk directly to ArangoDB or repositories; they emit events and modify components.
  - **Event store** persists events and projectors/repositories materialize state into ArangoDB.

Plugins may depend on:

- Contract assemblies for the same domain (`SimWorld.{Domain}` contracts).
- Cross-domain contracts where needed (e.g., `SimWorld.Spatial`).
- Core runtime plugins (e.g., `SimWorld.Ecs`, `SimWorld.EventSourcing`, `SimWorld.Storage.ArangoDB`).

### 4.3 Events: Domain-Specific vs Global

Events are split into two conceptual layers:

1. **Global event envelope and infrastructure**

   - Defined by RFC-002 (event sourcing and hash chain) and RFC-001 (`WorldEvent` sketch).
   - Implemented in:
     - `SimWorld.Abstractions` (core `WorldEvent` contract, base interfaces)
     - `SimWorld.EventSourcing` (event store, dispatch, hash-chain validation, hosting glue)

2. **Domain-specific event payloads**
   - Defined per domain in `SimWorld.{Domain}/Events`.
   - Example (Climate): `IceAgeStarted`, `WarmingPeriod`, `ClimateZoneShift`.

**Rules:**

- **Domain-specific events** SHOULD live in each domain’s `Events` area:

  ```text
  project/contracts/SimWorld.Climate/Events/
  project/contracts/SimWorld.Geology/Events/
  project/contracts/SimWorld.Species/Events/
  ...
  ```

- Domain events:

  - Are DTOs/records that describe the payload of a `WorldEvent` for that domain.
  - Do not contain behavior.
  - Are serializable via the schema-first tooling pipeline (RFC-021).

- **Existing `SimWorld.Events` project** (if present) remains a **valid transitional home** for shared or legacy events.
  - New domain work SHOULD prefer the domain-sliced structure.
  - Migration from `SimWorld.Events` to per-domain `SimWorld.{Domain}.Events` can be done incrementally.

### 4.4 ECS Placement

This RFC clarifies that ECS is a **plugin-only concern**:

- **Contracts**

  - Do not define ECS components, entities, or systems.
  - May define DTOs/state models that plugin ECS maps to/from as needed.

- **Plugins**
  - All ECS artifacts (components, entities, systems) live under `SimWorld.{Domain}/Ecs` in plugins.
  - `SimWorld.Ecs` continues to host the shared runtime (worlds, scheduler, base systems) as per RFC-012.
  - Domain-specific ECS code in `plugins/SimWorld.{Domain}/Ecs` integrates with this runtime.

### 4.5 Domain Services (Façade over ECS)

This RFC adopts a **service-first** view of domain orchestration:

- Domain services are the **top-level façade** that hosts, APIs, and tools call.
- ECS runtime and systems are treated as **internal implementation details** used by services.

**Contracts:**

- Each domain defines service interfaces under `SimWorld.{Domain}/Services` in contracts. Within a per-domain namespace (e.g., `SimWorld.Climate.Services`), generic names such as `IService` are acceptable, and a corresponding `ProxyService` is always generated from that interface:

  ```text
  project/contracts/SimWorld.Climate/Services/
    IService.cs       # canonical domain service contract
    ProxyService.cs   # source-generated proxy implementing IService

  project/contracts/SimWorld.Culture/Services/
    IService.cs
    ProxyService.cs
  ```

- Service interfaces:
  - Express operations in domain terms (e.g., "advance climate by N ticks for world X").
  - Do not depend on ECS runtime types or infrastructure-specific concerns.
  - Serve as the single source of truth for code generation of `ProxyService`.

**Plugins:**

- Implementations live under `SimWorld.{Domain}/Services` in plugins. Within a per-domain namespace, the primary implementation can be named `Service`:

  ```text
  project/plugins/SimWorld.Climate/Services/
    Service.cs        # implements IService (real domain implementation)
  ```

- Domain services:

  - Provide the **primary behavioral entry point** for the domain.
  - ARE invoked via `ProxyService`, which is registered as the DI binding for `IService`.
  - MAY create/configure/obtain ECS worlds from `SimWorld.Ecs` and run ECS systems.
  - MAY also implement behavior using plain object-oriented code without ECS, where appropriate.
  - Always use the event store and repositories for persistent state changes, as described in RFC-001 and RFC-002.

- `ProxyService` semantics:

  - Is **source-generated** from `IService` and implements the same interface.
  - Is the type that DI binds to `IService` in hosts.
  - Obtains one or more concrete `Service` implementations via a **registry** (plugin/host infrastructure), based only on the `IService` contract and registration metadata.
  - Delegates incoming `IService` calls to the selected `Service` implementation(s).
  - Does **not** reference concrete `Service` types directly; selection is driven entirely by the registry.

- `Service` implementations:
  - Implement `IService` in plugin assemblies.
  - Are discovered/registered with the registry used by `ProxyService`.
  - Do not need to know that calls are entering through a generated proxy.
- ECS systems:
  - Never depend on service interfaces.
  - Focus on pure simulation logic, reading/writing components and emitting events when used.

### 4.6 Plugin Packaging & NuGet Distribution

- Each `project/plugins/SimWorld.{Domain}` project is intended to be built and shipped as a **NuGet package** that serves as a plugin assembly for that domain (e.g., `SimWorld.Climate`, `SimWorld.Culture`).
- These plugin packages:
  - Contain `Service` implementations of `IService` (and any additional plugin types) for the domain.
  - Implement or wrap PluginArchi abstractions so they can be discovered and registered into a **PluginArchi `IPluginRegistry` / `ITypedPluginRegistry<T>`** at runtime.
  - Are loaded by a PluginArchi-compatible host as described in PluginArchi RFC-0005 (hosting) and made available to selection strategies from PluginArchi RFC-0004 (registry & selectors).
- `ProxyService` uses the underlying PluginArchi registry/selector abstractions to find and delegate to the appropriate `Service` implementation(s) without static references to concrete plugin types.

### 4.7 Storage Layout (Contracts vs Backends)

This RFC defines a **three-capability storage architecture** that enables independent backend selection for events, documents, and graphs.

#### 4.7.1 Storage Capabilities

Sim-World has three orthogonal storage concerns:

| Capability         | Purpose                                    | Core Interface     | Example Backends                   |
| ------------------ | ------------------------------------------ | ------------------ | ---------------------------------- |
| **Event Store**    | Immutable append-only log with hash chains | `IEventStore`      | ArangoDB, PostgreSQL, EventStoreDB |
| **Document Store** | Materialized entity CRUD operations        | `IDocumentStore`   | ArangoDB, MongoDB, PostgreSQL      |
| **Graph Store**    | Relationship traversal and path queries    | `IGraphStore`      | ArangoDB, Neo4j, PostgreSQL (CTEs) |
| **Time Series**    | High-volume metric & telemetry storage     | `ITimeSeriesStore` | QuestDB, InfluxDB, TimescaleDB     |

**Key principle:** These capabilities are **independent** - hosts can mix and match backends based on operational requirements (e.g., ArangoDB for events + QuestDB for metrics).

#### 4.7.2 Storage Abstractions (Contracts)

Storage-agnostic interfaces are defined in `project/contracts/SimWorld.Abstractions/Storage/`:

- **`IEventStore`**

  - `AppendAsync()` - Add events with automatic hash chain maintenance
  - `GetEventsAsync()` - Query events with filtering (tick range, domain layer, entity type)
  - `VerifyChainAsync()` - Validate hash chain integrity
  - `CreateGenesisAsync()` - Initialize world with genesis event
  - Reference: RFC-002 (Event Sourcing & Hash Chain)

- **`IDocumentStore`**

  - `GetAsync<T>()`, `QueryAsync<T>()` - Fetch documents with optional filtering
  - `UpsertAsync<T>()`, `DeleteAsync()` - Modify documents
  - `BulkInsertAsync<T>()` - Batch operations for materialization
  - Used by: Projectors, domain repositories

- **`IGraphStore`**

  - `TraverseOutboundAsync<T>()`, `TraverseInboundAsync<T>()`, `TraverseAnyAsync<T>()` - Edge traversal
  - `ShortestPathAsync<T>()` - Path finding
  - `CreateEdgeAsync()`, `DeleteEdgeAsync()` - Edge management
  - Used by: Readers for ancestry, etymology, causality queries

- **`ITimeSeriesStore`**

  - `WriteMetricAsync()` - Ingest high-frequency simulation data
  - `QueryRangeAsync()` - Retrieve metrics over time windows
  - `DownsampleAsync()` - Aggregate historical data
  - Used by: Climate models, population tracking, performance monitoring

- **`ISnapshotStore`**
  - `SaveSnapshotAsync()`, `GetNearestSnapshotAsync()` - World state snapshots for replay acceleration

**Additional abstractions (to be added):**

- **`IProjectionStore`** - Checkpoint and materialization metadata storage
  - `SaveCheckpointAsync()`, `GetCheckpointAsync()` - Track projection progress
  - Decouples projection infrastructure from specific backends

#### 4.7.3 Backend Plugin Structure

Backend implementations are organized by **capability** under `project/plugins/`:

```text
project/plugins/

  # Capability-specific backends
  SimWorld.Storage.Events.ArangoDB/
    - Implements: IEventStore
    - Dependencies: ArangoDB.Client

  SimWorld.Storage.Documents.ArangoDB/
    - Implements: IDocumentStore, domain repositories
    - Dependencies: ArangoDB.Client

  SimWorld.Storage.Documents.MongoDB/
    - Implements: IDocumentStore, domain repositories
    - Dependencies: MongoDB.Driver

  SimWorld.Storage.Graphs.ArangoDB/
    - Implements: IGraphStore
    - Dependencies: ArangoDB.Client

  SimWorld.Storage.Graphs.Neo4j/
    - Implements: IGraphStore
    - Dependencies: Neo4j.Driver

  SimWorld.Storage.TimeSeries.QuestDB/
    - Implements: ITimeSeriesStore
    - Dependencies: Npgsql (Postgres wire) or InfluxDB.Client

  # Unified backend (for databases supporting multiple capabilities)
  SimWorld.Storage.Unified.ArangoDB/
    - Implements: IEventStore, IDocumentStore, IGraphStore
    - Optimized for all-ArangoDB deployments (single connection pool)
    - Dependencies: All three capability plugins above
```

**Rules for backend plugins:**

1. **Single responsibility** - Each plugin implements one capability (events, documents, or graphs)
2. **PluginArchi integration** - All plugins expose registration via PluginArchi abstractions
3. **Configuration-driven selection** - Backends selected via DI registration, not compile-time references
4. **Independent versioning** - Each backend plugin has its own version and release cycle

**Unified backend pattern:**

For databases that naturally support multiple capabilities (e.g., ArangoDB, PostgreSQL), the **unified plugin** pattern provides:

- Single connection pool across all capabilities
- Optimized cross-capability operations (e.g., graph queries on materialized documents)
- Simplified configuration for single-database deployments
- Internally delegates to capability-specific implementations

#### 4.7.4 Configuration & Dependency Injection

**Host registration example:**

```csharp
// Option 1: Unified backend (simple, optimized for single DB)
services.AddArangoDbStorage(config); // Registers all three capabilities

// Option 2: Hybrid backends (best-of-breed selection)
services
    .AddArangoDbEventStore(eventConfig)
    .AddMongoDbDocumentStore(docConfig)
    .AddNeo4jGraphStore(graphConfig);

// Option 3: Profile-based configuration
services.AddStorageBackends(context.Configuration.GetSection("StorageProfile"));
```

**Storage profile example (appsettings.json):**

```json
{
  "StorageProfile": {
    "Events": "ArangoDB",
    "Documents": "MongoDB",
    "Graphs": "Neo4j"
  },
  "ArangoDB": { "Url": "http://localhost:8529", "Database": "simworld" },
  "MongoDB": { "ConnectionString": "mongodb://localhost:27017" },
  "Neo4j": { "Uri": "bolt://localhost:7687" }
}
```

#### 4.7.5 Domain Repositories

Domain-specific repositories (e.g., `ICultureRepository`, `ISettlementRepository`) are:

- **Interfaces** defined in `project/contracts/SimWorld.Abstractions/` (storage-agnostic)
- **Implementations** provided by document store backend plugins
- **Registration** via `services.AddDomainRepositories()` extension method

**Implementation strategies:**

1. **Per-backend implementations** (current approach)

   - Each document backend provides repository implementations
   - Allows backend-specific optimizations
   - More code, but full control

2. **Generic repositories** (future option)
   - Single `GenericDocumentRepository<T>` backed by `IDocumentStore`
   - Less code, but may sacrifice backend-specific features
   - Recommended for new repositories

**Recommendation:** Use per-backend implementations for now, migrate to generic repositories as patterns stabilize.

#### 4.7.6 Materialization Infrastructure Decoupling

Projection infrastructure (projectors, readers, checkpoint management) must **not depend on specific backends**:

- **Current state:** `ArangoProjectionContext`, `CheckpointManager` have direct ArangoDB dependencies
- **Target state:** All infrastructure uses `IProjectionStore` abstraction
- **Migration path:**
  1. Extract `IProjectionStore` interface
  2. Create `ArangoProjectionStore : IProjectionStore` in `SimWorld.Storage.Documents.ArangoDB`
  3. Refactor `ProjectionContext` and `CheckpointManager` to use `IProjectionStore`
  4. Rename `Arango*Reader` classes to neutral names (they already use `IDocumentStore`/`IGraphStore`)

#### 4.7.7 Testing Strategy

**Contract tests** verify backend implementations conform to storage interfaces:

```csharp
// Abstract base test class
public abstract class DocumentStoreContractTests
{
    protected abstract IDocumentStore CreateStore();

    [Fact]
    public async Task Upsert_NewDocument_CanBeRetrieved() { /* ... */ }
}

// Concrete test for each backend
public class ArangoDocumentStoreTests : DocumentStoreContractTests
{
    protected override IDocumentStore CreateStore()
        => new ArangoDocumentStore(/* ... */);
}

public class MongoDocumentStoreTests : DocumentStoreContractTests
{
    protected override IDocumentStore CreateStore()
        => new MongoDocumentStore(/* ... */);
}
```

**In-memory implementations** for fast unit tests:

- `InMemoryEventStore`, `InMemoryDocumentStore`, `InMemoryGraphStore`
- No external dependencies
- Deterministic behavior for testing

#### 4.7.8 Migration Path

**Phase 1 (Current):** Monolithic `SimWorld.Storage.ArangoDB` plugin

**Phase 2 (Next):** Split into capability-specific plugins

1. Create `SimWorld.Storage.Events.ArangoDB/`, `SimWorld.Storage.Documents.ArangoDB/`, `SimWorld.Storage.Graphs.ArangoDB/`
2. Move implementations from monolithic plugin to new plugins
3. Create `SimWorld.Storage.Unified.ArangoDB/` as facade over all three
4. Update DI registration to use new structure
5. **Backward compatibility:** Keep legacy `SimWorld.Storage.ArangoDB` plugin as alias

**Phase 3 (Future):** Add alternative backends

1. Implement `SimWorld.Storage.Documents.MongoDB/` as proof of concept
2. Add contract tests for MongoDB implementation
3. Validate hybrid configuration (ArangoDB events + MongoDB documents)

**Phase 4 (Production):** Operational readiness

1. Performance benchmarking across backends
2. Migration tooling for backend transitions
3. Health checks and monitoring for hybrid configurations

#### 4.7.9 Backend Selection Criteria

**When to use each backend:**

| Backend          | Event Store  | Document Store | Graph Store  | Best For                                    |
| ---------------- | ------------ | -------------- | ------------ | ------------------------------------------- |
| **ArangoDB**     | ✅ Excellent | ✅ Excellent   | ✅ Excellent | All-in-one simplicity, current MVP          |
| **MongoDB**      | ⚠️ Adequate  | ✅ Excellent   | ❌ Poor      | Document-heavy workloads                    |
| **Neo4j**        | ❌ Poor      | ❌ Poor        | ✅ Excellent | Graph-heavy workloads (etymology, ancestry) |
| **PostgreSQL**   | ✅ Excellent | ✅ Excellent   | ⚠️ Adequate  | OLTP, strong consistency                    |
| **EventStoreDB** | ✅ Excellent | ❌ N/A         | ❌ N/A       | Event sourcing specialist                   |

**Recommended configurations:**

- **MVP/Development:** ArangoDB for all (unified backend)
- **Production (scale):** EventStoreDB + ArangoDB (events separate, docs/graphs together)
- **Production (best-of-breed):** EventStoreDB + MongoDB + Neo4j (specialized backends)

**NOTE:** Sim-World does **not** require distributed transactions across backends - event sourcing boundaries are respected, and each capability operates independently.

---

## 5. Climate Domain: Concrete Example

This section shows how to apply the above rules to the Climate domain.

### 5.1 Contracts: `SimWorld.Climate`

```text
project/contracts/SimWorld.Climate/
  Abstractions/
    IClimateProfile.cs
    ClimateBand.cs
    PrecipitationPattern.cs
    ...

  Events/
    IceAgeStarted.cs
    WarmingPeriod.cs
    ClimateBandShifted.cs
    ...

  Services/
    IService.cs
    ProxyService.cs
    ...
```

Contracts for Climate may depend on:

- `SimWorld.Abstractions` (core types and `WorldEvent` envelope).
- `SimWorld.Time` (canonical ticks, epochs).
- `SimWorld.Spatial` (regions, cells) as required by RFC-008 and RFC-019.

### 5.2 Plugins: `SimWorld.Climate`

```text
project/plugins/SimWorld.Climate/
  Ecs/
    Components/
      TemperatureComponent.cs
      HumidityComponent.cs
      ClimateZoneComponent.cs
      ...
    Entities/
      ClimateCell.cs        # composition of spatial + climate components
      ClimateBandRegion.cs  # regional climate aggregate entity
      ...
    Systems/
      ClimateSimulationSystem.cs
      TemperatureDriftSystem.cs
      PrecipitationUpdateSystem.cs
      ...

  Services/
    Service.cs
    ...
```

Climate ECS systems:

- Depend on `SimWorld.Ecs` (runtime), `SimWorld.EventSourcing`, and Climate contracts.
- Read/write Climate ECS components.
- Emit Climate events (e.g., `ClimateBandShifted`) through the event store.
- Follow the data flow rules from RFC-001 §3.5 (systems do not write directly to ArangoDB).

### 5.3 Settlement Domain: Current State and Target Slice

The **Settlement** concept is already present in the codebase as a cross-cutting concern that sits between Culture and Political (see RFC-006 and RFC-INDEX). This RFC clarifies how Settlement fits into the domain-sliced structure.

Current implementation (pre-slice):

- **Contracts**
  - `project/contracts/SimWorld.Abstractions/Settlement/`
    - `Settlement.cs` (includes `Settlement`, `SettlementType`, `PopulationHistoryEntry`)
    - `ISettlementRepository.cs`
- **Plugins**
  - `project/plugins/SimWorld.Ecs/Systems/Settlement/`
    - `SettlementLifecycleSystem.cs`
    - `PopulationDynamicsSystem.cs`
  - `project/plugins/SimWorld.Storage.Documents.ArangoDB/Repositories/ArangoSettlementRepository.cs`
  - `project/plugins/SimWorld.Infrastructure.Materialization/Readers/ArangoSettlementReader.cs`
- **Tests & projectors**
  - `project/tests/SimWorld.Tests.Unit/Projectors/SettlementProjectorTests.cs` and the corresponding projector/read models

Target layout for the **Settlement** domain slice follows the same pattern as Climate:

```text
project/
  contracts/
    SimWorld.Settlement/
      Abstractions/
        Settlement.cs              # domain model + basic value types
        ISettlementRepository.cs   # storage-agnostic repository contract

      Events/
        SettlementFounded.cs
        PopulationGrowth.cs
        PopulationDecline.cs
        SettlementDestroyed.cs
        SettlementRebuilt.cs

      Services/
        IService.cs       # domain service façade (per §4.5)
        ProxyService.cs   # source-generated proxy bound in DI

  plugins/
    SimWorld.Settlement/
      Ecs/
        Components/
        Entities/
        Systems/
          SettlementLifecycleSystem.cs
          PopulationDynamicsSystem.cs

      Services/
        Service.cs        # implements IService, orchestrates ECS + events
```

**Rules for the Settlement slice:**

- **Contracts** remain ECS-agnostic and storage-agnostic, as in §4.1 and §4.7.5.
- **Plugins** host ECS systems and orchestration logic, as in §4.2 and §4.4:
  - `SettlementLifecycleSystem` and `PopulationDynamicsSystem` live under `plugins/SimWorld.Settlement/Ecs/Systems`.
  - Domain services in `plugins/SimWorld.Settlement/Services` act as the façade that hosts/APIs call, following the service-first pattern in §4.5.
- **Storage implementations** continue to live in storage plugins (§4.7):
  - `ArangoSettlementRepository` (and future alternative backends) implement `ISettlementRepository` for the Settlement domain.
  - Readers such as `ArangoSettlementReader` remain in the materialization layer, built on `IDocumentStore`.

**Migration notes:**

- Existing `SimWorld.Abstractions.Settlement` types are the seed for `SimWorld.Settlement/Abstractions` (moved or re-exported as appropriate).
- Existing ECS systems and repositories remain valid during migration; they can be moved into the new projects without breaking the contracts/plugins and storage rules described in this RFC.

### 5.4 Settlement slice rollout status (2025-12-05)

**Completed so far:**

- Introduced neutral `SettlementSummary` DTO in `SimWorld.Abstractions.Settlement` and updated `ISettlementReader` and `IRegionDataAccessor` to depend on it instead of the full domain aggregate.
- Moved the full `Settlement` aggregate and `ISettlementRepository` into `SimWorld.Settlement/Abstractions` and wired `SimWorld.Ecs` systems (`SettlementLifecycleSystem`, `PopulationDynamicsSystem`) to depend on the new domain contracts.
- Updated storage implementations (`SimWorld.Storage.ArangoDB` and `SimWorld.Storage.Documents.ArangoDB`) to implement the domain `ISettlementRepository` and to map to/from the domain `Settlement` aggregate, while readers in `SimWorld.Infrastructure.Materialization` continue to expose `SettlementSummary`.
- Added a `SimWorld.Settlement.Services.Service` façade that orchestrates ECS systems and returns `SettlementSummary` models to callers, following the service-first pattern in §4.5.

**Short-term remaining work:**

- Finish cleaning up global `dotnet build` errors, primarily in `SimWorld.Storage.Documents.ArangoDB` where some repositories still reference non-existent `SimWorld.Storage.ArangoDB.Repositories.Generated.*` DTOs instead of the canonical `SimWorld.Abstractions.Generated.*` DTOs.
- Re-run `dotnet build` and `dotnet test` from `project/` and confirm that the Settlement slice changes introduce no new regressions beyond any pre-existing oracle/spatial test failures.
- Use the completed Settlement slice as a concrete template when rolling out the Time and other domain slices described in §6.2.

---

## 6. Rollout & Migration Strategy

### 6.1 Pilot Domain: Climate

To minimize risk, this RFC recommends using **Climate** as the pilot domain for the domain-sliced structure:

1. **Introduce new projects/folders** under `project/contracts` and `project/plugins` following the layout in §3.2.
2. **Add initial Climate contracts** in `SimWorld.Climate/Abstractions`, `SimWorld.Climate/Events`, and `SimWorld.Climate/Services/IService`.
3. **Create Climate ECS artifacts** in `project/plugins/SimWorld.Climate/Ecs` (components, entities, systems) and wire them into the existing ECS runtime.
4. **Emit Climate events** via `SimWorld.Climate/Events` and integrate them with the event store and hash chain (RFC-002).

### 6.2 Extending to Other Domains

Once the Climate pilot is stable, apply the same pattern to other domains:

- `SimWorld.Geology`
- `SimWorld.Species`
- `SimWorld.Culture`
- `SimWorld.Settlement`
- Others as defined in RFC-001 and related domain RFCs.

Each domain should:

- Introduce `Abstractions`, `Events`, and `Services` under `project/contracts/SimWorld.{Domain}`.
- Introduce `Ecs` (Components/Entities/Systems) under `project/plugins/SimWorld.{Domain}`.

### 6.3 Interaction with Existing Projects

- **`SimWorld.Abstractions`** remains the source of core primitives and cross-cutting interfaces.
- **`SimWorld.Events`** (if present) remains valid for shared or legacy events:
  - New domain work SHOULD prefer the domain-sliced `SimWorld.{Domain}/Events` structure.
  - Legacy events can be migrated gradually as schemas and project references are updated.
- **`SimWorld.Core`** should gradually shed domain-specific systems and components:
  - Climate-specific ECS logic should move to `SimWorld.Climate/Ecs/Systems`.
  - Core remains focused on composition, hosting, and cross-domain orchestration.

---

## 7. Dependencies

This RFC builds on the following RFCs:

- **RFC-001** — Architecture Overview (contracts vs plugins, domain layers).
- **RFC-002** — Event Sourcing & Hash Chain (WorldEvent envelope, hash-chain rules).
- **RFC-005** — Traceable Geology & Climate (domain concepts for Climate and Geology).
- **RFC-008** — Spatial Model & Region Topology (regions as shared spatial primitives).
- **RFC-012** — ECS Architecture & Multi-World (global ECS runtime design).
- **RFC-021** — Schema-Driven Domain Models & Mapperly (schema-first DTOs for contracts/events).

---

## 8. Open Questions

- **Events location for existing domains**:
  - How aggressively should existing events be migrated from `SimWorld.Events` to per-domain `SimWorld.{Domain}.Events`?
- **Solution/IDE grouping**:
  - This RFC focuses on disk layout. How should solution folders group domain projects (e.g., a `SimWorld.Climate` solution folder containing both contracts and plugins)?
- **Subdomains within a domain**:
  - For complex domains (e.g., Climate vs Hydrology vs Atmosphere), do we want nested subdomains under `SimWorld.Climate` or separate top-level domains?

These questions can be refined based on experience with the Climate pilot and future domain RFCs.
