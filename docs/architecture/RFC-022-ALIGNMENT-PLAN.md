# RFC-022 Alignment & Refactoring Plan

_Date: 2025-12-10_

## 1. Scope

This document captures the current state of the codebase relative to **RFC-022: Domain-Sliced Project Organization** and proposes a **phased refactoring plan**.

Goals:

- Eliminate duplicated / misplaced domain types.
- Ensure each domain follows the `contracts/` vs `plugins/` split.
- Keep the system building and tests passing at every step.

Non-goals (for now):

- Large-scale namespace renames.
- Changing public API shapes beyond moving types to their correct projects.

---

## 2. Current State (High Level)

### 2.1 Contracts (project/contracts)

- **SimWorld.Abstractions** (cross-cutting contracts, but currently contains domain-specific types):
  - `Climate/`: `ClimateZone`, `KoppenClassification`.
  - `Geology/`: `TerrainConfig`, `TerrainKeyframe`, `TerrainAnchoringConfig`, `TerrainTimeline`, `TerrainSourceKind`, `TerrainKeyframeSourceKind`, `IHeightfieldKeyframeStore`, `ITerrainKeyframeService`, `IGeologyRepository`, `IGeologySystem`.
  - `Culture/`: `Culture`, `ICultureRepository`.
  - `Settlement/`: `Settlement`, `ISettlementRepository`.
  - `Language/`: large set of language models, repositories, and mapping helpers.
  - `Space/`: shared spatial primitives and services (Region, RegionPolygonValidator, Region\* services).
- **Per-domain contracts already created but thin**:
  - `SimWorld.Climate/Services`: domain `IService` + `ProxyService` (per RFC-022 pattern).
  - `SimWorld.Geology/Jobs`, `SimWorld.Geology/Services`: GPU job contracts and geology `IService` + `ProxyService`.
  - `SimWorld.Culture/Services`, `SimWorld.Language/Services`, `SimWorld.Settlement/Abstractions + Services`, `SimWorld.Species/Services`.
  - Many domains have **services** projects but still rely on `SimWorld.Abstractions` for their core models.
- **SimWorld.Events**:
  - Legacy/shared event DTOs for multiple domains (Biology, Terrain, Versioning, Materialization).

### 2.2 Plugins (project/plugins)

- **SimWorld.Core** (large cross-domain plugin):
  - `Services/`: `SpatialRegionService`, `RegionFactory`, `RegionMerger`, `RegionBoundaryChanger`, `RegionLocator`, world generation, naming, language services, etc.
  - Acts as a de-facto home for many domain behaviors that RFC-022 wants under per-domain plugins.
- **Per-domain plugins**:
  - `SimWorld.Climate`, `SimWorld.Climate.Gpu` – early alignment with RFC-022.
  - `SimWorld.Geology`, `SimWorld.Geology.Gpu` – geology systems + terrain keyframes (RFC-015).
  - `SimWorld.Culture`, `SimWorld.Language`, `SimWorld.Settlement`, `SimWorld.Species` – exist but are relatively thin; much behavior still in `SimWorld.Core` or other plugins.
- **Storage plugins**:
  - Already mostly RFC-022-aligned: `SimWorld.Storage.Events.ArangoDB`, `SimWorld.Storage.Documents.ArangoDB`, `SimWorld.Storage.Graphs.ArangoDB`, `SimWorld.Storage.TimeSeries.QuestDB`, plus transitional `SimWorld.Storage.ArangoDB`.

---

## 3. Duplications & Violations (By Domain)

### 3.1 Climate

- **Contracts**:
  - Climate models (`ClimateZone`, `KoppenClassification`) live in `SimWorld.Abstractions/Climate`.
  - `SimWorld.Climate` contracts project exists but only exposes **Services/** (IService + ProxyService).
- **Plugins**:
  - Climate ECS systems and behavior are currently mixed into `SimWorld.Core` (e.g., world-scale services, possibly climate projectors).

**Issue**: Domain contracts are split between `SimWorld.Abstractions` and `SimWorld.Climate`; behavior is not clearly isolated into `plugins/SimWorld.Climate`.

### 3.2 Geology

- **Contracts**:
  - `SimWorld.Abstractions/Geology` contains all core geology contracts and models, including the RFC-015 types.
  - `SimWorld.Geology` contracts project exists but is currently focused on Jobs/Services.
- **Plugins**:
  - `SimWorld.Geology` and `SimWorld.Geology.Gpu` implement the geology pipeline and GPU jobs as desired by RFC-015.

**Issue**: Geology is functionally correct, but contracts are not yet arranged as a clean domain slice (`SimWorld.Geology/Abstractions` + thin `SimWorld.Abstractions` wrappers).

### 3.3 Spatial

- **Contracts**:
  - All spatial primitives and services live in `SimWorld.Abstractions.Space` (Region, RegionBoundary, RegionPolygonValidator, etc.).
  - There is currently **no** `SimWorld.Spatial` contracts project.
- **Plugins**:
  - Spatial services (RegionFactory, RegionMerger, RegionLocator, SpatialRegionService, Voronoi subdividers) live in `SimWorld.Core/Services`.

**Issue**: Spatial is a major domain with no domain-sliced projects; everything is in `SimWorld.Abstractions` + `SimWorld.Core`.

### 3.4 Language

- **Contracts**:
  - `SimWorld.Abstractions.Language` contains a rich language model and service contracts.
  - `SimWorld.Language` contracts project exists but only has Services/ (IService + ProxyService).
- **Plugins**:
  - Core language behavior (etymology, glyphs, orthography, sound changes) is in `SimWorld.Core/Services`.

**Issue**: Clear duplication/split between `SimWorld.Abstractions.Language` and `SimWorld.Language`; domain behavior still centralized in `SimWorld.Core`.

### 3.5 Culture & Settlement

- **Contracts**:
  - `SimWorld.Abstractions.Culture`, `SimWorld.Abstractions.Settlement` contain aggregates and repository interfaces.
  - `SimWorld.Settlement/Abstractions` already exists (partially migrated); `SimWorld.Culture` currently only has Services/.
- **Plugins**:
  - Settlement ECS systems live under `plugins/SimWorld.Settlement/Ecs` (partially aligned with RFC-022).
  - Some culture behavior may still live in `SimWorld.Core`.

**Issue**: Settlement is mid-migration (Abstractions split across two projects). Culture has split contracts vs services, but domain logic not fully migrated into a dedicated plugin.

### 3.6 Events

- **SimWorld.Events** hosts shared/legacy domain events.
- RFC-022 expects new events to live under `SimWorld.{Domain}/Events`.

**Issue**: Domain events are centralized rather than per-domain; migration will be incremental.

---

## 4. Refactoring Plan (Phased)

### Phase 1 – Documentation & Guardrails (Now)

1. **Mark RFC-015 and RFC-019 as Implemented** with concise Implementation sections (done).
2. **Capture this plan** (this document) so future work follows RFC-022 and avoids new leakage.

_No code moves in this phase; only documentation and planning._

### Phase 2 – Contracts Realignment

Goal: introduce per-domain contracts in `SimWorld.{Domain}/Abstractions` and treat `SimWorld.Abstractions` as cross-cutting + legacy shim.

For each domain (Climate, Geology, Language, Culture, Settlement, Spatial):

1. **Create/expand `SimWorld.{Domain}/Abstractions`**:

   - Move or mirror domain models from `SimWorld.Abstractions.{Domain}` into `SimWorld.{Domain}.Abstractions`.
   - For Geology: `TerrainConfig`, `TerrainKeyframe`, `TerrainAnchoringConfig`, `TerrainTimeline`, `TerrainSourceKind`, `TerrainKeyframeSourceKind`, geology repositories/system contracts.
   - For Climate: `ClimateZone`, `KoppenClassification`.
   - For Settlement: full aggregate + repository (following the existing partial migration).
   - For Language/Culture: major domain aggregates and repository interfaces.
   - For Spatial: introduce `SimWorld.Spatial` contracts project over time, starting with type-forwarding from `SimWorld.Abstractions.Space`.

2. **Update references gradually**:

   - New code and new domains should reference `SimWorld.{Domain}.Abstractions` directly.
   - `SimWorld.Abstractions` may:
     - Re-export types, or
     - Provide thin wrapper interfaces that delegate to `SimWorld.{Domain}`.

3. **Keep builds green**:
   - Introduce new projects and types first, wire references, then deprecate old locations once usages are migrated.

### Phase 3 – Plugin Realignment (Behavior)

Goal: move domain behavior out of `SimWorld.Core` into per-domain plugins.

1. **Spatial slice**:

   - Create `plugins/SimWorld.Spatial/` with `Ecs/` and `Services/`.
   - Move `SpatialRegionService`, `RegionFactory`, `RegionMerger`, `RegionLocator`, Voronoi subdividers, and related spatial services out of `SimWorld.Core/Services` into `SimWorld.Spatial`.
   - Keep `SimWorld.Core` focused on cross-cutting orchestration (e.g., `WorldService`).

2. **Language slice**:

   - Create `plugins/SimWorld.Language/Ecs` as needed.
   - Move language-specific services (`EtymologyService`, `OrthFormGenerator`, `SoundChangeEngine`, etc.) from `SimWorld.Core/Services` into `SimWorld.Language`.

3. **Climate & Geology slices**:

   - Ensure all climate/geology ECS systems live under `plugins/SimWorld.Climate` and `plugins/SimWorld.Geology`.
   - Remove any remaining climate/geology logic from `SimWorld.Core`.

4. **Culture & Settlement slices**:
   - Complete the Settlement migration by removing duplicated models from `SimWorld.Abstractions.Settlement` once all consumers use `SimWorld.Settlement/Abstractions`.
   - Move cultural systems/services from `SimWorld.Core` into `plugins/SimWorld.Culture`.

### Phase 4 – Events Migration

1. For each domain, introduce `SimWorld.{Domain}/Events` and define new events there.
2. Gradually migrate existing events from `SimWorld.Events` into per-domain event projects.
3. Keep `SimWorld.Events` as a transitional home for shared or legacy events until migration is complete.

### Phase 5 – Cleanup & Enforcement

1. Remove deprecated types from `SimWorld.Abstractions.{Domain}` once all usages are migrated.
2. Add analyzer or simple validation rules to prevent new domain-specific types from being added directly under `SimWorld.Abstractions` or `SimWorld.Core`.
3. Update RFC-INDEX and domain RFCs to reference the new project layout.

---

## 5. Immediate Next Steps

Recommended short-term tasks:

1. **Geology**

   - Add `SimWorld.Geology/Abstractions` and move or mirror geology contracts from `SimWorld.Abstractions.Geology`.
   - Update RFC-015 to reference the new namespaces once stabilized.

2. **Spatial**

   - Design `SimWorld.Spatial` contracts + plugins following RFC-022.
   - Identify the minimal set of spatial services to migrate first (e.g., `SpatialRegionService`).

3. **Language/Culture**
   - Mirror the Settlement migration pattern: move aggregates + repositories into `SimWorld.{Domain}/Abstractions`, then move systems/services into plugins.

All of these should be done incrementally, with `dotnet build` and `dotnet test` run from `project/` after each step to ensure stability.
