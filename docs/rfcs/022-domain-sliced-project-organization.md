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
   - Components and entity definitions live in **contracts**.
   - Systems and pipelines live in **plugins**.
4. Provide a **repeatable pattern** that can be piloted for Climate and then applied to other domains.

---

## 3. Design Overview

### 3.1 Two Axes of Organization

This RFC combines two orthogonal axes:

1. **Layering (from RFC-001)**

   - `contracts/` = **What**
     - Interfaces, models, DTOs, ECS components, entity definitions.
     - No external dependencies (beyond low-level libraries like `System.*`).
   - `plugins/` = **How**
     - Implementations, ECS systems, storage adapters, orchestration.
     - May depend on external libraries (Arch ECS, RulesEngine, ArangoDB client, etc.).

2. **Domain Vertical Slice**
   - Each domain has a logical root such as:
     - `SimWorld.Climate`
     - `SimWorld.Geology`
     - `SimWorld.Species`
     - `SimWorld.Culture`
   - Under each domain, we partition code into:
     - `Abstractions` (contracts)
     - `Events` (domain-specific events)
     - `Ecs` (ECS-related contracts and systems)

### 3.2 Climate Example Layout

The proposed layout for **Climate** is:

```text
project/
  contracts/
    SimWorld.Climate/
      Abstractions/
      Events/
      Ecs/
        Components/
        Entities/
      Services/
        IService.cs
        ProxyService.cs

  plugins/
    SimWorld.Climate/
      Ecs/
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
  Ecs/
    Components/
    Entities/
```

**Rules:**

- **No external dependencies** beyond the common Sim-World contract assemblies and standard library.
- **No side effects or behavior**:
  - No direct persistence.
  - No network calls.
  - No ECS runtime usage (no `World`, `SystemScheduler`, etc.).
- ECS-related code in contracts is limited to:
  - Components as pure data containers.
  - Entity definitions that assemble components into higher-level concepts.

Contracts may depend on:

- `SimWorld.Abstractions` (core primitives, base interfaces, `WorldEvent` envelope, ECS markers).
- Other **contract assemblies** where necessary (e.g., `SimWorld.Time`, `SimWorld.Spatial`).

### 4.2 Plugins: `SimWorld.{Domain}`

Plugins for each domain `{Domain}` live under:

```text
project/plugins/SimWorld.{Domain}/
  Ecs/
    Systems/
  Services/
    {Domain}Service.cs
  (future: Pipelines/, Materializers/, etc.)
```

**Rules:**

- May depend on external libraries (Arch ECS, RulesEngine, ArangoDB client, logging, DI, etc.).
- Implement **behavior**:
  - ECS systems that mutate components and emit events.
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

### 4.4 ECS: Components vs Systems

This RFC refines the guidance in RFC-012 (ECS Architecture & Multi-World) to clarify where ECS pieces live:

- **Components (data)**

  - Live in **contracts** under `SimWorld.{Domain}/Ecs/Components`.
  - No behavior, just data fields and optionally lightweight validation helpers.

- **Entity definitions (composition)**

  - Live in **contracts** under `SimWorld.{Domain}/Ecs/Entities`.
  - Define which components constitute a logical entity type (e.g., `ClimateCell`, `ClimateBandRegion`).

- **Systems (behavior)**

  - Live in **plugins** under `SimWorld.{Domain}/Ecs/Systems`.
  - Contain the actual ECS logic (Arch systems) that read/write components and emit events.

- **Global ECS runtime**
  - The core ECS runtime (e.g., `SimulationWorld`, `SystemScheduler`, base `EvolutionSystem`) remains in `SimWorld.Ecs` under `project/plugins` as per RFC-001 and RFC-012.
  - Domain-specific ECS plugins (e.g., `SimWorld.Climate/Ecs/Systems`) integrate with this runtime.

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
```

Contracts for Climate may depend on:

- `SimWorld.Abstractions` (core types and `WorldEvent` envelope).
- `SimWorld.Time` (canonical ticks, epochs).
- `SimWorld.Spatial` (regions, cells) as required by RFC-008 and RFC-019.

### 5.2 Plugins: `SimWorld.Climate`

```text
project/plugins/SimWorld.Climate/
  Ecs/
    Systems/
      ClimateSimulationSystem.cs
      TemperatureDriftSystem.cs
      PrecipitationUpdateSystem.cs
      ...
```

Climate ECS systems:

- Depend on `SimWorld.Ecs` (runtime), `SimWorld.EventSourcing`, and Climate contracts.
- Read/write Climate ECS components.
- Emit Climate events (e.g., `ClimateBandShifted`) through the event store.
- Follow the data flow rules from RFC-001 §3.5 (systems do not write directly to ArangoDB).

---

## 6. Rollout & Migration Strategy

### 6.1 Pilot Domain: Climate

To minimize risk, this RFC recommends using **Climate** as the pilot domain for the domain-sliced structure:

1. **Introduce new projects/folders** under `project/contracts` and `project/plugins` following the layout in §3.2.
2. **Add initial Climate contracts and components** in `SimWorld.Climate/Abstractions` and `SimWorld.Climate/Ecs/Components`.
3. **Create Climate ECS systems** in `project/plugins/SimWorld.Climate/Ecs/Systems` and wire them into the existing ECS runtime.
4. **Emit Climate events** via `SimWorld.Climate/Events` and integrate them with the event store and hash chain (RFC-002).

### 6.2 Extending to Other Domains

Once the Climate pilot is stable, apply the same pattern to other domains:

- `SimWorld.Geology`
- `SimWorld.Species`
- `SimWorld.Culture`
- Others as defined in RFC-001 and related domain RFCs.

Each domain should:

- Introduce `Abstractions`, `Events`, and `Ecs` (Components/Entities) under `project/contracts/SimWorld.{Domain}`.
- Introduce `Ecs/Systems` under `project/plugins/SimWorld.{Domain}`.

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
