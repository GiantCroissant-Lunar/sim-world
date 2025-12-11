# RFC-022 Implementation Summary

## Overview

This document summarizes the **current implementation status** of

> **RFC-022: Domain-Sliced Project Organization (Contracts, Plugins, ECS)**

for Sim-World, and outlines next steps to fully realize the RFC.

RFC-022 defines:

- A **contracts vs plugins** layering (from RFC-001), and
- A **vertical slice per domain** (Climate, Geology, Species, Settlement, Culture, ...),
  where each domain has its own contracts + plugin implementation.

This summary focuses on what is already implemented, with **Settlement** as the main pilot
(besides the existing Climate work), and what remains to be done.

---

## 1. Implemented Structure

### 1.1 Contracts Side

**Location**

- `project/contracts/SimWorld.Settlement/`
  - `SimWorld.Settlement.Contracts.csproj`
  - `Services/IService.cs`
  - `Services/ProxyService.cs` (source-generated)

**Status**

- **Service contract in place**:
  - `SimWorld.Settlement.Services.IService` now exposes:
    - **Read-model queries** over settlements
      - `GetByIdAsync`, `GetActiveAsync`, `GetAbandonedAsync`
      - `GetByRegionAsync`, `GetByCultureAsync`, `GetByStateAsync`
      - `GetByTypeAsync`, `GetCapitalsAsync`, `GetByLanguageAsync`
      - `GetByMinPopulationAsync`, `GetTotalPopulationAsync`, `CountAsync`
    - **Behavioral commands** (delegating to ECS systems)
      - `FoundSettlementAsync`
      - `DestroySettlementAsync`
      - `RebuildSettlementAsync`
      - `ProcessPopulationGrowthAsync`
      - `ProcessPopulationDeclineAsync`
      - `ProcessNaturalGrowthAsync`
- **Proxy service wired**:
  - `ProxyService` is generated from `IService` and used as the DI binding for the interface,
    matching the pattern described in RFC-022 for per-domain `IService`/`ProxyService` pairs.

**Related abstractions (still in core contracts)**

- `project/contracts/SimWorld.Abstractions/Settlement/`
  - `Settlement.cs` (domain model)
  - `ISettlementRepository.cs` (write-model repository)
- `project/contracts/SimWorld.Abstractions/Readers/ISettlementReader.cs` (read model)

These are still under `SimWorld.Abstractions` and are **referenced** by the new Settlement
slice. RFC-022 ultimately wants these to live under `SimWorld.Settlement/Abstractions`, but
that move is not yet complete.

---

### 1.2 Plugins Side: `SimWorld.Settlement`

**Location**

- `project/plugins/SimWorld.Settlement/`
  - `SimWorld.Settlement.csproj`
  - `Services/Service.cs`
  - `Ecs/Systems/` (contains a copy of the Settlement systems, currently excluded from build)

**Project wiring**

`SimWorld.Settlement.csproj`:

- References core contracts + infrastructure:
  - `SimWorld.Abstractions`
  - `SimWorld.Time`
  - `SimWorld.Settlement.Contracts`
  - `SimWorld.EventSourcing`
  - `SimWorld.Events`
  - `SimWorld.Ecs` (for ECS runtime and systems, while they are still compiled there)
- Excludes duplicate ECS system files (they are present for future relocation, but not compiled):
  - `<Compile Remove="Ecs\Systems\SettlementLifecycleSystem.cs" />`
  - `<Compile Remove="Ecs\Systems\PopulationDynamicsSystem.cs" />`

**Service implementation**

- `SimWorld.Settlement.Services.Service` implements `IService` as a façade over:

  - `ISettlementReader` (read model materialized from ArangoDB), and
  - ECS systems currently compiled in `SimWorld.Ecs`:
    - `SettlementLifecycleSystem`
    - `PopulationDynamicsSystem`

- The implementation:
  - Delegates **queries** to `ISettlementReader` exactly matching contract methods.
  - Delegates **commands** to the ECS systems, preserving their existing semantics.

Result: **Settlement behavior is now driven via the Settlement domain service**, while ECS
systems remain a reusable implementation detail.

---

### 1.3 ECS Runtime: `SimWorld.Ecs`

**Location**

- `project/plugins/SimWorld.Ecs/`
  - `SimulationOrchestrator.cs`
  - `Rfc006ServiceCollectionExtensions.cs`
  - `Rfc006SystemRegistrars.cs`
  - `Systems/Settlement/SettlementLifecycleSystem.cs`
  - `Systems/Settlement/PopulationDynamicsSystem.cs`

**Key changes for RFC-022 alignment**

1. **SimulationOrchestrator decoupled from concrete domain systems**

   - Introduced `ISystemRegistrar` in `SimulationOrchestrator.cs`:

     ```csharp
     public interface ISystemRegistrar
     {
         void RegisterSystems(SystemScheduler scheduler, IServiceProvider serviceProvider, string worldId);
     }
     ```

   - `ConfigureRfc006Systems(...)` now resolves all registrars from DI and asks them to
     register systems into the `SystemScheduler`:

     ```csharp
     var registrars = serviceProvider.GetServices<ISystemRegistrar>();

     foreach (var registrar in registrars)
     {
         registrar.RegisterSystems(scheduler, serviceProvider, worldId);
     }
     ```

   - As a result, `SimulationOrchestrator` no longer directly references any specific
     domain systems (including Settlement) and is ready for domain-sliced ownership of
     registrars.

2. **Per-domain registrars for RFC-006 systems (currently still in `SimWorld.Ecs`)**

   - `Rfc006SystemRegistrars.cs` defines:

     - `CultureSystemRegistrar`
     - `PoliticalSystemRegistrar`
     - `SettlementSystemRegistrar`

   - Each registrar:
     - Implements `ISystemRegistrar`.
     - Resolves its domain systems via `GetRequiredService<TSystem>()`.
     - Registers them to `SystemScheduler` with the correct `SimulationPhases` constant.

3. **DI wiring for registrars**

   - `Rfc006ServiceCollectionExtensions.AddRfc006Services` now additionally registers:

     ```csharp
     services.AddSingleton<ISystemRegistrar, CultureSystemRegistrar>();
     services.AddSingleton<ISystemRegistrar, PoliticalSystemRegistrar>();
     services.AddSingleton<ISystemRegistrar, SettlementSystemRegistrar>();
     ```

   - This means any composition root calling `services.AddRfc006Services()` automatically
     brings in both the systems and their registrars.

**Current limitation (important for RFC-022)**

- `SettlementLifecycleSystem` and `PopulationDynamicsSystem` are still **compiled in
  `SimWorld.Ecs`**, and `SettlementSystemRegistrar` also lives there.
- RFC-022’s ideal end state is that these become part of the `SimWorld.Settlement` plugin,
  with Ecs hosting only the **runtime** (worlds/scheduler/base systems), not
  domain-specific behavior.

The new `ISystemRegistrar` abstraction is a key enabler for this move, but the move itself
is not yet complete.

---

## 2. Behavioral Status

### 2.1 Build + Test

- `dotnet build SimWorld.sln` succeeds when no external process is locking
  `SimWorld.Ecs.dll`.
- `dotnet test SimWorld.sln`:
  - All **unit tests** pass, including `SimulationOrchestratorTests` and ECS tests.
  - Two **spatial Voronoi integration tests** fail (pre-existing, unrelated to RFC-022 work):
    - `VoronoiSubdivision_CreatesValidChildRegions`
    - `VoronoiSubdivision_WithLloydRelaxation_ImprovesCellDistribution`

### 2.2 Settlement semantics

- Existing Settlement behavior (events, repository usage, population models) remains intact.
- New `SimWorld.Settlement.Services.IService` + `Service` provide a **single entry point**
  to drive that behavior in domain terminology, while still using the events + repositories
  defined elsewhere.

---

## 3. Gaps vs RFC-022 Design

This section lists the main gaps between the current implementation and the ideal state
specified in RFC-022.

### 3.1 Settlement Abstractions Placement

**Current**

- `Settlement`, `PopulationHistoryEntry`, `ISettlementRepository`, and `ISettlementReader`
  live under `SimWorld.Abstractions`.

**RFC-022 target**

- These abstractions should live under:

  ```text
  project/contracts/SimWorld.Settlement/Abstractions/
  project/contracts/SimWorld.Settlement/Events/
  ```

**Gap**

- The abstractions are **used as if** they belong to the Settlement domain slice but are
  not yet physically relocated. This relocation will require careful update of references
  across:
  - Storage adapters (`ArangoSettlementRepository`, `ArangoSettlementReader`)
  - Projectors (`SettlementProjector`)
  - Core services (`CultureSeeder`, migration systems, etc.).

---

### 3.2 Settlement ECS Location

**Current**

- Settlement ECS systems are still **compiled in `SimWorld.Ecs`**:
  - `Systems/Settlement/SettlementLifecycleSystem.cs`
  - `Systems/Settlement/PopulationDynamicsSystem.cs`
- The Settlement plugin has copies under `plugins/SimWorld.Settlement/Ecs/Systems/`, but they
  are excluded from compilation.
- `SettlementSystemRegistrar` also lives in `SimWorld.Ecs`.

**RFC-022 target**

- Settlement ECS artifacts should live under the Settlement domain plugin:

  ```text
  project/plugins/SimWorld.Settlement/Ecs/Systems/
  ```

- `SimWorld.Ecs` should host **only** shared runtime and infrastructure, not concrete domain
  systems.

**Gap**

- While the `ISystemRegistrar` abstraction makes it possible to move registrars and systems
  into `SimWorld.Settlement`, the move is not yet executed.
- `AddRfc006Services` still owns the Settlement registrar registration.

---

### 3.3 Per-Domain Events Placement

**Current**

- RFC-006 Settlement events (`SettlementFounded`, `PopulationGrowth`, `PopulationDecline`,
  `SettlementDestroyed`, `SettlementRebuilt`) are still handled as:
  - Payloads embedded in `WorldEvent` instances, with DTOs effectively defined inline in
    ECS and projector code.
  - Shared event type registrations live in `SimWorld.Events`.

**RFC-022 target**

- Per-domain event payload contracts should live under:

  ```text
  project/contracts/SimWorld.Settlement/Events/
  ```

- Event handler systems in `SimWorld.Settlement` should use these contracts, bound to the
  global `WorldEvent` envelope from `SimWorld.Abstractions`/`SimWorld.EventSourcing`.

**Gap**

- Settlement’s event payloads remain implicit/anonymous instead of being codified as
  discrete DTOs in a domain-specific `Events/` area.

---

### 3.4 Other Domains

**Current**

- Climate has an initial domain slice (contracts + plugin) that roughly matches
  the RFC-022 pattern.
- Geology, Hydrology, Species, Culture, etc. still rely on more centralized
  contracts + shared ECS.

**RFC-022 target**

- Each domain should have its own slice:

  ```text
  project/contracts/SimWorld.{Domain}/
  project/plugins/SimWorld.{Domain}/
  ```

- And follow the same `Abstractions` / `Events` / `Services` / `Ecs` pattern as Climate
  and Settlement.

**Gap**

- Only Climate and Settlement have been partially refactored into this pattern.
  Other domains remain to be migrated.

---

## 4. Recommended Next Steps

This section outlines concrete next steps to close the gaps above.

### 4.1 Settlement ECS Relocation (High Priority for RFC-022)

1. **Move system types**

   - Relocate `SettlementLifecycleSystem` and `PopulationDynamicsSystem` into
     `project/plugins/SimWorld.Settlement/Ecs/Systems/`.
   - Update their namespaces to reflect settlement ownership
     (e.g., `SimWorld.Settlement.Ecs.Systems`).

2. **Move Settlement registrar**

   - Create `SettlementSystemRegistrar` inside `SimWorld.Settlement` plugin, implementing
     `ISystemRegistrar` from `SimWorld.Ecs`.
   - Register it from a Settlement-specific extension (e.g.,
     `AddSettlementEcsServices`) instead of in `AddRfc006Services`.

3. **Adjust DI wiring**
   - Ensure composition roots (CLI host, tests) call both:
     - `services.AddRfc006Services()` (for culture/politics), and
     - `services.AddSettlementEcsServices()` (for settlement systems).

This will make it possible for `SimWorld.Settlement` to truly **own its ECS behavior** while
still using `SimulationOrchestrator` as the centralized driver.

---

### 4.2 Settlement Abstractions Migration

1. **Introduce `Abstractions/` in `SimWorld.Settlement.Contracts`** and move:

   - `Settlement`, `PopulationHistoryEntry`.
   - `ISettlementRepository`.

2. **Update references** across:

   - Repositories (`ArangoSettlementRepository`).
   - Readers (`ArangoSettlementReader`).
   - Projectors (`SettlementProjector`).
   - Core services (`CultureSeeder`, migration systems, etc.).

3. **Deprecate the old locations** in `SimWorld.Abstractions` once usages are migrated.

---

### 4.3 Event Payload Contracts

1. **Define explicit DTOs** for Settlement event payloads under
   `project/contracts/SimWorld.Settlement/Events/`.

2. **Refactor ECS systems and projectors** to:

   - Construct these DTOs rather than anonymous objects.
   - Serialize them into `WorldEvent.Payload`.

3. **Align with schema-first tooling** so Settlement events participate fully in
   RFC-021’s JSON Schema + QuickType pipeline.

---

### 4.4 Rollout to Other Domains

- Use Climate + Settlement as reference implementations to:
  - Create `SimWorld.{Domain}.Contracts` and `SimWorld.{Domain}` plugins for Geology,
    Hydrology, Species, Culture, etc.
  - Introduce per-domain `IService`/`ProxyService` pairs.
  - Move ECS behavior + event payloads into the domain plugins.

---

## 5. Summary

RFC-022’s **core ideas** are now partially implemented:

- Settlement has a **domain service façade** and a dedicated contracts project.
- The ECS orchestrator has been refactored to use **registrars** and is ready for
  domain-sliced ownership of systems.
- Climate already follows a similar pattern and can serve as a reference.

The remaining work is primarily **structural relocation** (moving abstractions,
ECS systems, and event payload contracts) and **rollout to additional domains**.

This document should be kept up to date as further RFC-022-aligned refactors are
implemented.
