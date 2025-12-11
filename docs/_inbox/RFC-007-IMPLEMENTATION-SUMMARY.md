# RFC-007 Implementation Summary

## Overview

This document tracks the **Species vertical slice for RFC-022**, using
**RFC-007: Traceable Species Evolution** as the domain design reference,
but **without** implementing RFC-007's full behavior yet. It summarizes the
**current implementation status** and outlines next steps to realize the
Species layer in code.

RFC-007 describes a rich biology stack conceptually:

- Immutable `Species` entities with genomes and fossil ranges (ArangoDB).
- Evolutionary events (`Speciation`, `PopulationShift`, `Bottleneck`, `Extinction`, ...).
- Graph relationships (`evolves_from`, `eats`, `inhabits`, ...).
- Regional `SpeciesPopulation` tracking and ecological interactions.

The implementation today focuses on **domain slicing and ECS wiring** for Species, not yet the full RFC.

---

## 1. Implemented Structure

### 1.1 Contracts Side: `SimWorld.Species.Contracts`

**Location**

- `project/contracts/SimWorld.Species/`
  - `SimWorld.Species.Contracts.csproj`
  - `Services/IService.cs`
  - `Services/ProxyService.cs`

**Project wiring**

- `SimWorld.Species.Contracts.csproj`:
  - Targets `net9.0`, nullable enabled, XML docs enabled.
  - Imports `ProxyService.Local.props` for source-generated proxies.
  - References:
    - `SimWorld.Abstractions` (core domain models, including `SimWorld.Abstractions.Biology.Species`).
    - `SimWorld.Time`.
    - `PluginArchi.Contracts`.
  - Adds DI-related packages (`Microsoft.Extensions.DependencyInjection.*`).

**Service contract status**

- `Services/IService.cs` now defines a **Species service façade** over the core biology
  model and an ECS population view:

  - Uses a `SpeciesModel` alias for `SimWorld.Abstractions.Biology.Species` to avoid
    namespace collisions with `SimWorld.Species`.
  - Exposes read-model queries that mirror `ISpeciesReader`, e.g. `GetByIdAsync`,
    async streams for `GetExtantSpeciesAsync` / `GetExtinctSpeciesAsync` /
    `GetDescendantsAsync` / `GetAncestryAsync`, and `CountAsync`.
  - Exposes population-level queries backed by an ECS view interface
    (`ISpeciesPopulationView`):

    ```csharp
    Task<IReadOnlyList<SpeciesPopulationView>> GetPopulationsForRegionAsync(
        string regionId,
        CancellationToken ct = default);

    Task<SpeciesPopulationView?> GetPopulationAsync(
        string regionId,
        string speciesId,
        CancellationToken ct = default);

    Task<IReadOnlyList<SpeciesPopulationView>> GetPopulationsForSpeciesAsync(
        string speciesId,
        CancellationToken ct = default);
    ```

- `Services/ProxyService.cs` is wired for source generation:

  ```csharp
  [RealizeService(typeof(IService))]
  public partial class ProxyService
  {
      private readonly IRegistry _registry;

      public ProxyService(IRegistry registry)
      {
          _registry = registry ?? throw new ArgumentNullException(nameof(registry));
      }
  }
  ```

**Relationship to RFC-007**

- RFC-007’s Species model (`Species`, `Genome`, `FossilRange`, events, graphs) is still
  expressed **only in the RFC document** and core abstractions:
  - `SimWorld.Abstractions.Biology.Species` and `ISpeciesReader` are the current contracts.
- No RFC-007-specific DTOs or event payload contracts have been introduced yet under
  `SimWorld.Species.Contracts`.

---

### 1.2 Plugin Side: `SimWorld.Species`

**Location**

- `project/plugins/SimWorld.Species/`
  - `SimWorld.Species.csproj`
  - `Services/Service.cs`
  - `Ecs/Components/SpeciesComponents.cs`

**Project wiring**

- `SimWorld.Species.csproj` references:
  - `SimWorld.Abstractions`
  - `SimWorld.Time`
  - `SimWorld.Species.Contracts`
  - `SimWorld.EventSourcing`
  - `SimWorld.Events`

This matches the **domain-slice pattern from RFC-022** (contracts + plugin per domain).

**Service implementation status**

- `SimWorld.Species.Services.Service` is now implemented as a **thin façade** over
  `ISpeciesReader` and `ISpeciesPopulationView`:

  - The constructor injects both collaborators and guards against `null`.
  - All catalogue/lineage queries are delegated directly to `ISpeciesReader`.
  - All population queries are delegated directly to `ISpeciesPopulationView`.

- The service currently exposes **read-only** behavior. RFC-007-style mutation commands
  (`SpeciateAsync`, `RecordExtinctionAsync`, etc.) have not yet been added.

---

### 1.3 ECS Components: Species slice

**Location**

- `project/plugins/SimWorld.Species/Ecs/Components/SpeciesComponents.cs`

**Status**

The following ECS components have been carved out into the Species plugin:

```csharp
namespace SimWorld.Species.Ecs.Components;

public readonly record struct SpeciesPopulation(string SpeciesId, long Population);

public readonly record struct CarryingCapacity(long Capacity);

public readonly record struct MigrationIntent(string TargetRegionId, float Probability);

public readonly record struct TrophicLevel(int Level);

public readonly record struct NicheRequirements(float MinTemp, float MaxTemp, float MinMoisture);

public readonly record struct FoodWebEdge(string PreySpeciesId, float ConsumptionRate);

public readonly record struct SpeciesViability(long MinViablePopulation, int GenerationsSinceFounding);

public readonly record struct IsolationStatus(long IsolatedSince, float GeneticDrift);
```

These were previously defined under `SimWorld.Ecs.Components.Eco` and are now **owned by
`SimWorld.Species`**.

**Legacy eco components cleaned up**

- `project/plugins/SimWorld.Ecs/Components/Eco/EcoComponents.cs` has been reduced to an empty
  namespace stub:

  ```csharp
  namespace SimWorld.Ecs.Components.Eco;
  ```

- All usages have been updated to point at `SimWorld.Species.Ecs.Components` instead.

---

### 1.4 ECS State Builder wiring

**Location**

- `project/plugins/SimWorld.Ecs/StateBuilder/EcsStateBuilder.cs`
- `project/tests/SimWorld.Tests.Unit/Ecs/StateBuilder/EcsStateBuilderTests.cs`

**Changes**

- `EcsStateBuilder` now imports Species components from the Species plugin:

  ```csharp
  using SimWorld.Species.Ecs.Components;
  ```

- Snapshot + event application for the eco domain now uses Species components:

  - In `DeserializeEcoSnapshot`:

    ```csharp
    world.EcsWorld.Create(
        new RegionRef(pop.RegionId),
        new SpeciesPopulation(pop.SpeciesId, pop.Population),
        new CarryingCapacity(pop.Capacity));
    ```

  - In `ApplyPopulationEstablished`:

    ```csharp
    world.EcsWorld.Create(
        new RegionRef(regionId),
        new SpeciesPopulation(speciesId, population),
        new CarryingCapacity(capacity));
    ```

- Unit tests in `EcsStateBuilderTests` have been updated to:
  - Import `SimWorld.Species.Ecs.Components`.
  - Query for `SpeciesPopulation` and `CarryingCapacity` from that namespace.

**Net effect**

- Eco snapshot replay and eco-related events are now **logically tied to the Species domain
  via ECS components**, while the `EcoWorld` type still lives in `SimWorld.Ecs.Worlds`.

---

### 1.5 Tests and type aliasing

**Causality tests**

- Files:
  - `CausalityEngineTests.cs`
  - `CausalityEngineIntegrationTests.cs`
  - `RulesEngineConditionEvaluatorTests.cs`

**Changes**

- Introduced a `SpeciesModel` alias to disambiguate the biology Species model from the
  `SimWorld.Species` namespace:

  ```csharp
  using SpeciesModel = SimWorld.Abstractions.Biology.Species;
  ```

- Test `ISpeciesReader` implementations now consistently use `SpeciesModel` in all
  signatures and return types.

**Result**

- The Species domain slice can coexist with the existing biology abstractions without
  namespace/type collisions in tests.
- New `SpeciesServiceTests` and `EcoSpeciesPopulationViewTests` verify that:
  - The Species service façade delegates correctly to `ISpeciesReader` and
    `ISpeciesPopulationView`.
  - The ECS-backed species population view returns the expected data for region/species
    queries.

---

### 1.6 ECS view: Species population read model (Option B)

**Locations**

- `project/contracts/SimWorld.Abstractions/Ecs/ISpeciesPopulationView.cs`
- `project/plugins/SimWorld.Ecs/Views/EcoSpeciesPopulationView.cs`
- `project/tests/SimWorld.Tests.Unit/Ecs/Views/EcoSpeciesPopulationViewTests.cs`

**Status**

- `ISpeciesPopulationView` defines a read-only ECS view for regional species
  populations:
  - `GetPopulationsForRegionAsync(regionId, ct)`
  - `GetPopulationAsync(regionId, speciesId, ct)`
  - `GetPopulationsForSpeciesAsync(speciesId, ct)`
- `EcoSpeciesPopulationView` implements this interface by querying the `EcoWorld` Arch
  ECS state (using `RegionRef`, `SpeciesPopulation`, `CarryingCapacity`, etc.).
- Unit tests verify that the view returns the expected DTOs and respects region/species
  filters.

**Net effect**

- Species now has a dedicated **population-level ECS read model boundary** that can be
  consumed by the Species service (Option B) and, in the future, by a dedicated
  `SpeciesWorld`.

---

## 2. Behavioral Status

- `dotnet build SimWorld.sln` (from `project/`): **succeeds** with existing analyzer
  warnings.
- `dotnet test SimWorld.sln`:
  - **All unit tests pass** (623/623), including ECS state builder and causality tests.
  - Only the two known spatial Voronoi integration tests are failing, unchanged by the
    Species work:
    - `VoronoiSubdivision_CreatesValidChildRegions`
    - `VoronoiSubdivision_WithLloydRelaxation_ImprovesCellDistribution`

At this stage, the Species slice is **structural and ECS-oriented**. No end-to-end
Species evolution behavior from RFC-007 is implemented yet.

---

## 3. Gaps vs RFC-007 Design

### 3.1 Species abstractions and storage

**Current**

- Species data model and biology contracts live under `SimWorld.Abstractions.Biology` and
  related readers:
  - `SimWorld.Abstractions.Biology.Species`
  - `SimWorld.Abstractions.Readers.ISpeciesReader`
- No dedicated `SimWorld.Species` Arango collections, graph collections, or repository
  implementations have been created yet.

**RFC-007 target**

- A dedicated Species slice in storage (ArangoDB):
  - `species` collection (immutable snapshots + status fields).
  - Graph edges for `evolves_from`, `eats`, `inhabits`, `competes_with`, etc.
- Proper `SpeciesStatus`, `Genome`, `FossilRange`, and genome diff machinery.

**Gap**

- RFC-007’s model remains **spec-only**; no concrete `SimWorld.Species` storage layer exists
  yet beyond the generic abstractions.

---

### 3.2 Species service contract and implementation

**Current**

- `SimWorld.Species.Services.IService` now exposes a **read-only service surface** that
  mirrors `ISpeciesReader` (catalogue/lineage queries) and adds ECS-backed population
  queries via `ISpeciesPopulationView`.
- `SimWorld.Species.Services.Service` injects `ISpeciesReader` and
  `ISpeciesPopulationView` and delegates all these queries directly to them.

**RFC-007 target**

- A Species service façade that exposes:
  - Read-model queries (aligned with `ISpeciesReader`), e.g.:
    - `GetByIdAsync`, `GetExtantSpeciesAsync`, `GetExtinctSpeciesAsync`.
    - `GetDescendantsAsync`, `GetAncestryAsync`, `GetByHabitatAsync`,
      `GetIntelligentSpeciesAsync`, `CountAsync`.
  - Evolution/biology commands (aligned with RFC-007 events), e.g.:
    - `CreateGenesisSpeciesAsync`, `SpeciateAsync`, `RecordExtinctionAsync`,
      `RecordPopulationShiftAsync`, `RecordBottleneckAsync`, `RecordDomesticationAsync`.

**Gap**

- There is now a **read-only domain service entry point** for Species via
  `IService` / `Service`. The remaining gap is the **command surface** for evolutionary
  operations and lifecycle management (the RFC-007 events such as `Speciation`,
  `Bottleneck`, `Extinction`, `Domestication`, etc.).

---

### 3.3 Species ECS worlds and systems

**Current**

- ECS world types remain in `SimWorld.Ecs.Worlds`:
  - `PhysicalWorld`, `EcoWorld`, `SocioCulturalWorld`.
- `EcoWorld` continues to represent ecological state, but its components for population
  and carrying capacity are now backed by `SimWorld.Species.Ecs.Components`.
- Conceptually, `EcoWorld` is treated as an **environmental aggregator** world: it
  consumes climate/hydrology/topology views and emits environment-driven events (e.g.
  habitat stress) with `DomainLayer = "Species"`.
- There is currently **no Species-focused ECS world** (e.g. `SpeciesWorld`) owning
  long-term species lifecycle, evolution, or food-web logic under `SimWorld.Species`.

**RFC-007 target**

- Species-aware ECS behavior, likely via:
  - A **Species-focused world** in the `SimWorld.Species` plugin (or associated systems)
    that:
    - Maintains regional `SpeciesPopulation` entities and related traits.
    - Reacts to climate/geology/culture events (including those emitted by `EcoWorld`)
      to trigger `Speciation`, `Bottleneck`, `Extinction`, and migration.
  - Integration with multi-world orchestration (per RFC-012) so Species evolution is
    part of the simulation loop.

**Gap**

- ECS currently **reuses** Species components for eco replay but does not model the
  full lifecycle or evolutionary graph from RFC-007.

---

### 3.4 Event payload contracts and schema integration

**Current**

- Population-related events consumed by `EcsStateBuilder` (e.g. `PopulationEstablished`)
  use anonymous payload shapes in tests and code.
- No explicit JSON Schema definitions or generated DTOs exist for Species-specific events
  (`Speciation`, `PopulationShift`, `Bottleneck`, `Extinction`, `Domestication`, etc.).

**RFC-007 + schema rules target**

- Per `.agent/rules/schema-management.md` and RFC-021, species event payloads should be:
  - Defined as JSON Schemas.
  - Converted to DTOs via the QuickType pipeline.
  - Used consistently in event projectors and ECS.

**Gap**

- Species events are not yet part of the schema-first pipeline and remain conceptual.

---

### 3.5 Graph relationships

**Current**

- No dedicated graph collections for **species evolution** have been implemented in
  ArangoDB.
- There is no code yet to maintain `evolves_from`, `eats`, `inhabits`, or
  `competes_with` edges as described in RFC-007.

**Target**

- Graph edges and queries as per RFC-007 §4:
  - `evolves_from` for ancestry.
  - `eats` for food webs.
  - `inhabits` for biogeography.

**Gap**

- Species evolution graphs are still at the design stage; no implementation exists.

---

## 4. Recommended Next Steps

This section focuses on **incremental, testable steps** that build on the current work.

### 4.1 Species service read-model façade (completed)

- `IService` under `SimWorld.Species.Contracts` has been extended with read-model
  methods that mirror `ISpeciesReader`, plus ECS-backed population queries via
  `ISpeciesPopulationView`.
- `Service` in `SimWorld.Species` is implemented as a thin façade over
  `ISpeciesReader` and `ISpeciesPopulationView`.
- Unit tests in `SimWorld.Tests.Unit` verify that the Species service delegates
  correctly to both collaborators.

This provides a **stable, read-only domain entry point for Species** without changing
storage yet.

---

### 4.2 Clarify EcoWorld vs future SpeciesWorld and plan migration (Option 2)

1. **Document the responsibility split (this doc)**

   - Treat `EcoWorld` in `SimWorld.Ecs` as the **cross-domain ecology world** that
     aggregates environmental layers (climate, hydrology, topology, etc.) and emits
     environment-driven events with `DomainLayer = "Species"`.
   - Reserve a future `SpeciesWorld` (in the `SimWorld.Species` plugin) to own
     **biology proper**: species populations, viability, extinction/speciation, and
     food-web interactions.

2. **Introduce a thin ECS-oriented boundary (now implemented)**

   - `ISpeciesPopulationView` under `SimWorld.Abstractions.Ecs` provides a minimal,
     read-only contract for regional species population state.
   - `EcoSpeciesPopulationView` in `SimWorld.Ecs.Views` implements this boundary by
     querying `EcoWorld`, keeping existing behavior while making the population view
     explicit.

3. **Add `SpeciesWorld` and migrate behavior incrementally (future step)**
   - Implement the same boundary in a new `SpeciesWorld` under `SimWorld.Species` and
     gradually move species-specific rules (population growth/decline, extinction,
     food-web dynamics) from `EcoWorld` into `SpeciesWorld`.
   - Keep `EcoWorld` focused on environmental aggregation, consuming climate/
     hydrology/topology and emitting stressor events that Species can react to.

This plan keeps current simulations stable while making Species the **canonical home
for biology-related ECS state**, and clarifies how EcoWorld and a future SpeciesWorld
should cooperate over time.

---

### 4.3 Introduce minimal Species event payload contracts (medium effort)

1. Start with **one or two high-value events**, e.g. `Speciation` and `Extinction`:

   - Define JSON Schemas under the project schema directory.
   - Generate DTOs via the existing schema/QuickType tooling.
   - Add contracts under `SimWorld.Species.Contracts/Events/`.

2. Add a small **projector or service method** that emits these events when called
   manually (no automatic evolution yet).

3. Add unit tests to verify:
   - Event payloads serialize correctly into `WorldEvent.Payload`.
   - Hash-chain integration remains valid.

This gives you **real, traceable Species events** in the hash chain without needing the
full evolutionary simulation yet.

---

### 4.4 Plan storage and graph modeling (design-level next step)

Before implementing full RFC-007 storage, sketch:

1. **Collections and edges** in ArangoDB:

   - `species` (vertex collection).
   - `evolves_from`, `eats`, `inhabits`, `competes_with` (edge collections).

2. **Mapping from events to graph mutations**:

   - `Speciation` → add new `Species` vertex + `evolves_from` edge.
   - `Domestication` → new species vertex + edge to wild ancestor + edge to culture.
   - `Extinction` → mark status + maybe add final fossil information.

3. **Query patterns**:
   - Ancestry (`FOR v,e,p IN ... OUTBOUND ... evolves_from`).
   - Food web queries (`eats`).
   - Biogeography (`inhabits`).

This can be captured in a short follow-up design note or RFC amendment before coding.

---

## 5. Summary

- The **Species domain slice** now exists structurally:
  - Contracts project with service/ProxyService.
  - Plugin project wired into the solution.
  - ECS components for populations/capacity/migration/trophic traits are owned by
    `SimWorld.Species` and used by `EcsStateBuilder`.
- Core simulation behavior still uses **existing abstractions** (`Species` model,
  `ISpeciesReader`, `EcoWorld`) and does **not yet implement** RFC-007’s full
  evolutionary system.
- The next steps are primarily:
  - Flesh out the Species service façade.
  - Continue aligning eco ECS state with Species components.
  - Introduce the first concrete Species events and payload contracts.
  - Gradually design and implement Species storage + graph relationships.

This document should be updated as additional RFC-007-aligned work (events, storage,
ECS worlds/systems, graph modeling) is implemented.
