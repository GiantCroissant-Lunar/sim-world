# RFC-022: Domain-Sliced Project Organization – Migration Plan & Status

## Status: Draft

## Author: SimWorld Team

## Created: 2025-12-10

## Depends On: RFC-001, RFC-002, RFC-005, RFC-008, RFC-012, RFC-018, RFC-021

---

## 1. Overview

RFC-022 defines the **conceptual model** for Sim-World's domain-sliced project organization:

- `contracts/` vs `plugins/` layering from RFC-001, and
- vertical slices per domain (Climate, Geology, Species, Culture, Settlement, Political, Hydrology, Language, WorldCreation, etc.).

This companion document narrows the scope to a **concrete migration plan and implementation status**:

- Captures where the codebase is **today** versus the RFC-022 target.
- Defines **phased migration steps** that can be executed incrementally.
- Provides a **per-domain checklist** so progress is visible and auditable.
- Establishes **acceptance criteria** for declaring RFC-022 "implemented".

It should be read alongside the main RFC:

- `022-domain-sliced-project-organization.md` (design)
- `RFC-INDEX.md` (cross-RFC dependencies)

---

## 2. Goals

The migration goals for RFC-022 are:

1. **Clear vertical slices per domain**

   - For each domain `{Domain}` (Climate, Geology, Species, Culture, Settlement, Political, Hydrology, Language, WorldCreation):
     - `project/contracts/SimWorld.{Domain}` contains **interfaces + DTOs + events**.
     - `project/plugins/SimWorld.{Domain}` contains **implementations + ECS + orchestration**.

2. **ECS in plugins only**

   - Domain contracts (`SimWorld.{Domain}` in `contracts/`) remain ECS-agnostic:
     - No direct references to Arch ECS runtime types.
     - No simulation loop or system scheduler logic.
   - ECS **runtime usage** lives in plugins:
     - `project/plugins/SimWorld.{Domain}/Ecs/**`
     - `SimWorld.Ecs` and any Arch ECS integration.

3. **Domain-scoped events**

   - Global event infrastructure stays in:
     - `SimWorld.Abstractions` (`WorldEvent`, core primitives).
     - `SimWorld.EventSourcing` (event store, hash chain).
   - Domain-specific events move into per-domain contracts:
     - `project/contracts/SimWorld.{Domain}/Events/**`.
   - Legacy global event groupings in `SimWorld.Events` are gradually **retired or reduced** to cross-domain glue only.

4. **Consistent contracts/services pattern**

   - For each domain `{Domain}`:
     - `contracts/SimWorld.{Domain}/Services/IService.cs` – domain service contract.
     - `contracts/SimWorld.{Domain}/Services/ProxyService.cs` – thin RPC/proxy facade (eventually generated, RFC-023).
     - `plugins/SimWorld.{Domain}/Services/Service.cs` – implementation that orchestrates ECS + event store.

5. **Host-facing clarity**

   - Hosts (`SimWorld.Api`, `SimWorld.Window.Avalonia`, `SimWorld.Cli`, `SimWorld.McpServer`) depend only on:
     - domain contracts (`SimWorld.{Domain}` contracts) and
     - infrastructure contracts (`SimWorld.Abstractions`, `SimWorld.Host.Abstractions`).
   - Hosts never depend directly on low-level plugins (storage, ECS, GPU) except via DI wiring.

6. **Traceable migration**
   - Each migration step is small, reversible, and covered by existing tests.
   - Progress is visible through this document and through the git history.

---

## 3. Current State Snapshot (2025-12-10)

At the time of writing:

- The solution builds successfully with all tests passing (see `docs/PROGRESS_UPDATE_2025_12_10.md`).
- The **contracts vs plugins** split from RFC-001 is in place:
  - `project/contracts/**` and `project/plugins/**` are the primary roots.
- Domain contracts projects exist for:
  - `SimWorld.Climate`, `SimWorld.Geology`, `SimWorld.Hydrology`, `SimWorld.Species`,
    `SimWorld.Language`, `SimWorld.Culture`, `SimWorld.Settlement`, `SimWorld.Political`,
    `SimWorld.WorldCreation`, plus cross-cutting `SimWorld.Abstractions`, `SimWorld.Time`, `SimWorld.Storage`, etc.
- Matching plugin projects exist for:
  - `SimWorld.Climate`, `SimWorld.Geology`, `SimWorld.Hydrology`, `SimWorld.Species`,
    `SimWorld.Language`, `SimWorld.Culture`, `SimWorld.Settlement`, `SimWorld.Political`,
    `SimWorld.EventSourcing`, `SimWorld.Ecs`, `SimWorld.Projectors`, storage plugins, WebGPU, etc.

Initial status per major RFC-022 concern:

1. **Domain slice skeletons**

   - `contracts/SimWorld.{Domain}` and `plugins/SimWorld.{Domain}` exist for all major domains.
   - Services follow the `IService` / `ProxyService` / `Service` pattern for most domains.

2. **Events location**

   - Global events are still grouped under `project/contracts/SimWorld.Events/**` and `SimWorld.Abstractions/Events/**`.
   - Domain-specific events have started to move into `contracts/SimWorld.{Domain}/Events/**`
     (e.g. Climate, Geology, Hydrology, Species, Language, Culture, Settlement, Political).
   - Event migration is **partial**; `SimWorld.Events` continues to exist as a legacy aggregation point.

3. **ECS placement**

   - ECS runtime code is concentrated in `project/plugins/SimWorld.Ecs` and domain plugin projects.
   - `SimWorld.Abstractions/Ecs` contains ECS-related **interfaces** (e.g., `ISimWorld`) but does not depend on the Arch runtime.
   - Domain contract projects currently contain **services and events only**; ECS components/entities live in plugins.

4. **World Creation**

   - `SimWorld.WorldCreation` contracts exist (`WorldCreationContracts.cs`, `WorldPresets.cs`, `GenesisEventPayload.cs`).
   - `SimWorld.Core.Services.WorldCreation` contains a multi-stage world creation pipeline that consumes these contracts.
   - Unit tests exist under `SimWorld.Tests.Unit/WorldCreation/**`.

5. **Storage & materialization**
   - Storage abstractions are defined under `SimWorld.Abstractions/Storage/**`.
   - ArangoDB-based storage plugins exist for events, documents, graphs, and time-series (QuestDB).
   - Projectors (RFC-009) are implemented under `SimWorld.Projectors` and domain plugins.

Overall: the **shape** of RFC-022 is present, but **events and some contracts** still reflect pre-022 organization.

---

## 4. Migration Phases

This section defines practical phases for completing RFC-022 without destabilizing the solution.

### Phase 1: Inventory & Classification

**Goal**: Classify all domain-related types into one of:

- Global infrastructure (stays in `SimWorld.Abstractions`, `SimWorld.EventSourcing`, `SimWorld.Ecs`).
- Domain contracts (`SimWorld.{Domain}` contracts).
- Domain implementations (`SimWorld.{Domain}` plugins).

**Tasks**:

1. Generate a **type inventory** per project (documentation-level, not automated for now).
2. Tag each type with its target home:
   - Example categories: `Climate.Event`, `Climate.Model`, `Climate.Service`, `Core.EventInfrastructure`, `Core.EcsInfrastructure`, etc.
3. Identify **cross-domain abstractions** that must remain in `SimWorld.Abstractions` (e.g., `WorldEvent`, canonical units, IDs).

**Exit criteria**:

- A short document or spreadsheet mapping key types → target project/folder.

### Phase 2: Events Migration

**Goal**: Move domain-specific events into per-domain contracts while preserving schemas and compatibility.

**Tasks**:

1. For each domain `{Domain}`:
   - Ensure `project/contracts/SimWorld.{Domain}/Events/` exists.
   - Move or re-home event payload types from:
     - `SimWorld.Events/**`
     - `SimWorld.Abstractions/Events/**`
     - any other "catch-all" event folders.
2. Keep the **`WorldEvent` envelope** and event infrastructure in `SimWorld.Abstractions` and `SimWorld.EventSourcing`.
3. Update references in:
   - domain services (`plugins/SimWorld.{Domain}/Services/**`),
   - projectors,
   - tests (`SimWorld.Tests.*`),
   - any host code, to use the new per-domain namespaces.
4. Run `dotnet build` + `dotnet test` after each domain’s event move (small steps).

**Exit criteria**:

- All domain-specific event payloads reside under `contracts/SimWorld.{Domain}/Events/**`.
- `SimWorld.Events` is either empty or contains only cross-domain glue that cannot live in a single domain.

### Phase 3: Contracts Slice Completion

**Goal**: Ensure each domain contracts project has the full expected layout and boundaries.

**Per-domain target** (`contracts/SimWorld.{Domain}`):

- `Abstractions/` – domain models, enums, value objects.
- `Events/` – domain-scoped events (from Phase 2).
- `Services/` – `IService`, `ProxyService`, and any small helper contracts.

**Tasks**:

1. Add `Abstractions/` and `Events/` folders where missing.
2. Move domain-specific models from `SimWorld.Abstractions/{Domain}` into the corresponding domain contracts project where appropriate.
3. Keep cross-domain primitives (IDs, canonical units, topology primitives) in `SimWorld.Abstractions`.
4. Ensure domain contracts do **not** reference any plugin-only assemblies or external libraries.

**Exit criteria**:

- Each major domain contracts project matches the structure above.
- Project references in `.csproj` files reflect the intended dependency graph (contracts → abstractions, no plugins).

### Phase 4: ECS Runtime Boundary Check

**Goal**: Verify that ECS runtime usage is confined to plugins.

**Tasks**:

1. Search for Arch ECS types and `SimWorld.Ecs` runtime types in `project/contracts/**`.
2. Where ECS runtime types are found in contracts:
   - Replace with interfaces, DTOs, or indirect abstractions.
   - Move any ECS implementation code into `plugins/SimWorld.{Domain}/Ecs/**` or `SimWorld.Ecs`.
3. Keep `SimWorld.Abstractions/Ecs` as **interface-only**, referencing no ECS runtime packages.

**Exit criteria**:

- No direct Arch ECS runtime references in any `contracts/` project.
- All ECS systems and scheduling logic live in plugins.

### Phase 5: ProxyService & DI Consistency

**Goal**: Normalize the `IService` → `ProxyService` → `Service` pattern and library boundaries.

**Tasks**:

1. For each domain `{Domain}`:
   - Confirm `contracts/SimWorld.{Domain}/Services/IService.cs` exists and represents the primary host-facing API.
   - Confirm `contracts/SimWorld.{Domain}/Services/ProxyService.cs` exists and is a thin adapter around `IService` (or around the host transport).
   - Confirm `plugins/SimWorld.{Domain}/Services/Service.cs` implements the domain logic using ECS + event store.
2. Ensure DI extensions are aligned:
   - `SimWorld.{Domain}` plugins expose `Add{Domain}Services` / `Add{Domain}Ecs` style methods.
   - Hosts and test harnesses use these extension methods instead of reaching into implementation details.
3. Fold any ad-hoc domain service registrations into the consistent pattern.

**Exit criteria**:

- All domains follow the same contracts/services layout.
- Hosts depend only on contracts + DI extension methods.

### Phase 6: Cleanup & Documentation

**Goal**: Remove obsolete paths and document the final shape.

**Tasks**:

1. Remove unused legacy folders (e.g., now-empty parts of `SimWorld.Events`).
2. Update `RFC-INDEX.md` and any diagrams in RFC-001 and RFC-022 (main design doc) to match the final layout.
3. Add a short "How to add a new domain" section or link back to RFC-022 for future contributors.

**Exit criteria**:

- No dead or misleading project folders.
- Documentation reflects the actual solution structure.

---

## 5. Per-Domain Checklist

This table captures the intended status for each major domain. It is **advisory**, not enforced by tooling, but should be kept roughly in sync with reality.

| Domain        | Contracts Project              | Plugin Project                  | Contracts Layout (Abstractions/Events/Services)     | ECS in Plugins Only | Events Migrated | ProxyService Pattern | Status      |
| ------------- | ------------------------------ | ------------------------------- | --------------------------------------------------- | ------------------- | --------------- | -------------------- | ----------- |
| Climate       | `SimWorld.Climate`             | `SimWorld.Climate`              | Services + Events; Abstractions still in core       | ✅                  | 🟡 Partial      | ✅                   | In progress |
| Geology       | `SimWorld.Geology`             | `SimWorld.Geology`              | Jobs + Services + Events; Abstractions in core/Jobs | ✅                  | 🟡 Partial      | ✅                   | In progress |
| Hydrology     | `SimWorld.Hydrology`           | `SimWorld.Hydrology`            | Services + Events; Abstractions in core contracts   | ✅                  | 🟡 Partial      | ✅                   | In progress |
| Species       | `SimWorld.Species`             | `SimWorld.Species`              | Services + Events; Abstractions in core contracts   | ✅                  | 🟡 Partial      | ✅                   | In progress |
| Language      | `SimWorld.Language`            | `SimWorld.Language`             | Services + Events; Abstractions in core contracts   | ✅                  | 🟡 Partial      | ✅                   | In progress |
| Culture       | `SimWorld.Culture`             | `SimWorld.Culture`              | Services + Events; Abstractions in core contracts   | ✅                  | 🟡 Partial      | ✅                   | In progress |
| Settlement    | `SimWorld.Settlement`          | `SimWorld.Settlement`           | Abstractions + Events + Services                    | ✅                  | 🟡 Partial      | ✅                   | In progress |
| Political     | `SimWorld.Political`           | `SimWorld.Political`            | Abstractions + Events + Services                    | ✅                  | 🟡 Partial      | ✅                   | In progress |
| WorldCreation | `SimWorld.WorldCreation`       | `SimWorld.Core` (WorldCreation) | Contracts complete (stages/config/payloads)         | ✅ (no ECS here)    | 🟡 Genesis      | N/A (core service)   | In progress |
| Core/Infra    | `SimWorld.Abstractions` + Time | `SimWorld.Ecs`, `SimWorld.Core` | Cross-domain primitives + ECS interfaces            | ✅ (by design)      | N/A             | N/A                  | Stable      |

Legend:

- ✅ aligned with RFC-022 intent.
- 🟡 partially aligned; migration work remains.
- ❌ not yet aligned or requires investigation.

This table is expected to evolve as the migration progresses and should be updated along with relevant PRs.

---

## 6. Acceptance Criteria

RFC-022 can be considered **implemented** when all of the following hold:

1. **Structure**

   - Every major domain has both a contracts project (`SimWorld.{Domain}` under `contracts/`) and a plugin project (`SimWorld.{Domain}` under `plugins/`).
   - Each domain contracts project has `Abstractions/`, `Events/`, and `Services/` folders populated appropriately.

2. **Events**

   - All domain-specific event payloads live in per-domain `Events/` folders.
   - `SimWorld.Events` contains only cross-domain glue or is retired.

3. **ECS Boundary**

   - No Arch ECS runtime types appear in any `contracts/` project.
   - ECS systems, worlds, and schedulers live only in `SimWorld.Ecs` and domain plugin projects.

4. **Services & Hosts**

   - Each domain exposes a clear `IService` contract and corresponding `Service` implementation.
   - Hosts depend only on contracts + DI extensions, not directly on plugin internals.

5. **Tests & Tooling**
   - The full test suite passes (`dotnet test` from `project/`).
   - DTO/schema generation (RFC-021) and any future repository generators (RFC-023) operate correctly with the domain-sliced layout.

When these criteria are met, RFC-022 can be flipped from **Draft** to **Adopted**, and this migration plan can be archived as historical context.
