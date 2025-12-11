# RFC-024: World Creation Pipeline Refactor

## Status: Draft

## Author: SimWorld Team

## Created: 2025-12-10

## Depends On: RFC-001, RFC-002, RFC-004, RFC-005, RFC-008, RFC-015, RFC-018, RFC-020, RFC-022

---

## 1. Overview

RFC-020 defines the **World Creation Pipeline** conceptually (stages, events, error handling), but the current implementation in `SimWorld.Core` is:

- Partially implemented
- Out of sync with the current domain model and contracts
- Explicitly **excluded from the build** via `SimWorld.Core.csproj`

This RFC defines a **refactor plan** to bring the world-creation implementation in line with:

- The new **`SimWorld.WorldCreation`** contracts slice (RFC-022)
- The current **`World`** aggregate and **`WorldEvent`** schema (RFC-002, RFC-009, RFC-021)
- The domain slices for **Geology**, **Species**, **Culture**, **Settlement**, and **Primordial text**

The goal is to:

- Turn the parked prototype in `Services/WorldCreation` into a first-class, RFC-020-compliant pipeline
- Do so **incrementally**, one subsystem at a time, while keeping the solution buildable and tests passing

---

## 2. Current State

### 2.1 Code Locations

World-creation implementation (now included in the build):

- `project/plugins/SimWorld.Core/Services/WorldCreation/`:
  - `WorldCreationPipeline.cs`
  - `GenesisEmitter.cs`
  - `SpatialBootstrapper.cs`
  - `PhysicalBootstrapper.cs`
  - `PrimordialBootstrapper.cs`
  - `SpeciesSeeder.cs`
  - `CultureSeeder.cs`
  - `WorldValidator.cs`

Unit tests:

- `project/tests/SimWorld.Tests.Unit/WorldCreation/WorldCreationPipelineTests.cs`

### 2.2 Contracts

Old contracts (still in use by compiled code):

- `project/contracts/SimWorld.Abstractions/WorldCreation/`:
  - `WorldCreationConfig.cs`
  - `WorldCreationResult.cs`
  - `WorldValidationResult.cs`
  - `GenesisEventPayload.cs`
  - `WorldPresets.cs`
  - `IWorldCreationPipeline.cs`

New contracts (RFC-022-style slice, already created):

- `project/contracts/SimWorld.WorldCreation/`:
  - `SimWorld.WorldCreation.csproj`
  - `WorldCreationConfig`
  - `PipelineErrorBehavior`
  - `WorldCreationStage`
  - `StageResult`
  - `WorldCreationResult`
  - `WorldValidationResult`
  - `GenesisEventPayload`
  - `WorldPresets`

At the time of writing, the **new contracts project is compiled and referenced**, the **WorldCreation services are included**, and the old Abstractions contracts are still present for backwards compatibility.

### 2.3 Divergences from Current Model

The parked implementation diverges from the current model in several ways:

- **World aggregate**:

  - Code assumes `World` has mutable properties like `Name`, `Description`, `CanonicalScale`, `CreatedAt` (DateTimeOffset), etc.
  - Current `World` requires additional fields (`CurrentPhase`, `GenesisHash`, `CurrentHash`, `UpdatedAt`) and different types (`Seed` as `long`, timestamps as numeric ticks, etc.).

- **WorldEvent schema**:

  - Code uses properties like `Timestamp` and string payloads.
  - Current `WorldEvent` has required fields: `Id`, `SchemaVersion`, `RecordedAt`, `Hash`, and uses `JsonDocument` for `Payload`.

- **Primordial name generator**:

  - Code calls methods such as `GenerateCultureName`, `GenerateSettlementName`, `GenerateTraitName` that no longer exist on `IPrimordialNameGenerator`.

- **Settlement and culture domain**:
  - Code treats `Settlement` as a flat object with properties such as `CultureId`, `IsMajorCity`, `IsTradeHub`, `Site`, `Area`, etc.
  - Current domain separates concerns into `SimWorld.Settlement.Settlement` aggregate and summary types under `SimWorld.Abstractions.Settlement`.

Because of these differences, simply re-enabling the WorldCreation services produces many compile errors and would likely break runtime expectations.

---

## 3. Goals and Non-Goals

### 3.1 Goals

1. **Make `IWorldCreationPipeline` a first-class service** implemented in `SimWorld.Core`, backed by the `SimWorld.WorldCreation` contracts.
2. **Align genesis and events** with the current `World` aggregate and `WorldEvent` schema, including hash chain semantics (RFC-002).
3. **Align terrain bootstrap** with RFC-015 (temporal terrain keyframes) and current geology contracts.
4. **Align primordial bootstrap** with RFC-016 (Tracery text & primordial language).
5. **Align species and culture seeding** with the `SimWorld.Species` and `SimWorld.Culture` / `SimWorld.Settlement` slices.
6. **Align validation** with hash chain integrity, region graph invariants, and spatial/terrain readiness.
7. Do all of the above **incrementally**, while keeping `dotnet build` and `dotnet test` green after each step.

### 3.2 Non-Goals

- Redesigning the fundamental stages of RFC-020 (Configuration, Genesis, Spatial, Physical, Primordial, Species, Culture, Validation).
- Redesigning the `World` or `WorldEvent` core schemas (those are governed by earlier RFCs).
- Implementing advanced world-creation configuration UIs or CLI flows (host-level concerns).

---

## 4. Refactor Plan (Phased)

The refactor will be executed in **phases**, each focused on a small subsystem. Each phase should:

- Re-enable only the necessary files.
- Fix compile errors for that subsystem.
- Add/repair unit tests where practical.
- Run `dotnet build SimWorld.sln` and `dotnet test SimWorld.sln` before moving on.

### Phase 0 – Contracts and Isolation (DONE)

- [x] Create `SimWorld.WorldCreation` contracts project and move/sync contract types (config, results, stages, presets, genesis payload).
- [x] Initially keep `Services/WorldCreation` excluded from `SimWorld.Core` build until refactor phases complete.
- [x] Initially keep `WorldCreationPipelineTests` excluded from unit tests.

### Phase 1 – Genesis and World/WorldEvent Alignment

**Scope**:

- `GenesisEmitter`
- `World` aggregate initialization for new worlds
- `WorldEvent` construction for `Genesis` event

**Tasks**:

1. Update `GenesisEmitter` to construct `World` using the **current aggregate shape**:
   - Set required properties: `Id`, `Seed`, `CanonicalScale`, `CreatedTick`, `CurrentPhase`, `GenesisHash`, `CurrentHash`, `UpdatedAt`, etc.
   - Avoid direct `DateTimeOffset` storage on the aggregate if the current model uses ticks or canonical time.
2. Update `GenesisEmitter` to construct a `WorldEvent` using the **current event schema**:
   - Set required properties: `Id`, `WorldId`, `Tick`, `SchemaVersion`, `RecordedAt`, `Hash` (or leave for event store if appropriate), `EventType`, `DomainLayer`, `EntityType`, `EntityId`, `Payload` as `JsonDocument`.
3. Replace usages of `Timestamp` and string payloads with the current approach (typically `DateTimeOffset` → ticks and `JsonDocument` payload).
4. Emit `Rfc020EventTypes.WorldEvents.Genesis` exactly once as the first event in the world’s history.
5. Add/repair unit tests that:
   - Call `GenesisEmitter.EmitGenesisAsync` with a `WorldCreationConfig` from `SimWorld.WorldCreation`.
   - Assert that a `World` is created with the right core properties.
   - Assert that a single `Genesis` event is appended with a correctly shaped payload.

### Phase 2 – Spatial Bootstrap (Region Graph)

**Scope**:

- `SpatialBootstrapper`
- Integration with `IHierarchicalVoronoiSubdivider` (Spade / NTS)
- `Region` and `RegionRepository` usage

**Tasks**:

1. Verify that `SpatialBootstrapper` uses the current `Region` shape (vertices, area, parents/children, neighbors, statuses).
2. Ensure generated polygons comply with RFC-019 (Region Polygon Specification) invariants:
   - CCW winding
   - Simplicity
   - Minimum area (`MinAreaClu2`)
3. Ensure `RegionFormed` (and related) events use the current `WorldEvent` schema.
4. Add/repair unit or integration tests that:
   - Run a small L0 bootstrap and validate region count, connectivity, and polygon validity.

**Alternative (Option B – subdivider-driven plates, not implemented):**

- Use `IHierarchicalVoronoiSubdivider` directly to generate L0 cells and then reinterpret the returned child `Region` instances as tectonic plates by overriding their `Type` and `Level`.
- This keeps more logic inside the generic subdivider but blurs the semantics of `RegionType` for this stage. For RFC-024, Phase 2 adopts **Option A** (explicit L0 plate creation in `SpatialBootstrapper`) and tracks Option B here as a future alternative if we later want a more heavily subdivider-centric design.

### Phase 3 – Physical Bootstrap (Terrain / RFC-015)

**Scope**:

- `PhysicalBootstrapper`
- `IHeightfieldService` / terrain config
- Terrain-related `WorldEvent` emissions

**Tasks**:

1. Align `PhysicalBootstrapper` with RFC-015:
   - Procedural tectonics path (base heights + noise).
   - External heightfield path.
   - External keyframed path (minimal support for now).
2. Update `WorldEvent` construction for `TerrainSourceSet` to use required fields and `JsonDocument` payload.
3. Ensure any keyframe registration logic uses the current geology contracts and keyframe store APIs.
4. Add focused tests that:
   - Run `BootstrapAsync` with different `TerrainConfig` modes.
   - Assert that correct `TerrainSourceSet` events are emitted and heightfield metadata is consistent.

### Phase 4 – Primordial Bootstrap (RFC-016)

**Scope**:

- `PrimordialBootstrapper`
- `IPrimordialNameGenerator`
- `IPrimordialLexemeRepository`

**Tasks**:

1. Align lexeme generation with RFC-016 and the current primordial abstractions:
   - Use the current `SemanticField` set.
   - Avoid hard-coded generation loops that conflict with invariants.
2. Replace any obsolete name-generation APIs (e.g., `GenerateCultureName`, `GenerateTraitName`) with either:
   - Updated methods in `IPrimordialNameGenerator`, or
   - Dedicated services in the text layer (`SimWorld.Text.Tracery` and friends).
3. Ensure `PrimordialVocabularyCreated` events are emitted using the current `WorldEvent` schema and payload conventions.
4. Add tests that validate:
   - Lexeme counts and coverage.
   - Event emission and payload contents.

### Phase 5 – Species Seeds (SimWorld.Species)

**Scope**:

- `SpeciesSeeder`
- `WorldGenerationService`
- `ISpeciesRepository`

**Tasks**:

1. Align species generation requests (`SpeciesGenerationRequest`) with current species contracts.
2. Ensure region lookups and habitat mappings respect current spatial models.
3. Emit speciation events using the `WorldEvent` schema and event types defined for species RFCs.
4. Add tests that:
   - Verify seeding logic produces reasonable species distributions.
   - Assert on events and repository interactions.

### Phase 6 – Culture & Settlement Seeds (SimWorld.Culture / SimWorld.Settlement)

**Scope**:

- `CultureSeeder`
- `ICultureRepository`
- `ISettlementRepository` (now in `SimWorld.Settlement`)

**Tasks**:

1. Align `Culture` creation with current `SimWorld.Culture` aggregate shape and defaults.
2. Align `Settlement` creation with the `SimWorld.Settlement.Settlement` aggregate and its required fields.
3. Replace obsolete `IPrimordialNameGenerator` methods with appropriate text/primordial services for culture and settlement naming.
4. Emit `CultureFounded` and `SettlementFounded` (or their RFC-specific equivalents) using the current `WorldEvent` schema.
5. Add tests that cover:
   - Culture count vs. world scale.
   - Settlement distribution and basic invariants.

### Phase 7 – Validation (Hash Chain, Regions, Terrain, Lexemes)

**Scope**:

- `WorldValidator`
- Hash chain verification (`IEventStore.VerifyIntegrity`)
- Region graph & polygon checks
- Heightfield and primordial vocabulary checks

**Tasks**:

1. Align `WorldValidator` with the new `WorldValidationResult` contract from `SimWorld.WorldCreation`.
2. Ensure validation covers:
   - Event hash chain integrity.
   - Region connectivity and polygon validity.
   - Heightfield existence / readiness.
   - Primordial vocabulary non-empty and above minimum thresholds.
3. Emit `WorldReady` events only when all required invariants pass.
4. Add tests that:
   - Exercise both success and failure paths.
   - Check how validation errors and warnings are aggregated into `WorldValidationResult`.

### Phase 8 – Pipeline Integration & Tests

**Scope**:

- `WorldCreationPipeline` orchestration logic
- DI registration
- Host/CLI entrypoints (minimal wiring)

**Tasks**:

1. Wire `WorldCreationPipeline` to:
   - Call the refactored subsystem services in the order defined by RFC-020.
   - Map each stage to `WorldCreationStage` and `StageResult` correctly.
2. Add a DI extension (e.g., `AddWorldCreationPipeline`) in `SimWorld.Core` to register:
   - `WorldCreationPipeline` as `IWorldCreationPipeline`.
   - Any supporting services not already registered.
3. Re-enable and update `WorldCreationPipelineTests` to:
   - Use `SimWorld.WorldCreation.WorldPresets` / `WorldCreationConfig`.
   - Assert on the new `StageResult` structure and `WorldValidationResult`.
4. Optionally add a smoke test via CLI or API that creates a small world and validates it.

---

## 5. Implementation Status

**As of 2025-12-10 (updated)**:

- **Contracts**:
  - `SimWorld.WorldCreation` project exists and builds.
  - Core pipeline contracts (config, stages, results, presets, genesis payload) are defined.
- **Implementation**:
  - **Phase 1 – Genesis**: `GenesisEmitter` refactored to current `World` aggregate and `WorldEvent` schema and included in `SimWorld.Core`.
  - **Phase 2 – Spatial Bootstrap**: `SpatialBootstrapper` refactored to use current `Region` shape and `RegionFormed` events; polygons validated against RFC-019 invariants.
  - **Phase 3 – Physical Bootstrap**: `PhysicalBootstrapper` refactored to align with RFC-015 (procedural, external, keyframed), using current geology contracts and `WorldEvent` schema.
  - **Phase 4 – Primordial Bootstrap**: `PrimordialBootstrapper` refactored to current primordial contracts (`SemanticField`, `IPrimordialLexemeRepository`, `IPrimordialNameGenerator`) and `WorldEvent` schema.
  - **Phase 5 – Species Seeds**: `SpeciesSeeder` refactored to current species contracts and `WorldEvent` schema, included in `SimWorld.Core`, with smoke tests verifying species creation and `Speciation` events.
  - **Phase 6 – Culture & Settlement Seeds**: `CultureSeeder` refactored to current culture and settlement aggregates, emits `CultureFounded` and `SettlementFounded` events using the current `WorldEvent` schema, and is covered by smoke tests that verify culture/settlement creation and event emission.
  - **Phase 7 – Validation**: `WorldValidator` refactored to use `WorldValidationResult` from `SimWorld.WorldCreation`, verifies hash chain integrity via `IEventStore.VerifyIntegrity`, checks regions/heightfield/primordial vocabulary, and emits a `WorldReady` event using the current `WorldEvent` schema when validation passes.
  - **Phase 8 – Pipeline Integration & DI**:
    - `WorldCreationPipeline` orchestrates all stages using `WorldCreationStage` and `StageResult` from `SimWorld.WorldCreation`.
    - A DI extension `AddWorldCreationPipeline` is available in `SimWorld.Core.Services.WorldCreation.WorldCreationServiceCollectionExtensions` to register `WorldCreationPipeline` as `IWorldCreationPipeline` and all supporting stage services.
- **Tests**:
  - Smoke tests exist for Genesis, Spatial, Physical, Primordial, Species, and Culture/Settlement stages in `SimWorld.Tests.Unit.WorldCreation` and are passing.
  - `WorldCreationPipelineTests` are enabled in `SimWorld.Tests.Unit` and assert that all stages execute and that `WorldCreationResult`/`WorldValidationResult` are populated correctly.

This RFC remains **Draft** as of this revision but the implementation described here is in place and exercised by the automated test suite. Host-level wiring (CLI/API commands that call the pipeline) is considered a separate concern and can build on this foundation.

---

## 6. Risks and Open Questions

- **Risk**: Enabling partially refactored world-creation code could destabilize builds and tests if not done incrementally.
- **Risk**: Changes to `World` and `WorldEvent` may continue as other RFCs evolve; this refactor must track those decisions.
- **Question**: Should the old `SimWorld.Abstractions.WorldCreation` contracts be deprecated immediately after the new slice is fully adopted, or kept as legacy aliases for a transition period?
- **Question**: Should the pipeline support multiple configuration DTOs (e.g., different presets with additional knobs), or should those be layered via hosts/CLI only?

These will be revisited as each phase is implemented.
