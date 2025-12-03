# Task List: Traceable Geology & Climate

**Based on Plan**: `.specify/specs/traceable-geology-climate/plan.md`
**Based on Spec**: `.specify/specs/traceable-geology-climate/spec.md`
**RFC Reference**: `docs/rfcs/005-traceable-geology-climate.md`
**Created**: 2025-12-03
**Last Updated**: 2025-12-03

---

## Overview

**Total Tasks**: 47
**Estimated Effort**: Very Large (6-8 weeks)
**Current Phase**: Phase 1 - Data Models and Schemas

This task list implements three foundational domain layers: Geology (tectonics, terrain, erosion), Climate (zones, ice ages, desertification), and Hydrology (rivers, floods).

---

## Phase 1: Data Models and Schemas (Tasks 1-8)

### Task 1: Create Plate Data Model

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create the `Plate` record for tectonic plate entities with canonical units.

**Acceptance Criteria**:

- [ ] Record created: `Plate` in `SimWorld.Abstractions/Geology/`
- [ ] Fields: Id, WorldId, Center (Vector2), Velocity (Vector2), Density, ElevationBase (CanonicalLength), FormedTick, BoundaryIds
- [ ] All required fields use `required` keyword
- [ ] Uses CanonicalLength and CanonicalTick from RFC-004
- [ ] XML documentation complete
- [ ] Unit tests verify model construction

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Geology/Plate.cs`
- `project/tests/SimWorld.Tests.Unit/Geology/PlateTests.cs`

**Testing**:

- [ ] Test model creation with valid data
- [ ] Test canonical unit usage
- Run `dotnet build && dotnet test`

---

### Task 2: Create TerrainConfig Model

**Priority**: High
**Complexity**: Medium
**Dependencies**: None
**Estimated Effort**: Medium (3-4 hours)
**Status**: ⏳ Pending

**Description**:
Create the `TerrainConfig` record for terrain source configuration with support for procedural and external heightfields.

**Acceptance Criteria**:

- [ ] Record created: `TerrainConfig` in `SimWorld.Abstractions/Geology/`
- [ ] Enum: `TerrainSourceKind` (ProceduralTectonics, ExternalHeightfieldFixed, ExternalHeightfieldSeeded, ExternalKeyframed)
- [ ] Enum: `TerrainExtrapolationMode` (HoldLastKeyframe, FreeTectonics)
- [ ] Fields: TerrainSource, ExternalSourceId, ExternalSourceVersion, Keyframes, ExtrapolationMode
- [ ] ExternalSourceId and ExternalSourceVersion nullable (required only for external modes)
- [ ] XML documentation complete
- [ ] Unit tests verify all terrain source modes

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Geology/TerrainConfig.cs`
- `project/contracts/SimWorld.Abstractions/Geology/TerrainSourceKind.cs`
- `project/contracts/SimWorld.Abstractions/Geology/TerrainExtrapolationMode.cs`
- `project/tests/SimWorld.Tests.Unit/Geology/TerrainConfigTests.cs`

**Testing**:

- [ ] Test ProceduralTectonics mode
- [ ] Test ExternalHeightfieldFixed mode with sourceId
- [ ] Test ExternalHeightfieldSeeded mode
- Run `dotnet build && dotnet test`

---

### Task 3: Create ClimateZone Data Model

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create the `ClimateZone` record and `KoppenClassification` enum.

**Acceptance Criteria**:

- [ ] Record created: `ClimateZone` in `SimWorld.Abstractions/Climate/`
- [ ] Enum: `KoppenClassification` with 16 types (Af, Am, Aw, BWh, BWk, BSh, BSk, Csa, Csb, Cfa, Cfb, Dfa, Dfb, Dfc, ET, EF)
- [ ] Fields: Id, RegionId, Type, AvgTemp, AnnualRainfall, LastUpdated (CanonicalTick)
- [ ] All required fields use `required` keyword
- [ ] XML documentation complete
- [ ] Unit tests verify model construction

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Climate/ClimateZone.cs`
- `project/contracts/SimWorld.Abstractions/Climate/KoppenClassification.cs`
- `project/tests/SimWorld.Tests.Unit/Climate/ClimateZoneTests.cs`

**Testing**:

- [ ] Test model creation with all Köppen types
- Run `dotnet build && dotnet test`

---

### Task 4: Create RiverSegment Data Model

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create the `RiverSegment` record for river graph edges.

**Acceptance Criteria**:

- [ ] Record created: `RiverSegment` in `SimWorld.Abstractions/Hydrology/`
- [ ] Fields: Id, SourceRegionId, TargetRegionId, VoronoiEdgeId, Volume, SedimentLoad, RiverId
- [ ] All required fields use `required` keyword
- [ ] XML documentation complete
- [ ] Unit tests verify model construction

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Hydrology/RiverSegment.cs`
- `project/tests/SimWorld.Tests.Unit/Hydrology/RiverSegmentTests.cs`

**Testing**:

- [ ] Test model creation
- [ ] Test upstream/downstream relationships
- Run `dotnet build && dotnet test`

---

### Task 5: Create GeologyRegionData Model

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 2
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create the `GeologyRegionData` record linking regions to Voronoi cells.

**Acceptance Criteria**:

- [ ] Record created: `GeologyRegionData` in `SimWorld.Abstractions/Geology/`
- [ ] Fields: RegionId, VoronoiCellIds (List<int>), VersionTick, TerrainSourceOverride (nullable)
- [ ] All required fields use `required` keyword
- [ ] XML documentation references RFC-008
- [ ] Unit tests verify model construction

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/Geology/GeologyRegionData.cs`
- `project/tests/SimWorld.Tests.Unit/Geology/GeologyRegionDataTests.cs`

**Testing**:

- [ ] Test model creation
- [ ] Test terrain source override precedence
- Run `dotnet build && dotnet test`

---

### Task 6: Create Geology JSON Schemas

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 1, 2, 5
**Estimated Effort**: Medium (3-4 hours)
**Status**: ⏳ Pending

**Description**:
Create JSON schemas for Plate, TerrainConfig, and GeologyRegionData.

**Acceptance Criteria**:

- [ ] Schema created: `project/schemas/geology/plate.schema.json`
- [ ] Schema created: `project/schemas/geology/terrain-config.schema.json`
- [ ] Schema created: `project/schemas/geology/geology-region-data.schema.json`
- [ ] All schemas have Schema ID: `https://sim-world.local/schemas/...`
- [ ] All fields match C# models
- [ ] Schemas validate successfully with `task validate-schemas`
- [ ] DTOs generated successfully with `task generate-dtos`

**Files to Create**:

- `project/schemas/geology/plate.schema.json`
- `project/schemas/geology/terrain-config.schema.json`
- `project/schemas/geology/geology-region-data.schema.json`

**Testing**:

- Run `task validate-schemas`
- Run `task generate-dtos`
- Run `dotnet build`

---

### Task 7: Create Climate and Hydrology JSON Schemas

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 3, 4
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create JSON schemas for ClimateZone and RiverSegment.

**Acceptance Criteria**:

- [ ] Schema created: `project/schemas/climate/climate-zone.schema.json`
- [ ] Schema created: `project/schemas/hydrology/river-segment.schema.json`
- [ ] Köppen classification enum defined in schema
- [ ] All schemas validate successfully
- [ ] DTOs generated successfully

**Files to Create**:

- `project/schemas/climate/climate-zone.schema.json`
- `project/schemas/hydrology/river-segment.schema.json`

**Testing**:

- Run `task validate-schemas`
- Run `task generate-dtos`
- Run `dotnet build`

---

### Task 8: Update WorldMetadata Schema with TerrainConfig

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 6
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Add `terrainConfig` field to WorldMetadata schema.

**Acceptance Criteria**:

- [ ] WorldMetadata schema updated with terrainConfig field
- [ ] terrainConfig references terrain-config.schema.json
- [ ] Field is required
- [ ] Schema validates successfully
- [ ] WorldMetadataDto regenerated with new field

**Files to Modify**:

- `project/schemas/world-metadata.schema.json`

**Files to Regenerate**:

- `project/contracts/SimWorld.Abstractions/Generated/WorldMetadataDto.cs`

**Testing**:

- Run `task validate-schemas`
- Run `task generate-dtos`
- Run `dotnet build && dotnet test`

---

## Phase 2: Event Schemas (Tasks 9-17)

### Task 9: Create PlateUplift Event Schema

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create JSON schema for PlateUplift event payload.

**Acceptance Criteria**:

- [ ] Schema created: `project/schemas/events/geology/plate-uplift-event.schema.json`
- [ ] Fields: plateA, plateB, collisionType (enum), upliftAmount, affectedArea
- [ ] upliftAmount and affectedArea documented as canonical units
- [ ] collisionType enum: Convergent, Divergent, Transform
- [ ] Schema validates successfully
- [ ] DTO generated successfully

**Files to Create**:

- `project/schemas/events/geology/plate-uplift-event.schema.json`

**Testing**:

- Run `task validate-schemas`
- Run `task generate-dtos`
- Create sample event JSON and validate

---

### Task 10: Create VolcanicEruption Event Schema

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create JSON schema for VolcanicEruption event payload.

**Acceptance Criteria**:

- [ ] Schema created: `project/schemas/events/geology/volcanic-eruption-event.schema.json`
- [ ] Fields: magnitude (0-8 VEI), ejectaVolume (CLU³), climateImpact (°C)
- [ ] magnitude is integer with min/max constraints
- [ ] Schema validates successfully
- [ ] DTO generated successfully

**Files to Create**:

- `project/schemas/events/geology/volcanic-eruption-event.schema.json`

**Testing**:

- Run `task validate-schemas`
- Run `task generate-dtos`

---

### Task 11: Create ErosionEpochSummary Event Schema

**Priority**: High
**Complexity**: Medium
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create JSON schema for ErosionEpochSummary event payload.

**Acceptance Criteria**:

- [ ] Schema created: `project/schemas/events/geology/erosion-epoch-summary-event.schema.json`
- [ ] Fields: duration (ticks), totalSedimentMoved, majorRiverDeltas (array), maxErosionPoint
- [ ] majorRiverDeltas: array of {regionId, growth}
- [ ] maxErosionPoint: {x, y, amount}
- [ ] Schema validates successfully
- [ ] DTO generated successfully

**Files to Create**:

- `project/schemas/events/geology/erosion-epoch-summary-event.schema.json`

**Testing**:

- Run `task validate-schemas`
- Run `task generate-dtos`

---

### Task 12: Create ExternalHeightfieldImported Event Schema

**Priority**: High
**Complexity**: Medium
**Dependencies**: None
**Estimated Effort**: Medium (3-4 hours)
**Status**: ⏳ Pending

**Description**:
Create JSON schema for ExternalHeightfieldImported event payload.

**Acceptance Criteria**:

- [ ] Schema created: `project/schemas/events/geology/external-heightfield-imported-event.schema.json`
- [ ] Fields: sourceId, sourceVersion, regionId, tileId, resolutionMeters, crs, importMode, checksum
- [ ] importMode enum: Fixed, Seeded
- [ ] checksum pattern: `^sha256:[a-f0-9]{64}$`
- [ ] Schema validates successfully
- [ ] DTO generated successfully

**Files to Create**:

- `project/schemas/events/geology/external-heightfield-imported-event.schema.json`

**Testing**:

- Run `task validate-schemas`
- Run `task generate-dtos`

---

### Task 13: Create TerrainSourceChanged Event Schema

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: Task 2
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create JSON schema for TerrainSourceChanged event payload.

**Acceptance Criteria**:

- [ ] Schema created: `project/schemas/events/geology/terrain-source-changed-event.schema.json`
- [ ] Fields: previousSource, newSource, externalSourceId (nullable), reason
- [ ] previousSource and newSource are TerrainSourceKind enums
- [ ] Schema validates successfully
- [ ] DTO generated successfully

**Files to Create**:

- `project/schemas/events/geology/terrain-source-changed-event.schema.json`

**Testing**:

- Run `task validate-schemas`
- Run `task generate-dtos`

---

### Task 14: Create IceAgeStart Event Schema

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create JSON schema for IceAgeStart event payload.

**Acceptance Criteria**:

- [ ] Schema created: `project/schemas/events/climate/ice-age-start-event.schema.json`
- [ ] Fields: name, trigger (enum), globalTempAnomaly, seaLevelDrop
- [ ] trigger enum: OrbitalEccentricity, VolcanicWinter, SolarVariation
- [ ] Schema validates successfully
- [ ] DTO generated successfully

**Files to Create**:

- `project/schemas/events/climate/ice-age-start-event.schema.json`

**Testing**:

- Run `task validate-schemas`
- Run `task generate-dtos`

---

### Task 15: Create Desertification Event Schema

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create JSON schema for Desertification event payload.

**Acceptance Criteria**:

- [ ] Schema created: `project/schemas/events/climate/desertification-event.schema.json`
- [ ] Fields: cause, previousBiome, newBiome, rainfallChange
- [ ] cause enum: RainShadowEffect, TemperatureRise, OceanCurrentShift
- [ ] previousBiome and newBiome are strings (Köppen codes)
- [ ] Schema validates successfully
- [ ] DTO generated successfully

**Files to Create**:

- `project/schemas/events/climate/desertification-event.schema.json`

**Testing**:

- Run `task validate-schemas`
- Run `task generate-dtos`

---

### Task 16: Create Hydrology Event Schemas

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Medium (3-4 hours)
**Status**: ⏳ Pending

**Description**:
Create JSON schemas for RiverCourseChange and MegaFlood events.

**Acceptance Criteria**:

- [ ] Schema created: `project/schemas/events/hydrology/river-course-change-event.schema.json`
- [ ] Fields (RiverCourseChange): oldMouthRegion, newMouthRegion, cause
- [ ] Schema created: `project/schemas/events/hydrology/mega-flood-event.schema.json`
- [ ] Fields (MegaFlood): source, peakDischarge, erosionImpact
- [ ] All schemas validate successfully
- [ ] DTOs generated successfully

**Files to Create**:

- `project/schemas/events/hydrology/river-course-change-event.schema.json`
- `project/schemas/events/hydrology/mega-flood-event.schema.json`

**Testing**:

- Run `task validate-schemas`
- Run `task generate-dtos`

---

### Task 17: Create Event Type Constants

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: Task 9-16
**Estimated Effort**: Small (1-2 hours)
**Status**: ⏳ Pending

**Description**:
Create constants for all geological, climate, and hydrological event types.

**Acceptance Criteria**:

- [ ] Class created: `GeologyEventTypes` in `SimWorld.Core.Events/Geology/`
- [ ] Constants: PlateUplift, VolcanicEruption, ErosionEpochSummary, ExternalHeightfieldImported, TerrainSourceChanged
- [ ] Class created: `ClimateEventTypes` in `SimWorld.Core.Events/Climate/`
- [ ] Constants: IceAgeStart, IceAgeEnd, Desertification, ClimateZoneShift
- [ ] Class created: `HydrologyEventTypes` in `SimWorld.Core.Events/Hydrology/`
- [ ] Constants: RiverCourseChange, MegaFlood
- [ ] XML documentation references schemas

**Files to Create**:

- `project/contracts/SimWorld.Core.Events/Geology/GeologyEventTypes.cs`
- `project/contracts/SimWorld.Core.Events/Climate/ClimateEventTypes.cs`
- `project/contracts/SimWorld.Core.Events/Hydrology/HydrologyEventTypes.cs`

**Testing**:

- Run `dotnet build`

---

## Phase 3: ArangoDB Collections and Repositories (Tasks 18-23)

### Task 18: Create ArangoDB Plates Collection

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 1
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create AQL init script for `plates` document collection.

**Acceptance Criteria**:

- [ ] AQL script created: `project/scripts/geology/init-plates.aql`
- [ ] Collection created: `plates` (document collection)
- [ ] Indexes: \_key, worldId, formedTick
- [ ] Script is idempotent (can run multiple times)
- [ ] Script tested against local ArangoDB

**Files to Create**:

- `project/scripts/geology/init-plates.aql`

**Testing**:

- Run script against local ArangoDB
- Verify collection created
- Verify indexes exist

---

### Task 19: Create ArangoDB ClimateZones Collection

**Priority**: High
**Complexity**: Simple
**Dependencies**: Task 3
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Create AQL init script for `climate_zones` document collection.

**Acceptance Criteria**:

- [ ] AQL script created: `project/scripts/climate/init-climate-zones.aql`
- [ ] Collection created: `climate_zones` (document collection)
- [ ] Indexes: \_key, regionId, lastUpdated
- [ ] Script is idempotent
- [ ] Script tested against local ArangoDB

**Files to Create**:

- `project/scripts/climate/init-climate-zones.aql`

**Testing**:

- Run script against local ArangoDB
- Verify collection and indexes

---

### Task 20: Create ArangoDB River Segments Edge Collection

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 4
**Estimated Effort**: Medium (3-4 hours)
**Status**: ⏳ Pending

**Description**:
Create AQL init script for `river_segments` edge collection and `flows_to` edge definition.

**Acceptance Criteria**:

- [ ] AQL script created: `project/scripts/hydrology/init-rivers.aql`
- [ ] Edge collection created: `river_segments`
- [ ] Edge definition: `flows_to` (from regions to regions)
- [ ] Indexes: \_key, \_from, \_to, voronoiEdgeId, riverId
- [ ] Script is idempotent
- [ ] Script tested against local ArangoDB

**Files to Create**:

- `project/scripts/hydrology/init-rivers.aql`

**Testing**:

- Run script against local ArangoDB
- Verify edge collection and definition
- Verify indexes

---

### Task 21: Implement PlateRepository

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 18
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Implement `PlateRepository` for CRUD operations on plates.

**Acceptance Criteria**:

- [ ] Class created: `PlateRepository` in `SimWorld.Storage.ArangoDB/Repositories/`
- [ ] Methods: CreateAsync, GetAsync, GetByWorldAsync, UpdateAsync, DeleteAsync
- [ ] Handle ArangoDB exceptions gracefully
- [ ] Integration tests verify all CRUD operations
- [ ] Integration tests use local ArangoDB testcontainer

**Files to Create**:

- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/PlateRepository.cs`
- `project/tests/SimWorld.Tests.Integration/Storage/PlateRepositoryTests.cs`

**Testing**:

- [ ] Test create plate
- [ ] Test get plate by ID
- [ ] Test get all plates by world
- [ ] Test update plate velocity
- [ ] Test delete plate
- Run `dotnet build && dotnet test`

---

### Task 22: Implement ClimateZoneRepository

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 19
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Implement `ClimateZoneRepository` for CRUD operations on climate zones.

**Acceptance Criteria**:

- [ ] Class created: `ClimateZoneRepository` in `SimWorld.Storage.ArangoDB/Repositories/`
- [ ] Methods: CreateAsync, GetAsync, GetByRegionAsync, UpdateAsync, DeleteAsync
- [ ] Integration tests verify all CRUD operations

**Files to Create**:

- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ClimateZoneRepository.cs`
- `project/tests/SimWorld.Tests.Integration/Storage/ClimateZoneRepositoryTests.cs`

**Testing**:

- [ ] Test create climate zone
- [ ] Test get by region
- [ ] Test update temperature/rainfall
- Run `dotnet build && dotnet test`

---

### Task 23: Implement RiverRepository

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 20
**Estimated Effort**: Large (6-8 hours)
**Status**: ⏳ Pending

**Description**:
Implement `RiverRepository` for edge CRUD and graph traversal.

**Acceptance Criteria**:

- [ ] Class created: `RiverRepository` in `SimWorld.Storage.ArangoDB/Repositories/`
- [ ] Methods: CreateSegmentAsync, GetSegmentAsync, GetRiverSystemAsync (traversal), DeleteSegmentAsync
- [ ] GetRiverSystemAsync uses AQL graph traversal from source to mouth
- [ ] Integration tests verify edge operations and traversal

**Files to Create**:

- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/RiverRepository.cs`
- `project/tests/SimWorld.Tests.Integration/Storage/RiverRepositoryTests.cs`

**Testing**:

- [ ] Test create river segment edge
- [ ] Test graph traversal (source to mouth)
- [ ] Test get all segments for river system
- Run `dotnet build && dotnet test`

---

## Phase 4: Significance Policies (Tasks 24-27)

### Task 24: Create ISignificancePolicy Interface

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Define `ISignificancePolicy` interface for event filtering.

**Acceptance Criteria**:

- [ ] Interface created in `SimWorld.Abstractions/EventSourcing/`
- [ ] Method: `bool ShouldEmit(WorldEvent candidate, IWorldStateContext ctx)`
- [ ] XML documentation complete with examples
- [ ] Interface compiles without errors

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/EventSourcing/ISignificancePolicy.cs`

**Testing**:

- Run `dotnet build`

---

### Task 25: Implement GeologySignificancePolicy

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 24
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Implement significance policy for geological events.

**Acceptance Criteria**:

- [ ] Class created: `GeologySignificancePolicy` in `SimWorld.Ecs/Policies/`
- [ ] Thresholds: PlateUplift (> 0.5 CLU), VolcanicEruption (magnitude > 5)
- [ ] Thresholds configurable via constructor
- [ ] ShouldEmit checks thresholds against candidate event payload
- [ ] Unit tests verify filtering logic

**Files to Create**:

- `project/plugins/SimWorld.Ecs/Policies/GeologySignificancePolicy.cs`
- `project/tests/SimWorld.Tests.Unit/Ecs/GeologySignificancePolicyTests.cs`

**Testing**:

- [ ] Test uplift < 0.5 CLU not emitted
- [ ] Test uplift > 0.5 CLU emitted
- [ ] Test eruption magnitude 4 not emitted
- [ ] Test eruption magnitude 6 emitted
- Run `dotnet build && dotnet test`

---

### Task 26: Implement ClimateSignificancePolicy

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 24
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Implement significance policy for climate events.

**Acceptance Criteria**:

- [ ] Class created: `ClimateSignificancePolicy` in `SimWorld.Ecs/Policies/`
- [ ] Thresholds: TempChange (> 2.0°C), RainfallChange (> 100 mm/year), BiomeShift (> 30%)
- [ ] Thresholds configurable
- [ ] Unit tests verify filtering

**Files to Create**:

- `project/plugins/SimWorld.Ecs/Policies/ClimateSignificancePolicy.cs`
- `project/tests/SimWorld.Tests.Unit/Ecs/ClimateSignificancePolicyTests.cs`

**Testing**:

- [ ] Test temp change 1.5°C not emitted
- [ ] Test temp change 3.0°C emitted
- Run `dotnet build && dotnet test`

---

### Task 27: Implement HydrologySignificancePolicy

**Priority**: Medium
**Complexity**: Simple
**Dependencies**: Task 24
**Estimated Effort**: Small (3-4 hours)
**Status**: ⏳ Pending

**Description**:
Implement significance policy for hydrological events.

**Acceptance Criteria**:

- [ ] Class created: `HydrologySignificancePolicy` in `SimWorld.Ecs/Policies/`
- [ ] Thresholds: CourseChange (> 10 CLU distance), FloodDischarge (> 1M m³/s)
- [ ] Unit tests verify filtering

**Files to Create**:

- `project/plugins/SimWorld.Ecs/Policies/HydrologySignificancePolicy.cs`
- `project/tests/SimWorld.Tests.Unit/Ecs/HydrologySignificancePolicyTests.cs`

**Testing**:

- [ ] Test course change 5 CLU not emitted
- [ ] Test course change 15 CLU emitted
- Run `dotnet build && dotnet test`

---

## Phase 5: Heightfield Simulation (Tasks 28-32)

### Task 28: Create HeightfieldSimulator

**Priority**: High
**Complexity**: Complex
**Dependencies**: None
**Estimated Effort**: Large (6-8 hours)
**Status**: ⏳ Pending

**Description**:
Implement CPU-based heightfield simulation (GPU in RFC-013).

**Acceptance Criteria**:

- [ ] Class created: `HeightfieldSimulator` in `SimWorld.Core/Geology/`
- [ ] Method: `Task<Heightfield> SimulateAsync(World world, float deltaTime)`
- [ ] Maintains heightfield as 2D float array (512x512)
- [ ] Integrates TectonicEngine and ErosionEngine
- [ ] Unit tests verify simulation updates heightfield

**Files to Create**:

- `project/plugins/SimWorld.Core/Geology/HeightfieldSimulator.cs`
- `project/tests/SimWorld.Tests.Unit/Geology/HeightfieldSimulatorTests.cs`

**Testing**:

- [ ] Test simulation updates heightfield
- [ ] Test integration with tectonic and erosion engines
- Run `dotnet build && dotnet test`

---

### Task 29: Implement TectonicEngine

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 1
**Estimated Effort**: Large (8-10 hours)
**Status**: ⏳ Pending

**Description**:
Implement tectonic plate simulation with collision detection.

**Acceptance Criteria**:

- [ ] Class created: `TectonicEngine` in `SimWorld.Core/Geology/`
- [ ] Method: `UpdatePlates(List<Plate> plates, float deltaTime)`
- [ ] Method: `DetectCollisions(List<Plate> plates)` returns collision events
- [ ] Convergent boundaries create uplift
- [ ] Divergent boundaries create rifts
- [ ] Unit tests verify plate movement and collision detection

**Files to Create**:

- `project/plugins/SimWorld.Core/Geology/TectonicEngine.cs`
- `project/tests/SimWorld.Tests.Unit/Geology/TectonicEngineTests.cs`

**Testing**:

- [ ] Test plate drift updates positions
- [ ] Test convergent collision detected
- [ ] Test divergent boundary detected
- Run `dotnet build && dotnet test`

---

### Task 30: Implement ErosionEngine

**Priority**: High
**Complexity**: Complex
**Dependencies**: None
**Estimated Effort**: Large (8-10 hours)
**Status**: ⏳ Pending

**Description**:
Implement erosion and sedimentation simulation.

**Acceptance Criteria**:

- [ ] Class created: `ErosionEngine` in `SimWorld.Core/Geology/`
- [ ] Method: `ApplyErosion(Heightfield heightfield, float deltaTime)`
- [ ] Implements hydraulic erosion (water flow)
- [ ] Implements thermal erosion (slope stability)
- [ ] Tracks sediment moved for epoch summaries
- [ ] Unit tests verify erosion logic

**Files to Create**:

- `project/plugins/SimWorld.Core/Geology/ErosionEngine.cs`
- `project/tests/SimWorld.Tests.Unit/Geology/ErosionEngineTests.cs`

**Testing**:

- [ ] Test hydraulic erosion lowers peaks
- [ ] Test sediment deposition in valleys
- [ ] Test erosion epoch accumulation
- Run `dotnet build && dotnet test`

---

### Task 31: Implement HeightfieldImporter

**Priority**: Medium
**Complexity**: Complex
**Dependencies**: None
**Estimated Effort**: Large (6-8 hours)
**Status**: ⏳ Pending

**Description**:
Implement GeoTIFF heightfield importer with checksum.

**Acceptance Criteria**:

- [ ] Class created: `HeightfieldImporter` in `SimWorld.Core/Geology/`
- [ ] Method: `Task<Heightfield> ImportGeoTiffAsync(string filePath, CanonicalScale scale)`
- [ ] Converts elevation from meters to canonical units
- [ ] Computes SHA256 checksum of raw bytes
- [ ] Supports EPSG:4326 coordinate system
- [ ] Unit tests verify import and checksum

**Files to Create**:

- `project/plugins/SimWorld.Core/Geology/HeightfieldImporter.cs`
- `project/tests/SimWorld.Tests.Unit/Geology/HeightfieldImporterTests.cs`

**Testing**:

- [ ] Test import SRTM GeoTIFF
- [ ] Test elevation conversion to canonical units
- [ ] Test checksum computation
- Run `dotnet build && dotnet test`

---

### Task 32: Implement TerrainSourceManager

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 2, 28
**Estimated Effort**: Medium (5-6 hours)
**Status**: ⏳ Pending

**Description**:
Implement terrain source manager for region-level overrides.

**Acceptance Criteria**:

- [ ] Class created: `TerrainSourceManager` in `SimWorld.Ecs/`
- [ ] Method: `GetEffectiveTerrainSource(string worldId, string regionId)` returns TerrainConfig
- [ ] Implements precedence: region-level > world-level
- [ ] Caches terrain source config per region
- [ ] Unit tests verify precedence logic

**Files to Create**:

- `project/plugins/SimWorld.Ecs/TerrainSourceManager.cs`
- `project/tests/SimWorld.Tests.Unit/Ecs/TerrainSourceManagerTests.cs`

**Testing**:

- [ ] Test world-level default used when no region override
- [ ] Test region-level override takes precedence
- Run `dotnet build && dotnet test`

---

## Phase 6: Geology ECS System (Tasks 33-35)

### Task 33: Create IGeologySystem Interface

**Priority**: High
**Complexity**: Simple
**Dependencies**: None
**Estimated Effort**: Small (2-3 hours)
**Status**: ⏳ Pending

**Description**:
Define `IGeologySystem` interface for ECS geology system.

**Acceptance Criteria**:

- [ ] Interface created in `SimWorld.Abstractions/`
- [ ] Method: `Task UpdateAsync(World world, float deltaTime)`
- [ ] XML documentation complete
- [ ] Interface compiles without errors

**Files to Create**:

- `project/contracts/SimWorld.Abstractions/IGeologySystem.cs`

**Testing**:

- Run `dotnet build`

---

### Task 34: Implement GeologySystem

**Priority**: High
**Complexity**: Very Complex
**Dependencies**: Task 25, 28, 29, 30, 32, 33
**Estimated Effort**: Very Large (10-12 hours)
**Status**: ⏳ Pending

**Description**:
Implement GeologySystem ECS system that processes heightfield and emits geological events.

**Acceptance Criteria**:

- [ ] Class created: `GeologySystem` in `SimWorld.Ecs/Systems/`
- [ ] Implements `IGeologySystem`
- [ ] UpdateAsync calls HeightfieldSimulator
- [ ] Detects plate collisions and emits PlateUplift events
- [ ] Detects volcanic eruptions and emits VolcanicEruption events
- [ ] Accumulates erosion data and emits ErosionEpochSummary every 10,000 ticks
- [ ] Filters events through GeologySignificancePolicy
- [ ] Emits events via IEventStore with hash chain
- [ ] Sets CausalEventId for volcanic eruptions (linked to plate boundaries)
- [ ] Unit tests verify event emission logic

**Files to Create**:

- `project/plugins/SimWorld.Ecs/Systems/GeologySystem.cs`
- `project/tests/SimWorld.Tests.Unit/Ecs/GeologySystemTests.cs`

**Testing**:

- [ ] Test PlateUplift event emitted on collision
- [ ] Test VolcanicEruption event emitted at divergent boundary
- [ ] Test ErosionEpochSummary emitted every 10K ticks
- [ ] Test significance policy filters small uplift events
- [ ] Test hash chain integrity
- Run `dotnet build && dotnet test`

---

### Task 35: Create GeologySystem Integration Tests

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 34
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Create integration tests for GeologySystem with full ECS context.

**Acceptance Criteria**:

- [ ] Integration test: Full update cycle (heightfield → events → hash chain)
- [ ] Integration test: Plate collision → PlateUplift event
- [ ] Integration test: 100,000 tick simulation with multiple events
- [ ] Verify all events appended to ArangoDB event store

**Files to Create**:

- `project/tests/SimWorld.Tests.Integration/Ecs/GeologySystemIntegrationTests.cs`

**Testing**:

- [ ] Test full simulation cycle
- [ ] Verify events in ArangoDB
- Run `dotnet build && dotnet test`

---

## Phase 7: Climate Simulation (Tasks 36-38)

### Task 36: Implement ClimateModelSimple

**Priority**: High
**Complexity**: Medium
**Dependencies**: None
**Estimated Effort**: Medium (5-6 hours)
**Status**: ⏳ Pending

**Description**:
Implement simplified climate model (latitude + elevation → temperature/rainfall).

**Acceptance Criteria**:

- [ ] Class created: `ClimateModelSimple` in `SimWorld.Core/Climate/`
- [ ] Method: `ComputeClimateZones(Heightfield heightfield, List<Plate> plates)` returns List<ClimateZone>
- [ ] Temperature computed from latitude (hotter at equator)
- [ ] Rainfall computed from ocean proximity
- [ ] Elevation affects temperature (lapse rate)
- [ ] Unit tests verify climate computation

**Files to Create**:

- `project/plugins/SimWorld.Core/Climate/ClimateModelSimple.cs`
- `project/tests/SimWorld.Tests.Unit/Climate/ClimateModelTests.cs`

**Testing**:

- [ ] Test equator is hotter than poles
- [ ] Test elevation reduces temperature
- [ ] Test ocean proximity increases rainfall
- Run `dotnet build && dotnet test`

---

### Task 37: Implement KoppenClassifier

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 3
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Implement Köppen climate classification logic.

**Acceptance Criteria**:

- [ ] Class created: `KoppenClassifier` in `SimWorld.Core/Climate/`
- [ ] Method: `KoppenClassification Classify(float avgTemp, float annualRainfall)`
- [ ] Implements Köppen-Geiger classification rules
- [ ] Supports all 16 climate types
- [ ] Unit tests verify classification

**Files to Create**:

- `project/plugins/SimWorld.Core/Climate/KoppenClassifier.cs`
- `project/tests/SimWorld.Tests.Unit/Climate/KoppenClassifierTests.cs`

**Testing**:

- [ ] Test Af (hot + high rainfall)
- [ ] Test BWh (hot + low rainfall)
- [ ] Test ET (cold + low precipitation)
- Run `dotnet build && dotnet test`

---

### Task 38: Implement ClimateSystem

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 26, 36, 37
**Estimated Effort**: Large (8-10 hours)
**Status**: ⏳ Pending

**Description**:
Implement ClimateSystem ECS system.

**Acceptance Criteria**:

- [ ] Class created: `ClimateSystem` in `SimWorld.Ecs/Systems/`
- [ ] Implements `IClimateSystem`
- [ ] Recomputes climate zones every 1,000 ticks
- [ ] Emits ClimateZoneShift events when thresholds exceeded
- [ ] Detects ice ages (global temp < -4.5°C) and emits IceAgeStart
- [ ] Detects desertification (rainfall drop > 500 mm/year)
- [ ] Filters events through ClimateSignificancePolicy
- [ ] Unit tests verify event emission

**Files to Create**:

- `project/plugins/SimWorld.Ecs/Systems/ClimateSystem.cs`
- `project/tests/SimWorld.Tests.Unit/Ecs/ClimateSystemTests.cs`

**Testing**:

- [ ] Test climate recomputation every 1K ticks
- [ ] Test IceAgeStart event emitted on cooling
- [ ] Test Desertification event emitted on rainfall drop
- Run `dotnet build && dotnet test`

---

## Phase 8: Hydrology Simulation (Tasks 39-41)

### Task 39: Implement RiverFlowComputer

**Priority**: High
**Complexity**: Medium
**Dependencies**: None
**Estimated Effort**: Medium (5-6 hours)
**Status**: ⏳ Pending

**Description**:
Implement river flow volume computation from heightfield gradient.

**Acceptance Criteria**:

- [ ] Class created: `RiverFlowComputer` in `SimWorld.Core/Hydrology/`
- [ ] Method: `ComputeFlow(Heightfield heightfield, Vector2 from, Vector2 to)` returns volume
- [ ] Flow volume proportional to elevation gradient
- [ ] Sediment load computed from gradient steepness
- [ ] Unit tests verify flow computation

**Files to Create**:

- `project/plugins/SimWorld.Core/Hydrology/RiverFlowComputer.cs`
- `project/tests/SimWorld.Tests.Unit/Hydrology/RiverFlowComputerTests.cs`

**Testing**:

- [ ] Test steep gradient → high flow
- [ ] Test flat gradient → low flow
- Run `dotnet build && dotnet test`

---

### Task 40: Implement RiverGraphBuilder

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 4, 39
**Estimated Effort**: Large (8-10 hours)
**Status**: ⏳ Pending

**Description**:
Implement river graph generation from heightfield and Voronoi diagram.

**Acceptance Criteria**:

- [ ] Class created: `RiverGraphBuilder` in `SimWorld.Core/Hydrology/`
- [ ] Method: `BuildRiverGraph(Heightfield heightfield, VoronoiDiagram voronoi)` returns List<RiverSegment>
- [ ] Maps river segments to Voronoi edges
- [ ] Computes flow direction from elevation gradient
- [ ] Groups segments into river systems (source to mouth)
- [ ] Unit tests verify river generation

**Files to Create**:

- `project/plugins/SimWorld.Core/Hydrology/RiverGraphBuilder.cs`
- `project/tests/SimWorld.Tests.Unit/Hydrology/RiverGraphBuilderTests.cs`

**Testing**:

- [ ] Test river flows downhill
- [ ] Test river segments grouped into systems
- Run `dotnet build && dotnet test`

---

### Task 41: Implement HydrologySystem

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 27, 39, 40
**Estimated Effort**: Large (8-10 hours)
**Status**: ⏳ Pending

**Description**:
Implement HydrologySystem ECS system.

**Acceptance Criteria**:

- [ ] Class created: `HydrologySystem` in `SimWorld.Ecs/Systems/`
- [ ] Implements `IHydrologySystem`
- [ ] Detects river course changes (avulsion) and emits RiverCourseChange events
- [ ] Detects mega-floods and emits MegaFlood events
- [ ] Filters events through HydrologySignificancePolicy
- [ ] Unit tests verify event emission

**Files to Create**:

- `project/plugins/SimWorld.Ecs/Systems/HydrologySystem.cs`
- `project/tests/SimWorld.Tests.Unit/Ecs/HydrologySystemTests.cs`

**Testing**:

- [ ] Test RiverCourseChange emitted on avulsion
- [ ] Test MegaFlood emitted on high discharge
- Run `dotnet build && dotnet test`

---

## Phase 9: Causality Integration (Tasks 42-43)

### Task 42: Implement Causality Linking

**Priority**: High
**Complexity**: Medium
**Dependencies**: Task 34, 38
**Estimated Effort**: Medium (5-6 hours)
**Status**: ⏳ Pending

**Description**:
Update GeologySystem and ClimateSystem to set CausalEventId for causality chains.

**Acceptance Criteria**:

- [ ] VolcanicEruption events set CausalEventId linking to PlateUplift (if caused by tectonics)
- [ ] Desertification events set CausalEventId linking to PlateUplift (rain shadow effect)
- [ ] IceAgeStart events set CausalEventId linking to VolcanicEruption (volcanic winter)
- [ ] Unit tests verify causality links

**Files to Modify**:

- `project/plugins/SimWorld.Ecs/Systems/GeologySystem.cs`
- `project/plugins/SimWorld.Ecs/Systems/ClimateSystem.cs`

**Testing**:

- [ ] Test VolcanicEruption → PlateUplift causality
- [ ] Test Desertification → PlateUplift causality
- [ ] Test IceAgeStart → VolcanicEruption causality
- Run `dotnet build && dotnet test`

---

### Task 43: Create CausalityTracker Service

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 42
**Estimated Effort**: Medium (5-6 hours)
**Status**: ⏳ Pending

**Description**:
Implement service to query and visualize causality chains.

**Acceptance Criteria**:

- [ ] Class created: `CausalityTracker` in `SimWorld.Core/Services/`
- [ ] Method: `GetCausalityChain(string eventId)` returns List<WorldEvent> (ancestor chain)
- [ ] Uses AQL graph traversal on CausalEventId
- [ ] Integration tests verify chain traversal

**Files to Create**:

- `project/plugins/SimWorld.Core/Services/CausalityTracker.cs`
- `project/tests/SimWorld.Tests.Integration/Causality/CausalityTrackerTests.cs`

**Testing**:

- [ ] Test traversal: SpeciesExtinction → Desertification → PlateUplift
- Run `dotnet build && dotnet test`

---

## Phase 10: Terrain Source Management (Tasks 44-45)

### Task 44: Implement External Import Event Emission

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 31
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Update HeightfieldImporter to emit ExternalHeightfieldImported event.

**Acceptance Criteria**:

- [ ] ImportGeoTiffAsync emits ExternalHeightfieldImported event
- [ ] Event payload includes sourceId, sourceVersion, checksum, CRS
- [ ] Event appended to hash chain
- [ ] Unit tests verify event emission

**Files to Modify**:

- `project/plugins/SimWorld.Core/Geology/HeightfieldImporter.cs`

**Testing**:

- [ ] Test event emitted on import
- [ ] Test checksum in event payload
- Run `dotnet build && dotnet test`

---

### Task 45: Implement Terrain Source Switching

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 32
**Estimated Effort**: Medium (4-5 hours)
**Status**: ⏳ Pending

**Description**:
Implement terrain source switching and TerrainSourceChanged event emission.

**Acceptance Criteria**:

- [ ] TerrainSourceManager emits TerrainSourceChanged event on source change
- [ ] GeologySystem checks terrain source before modifying elevation
- [ ] If terrain source is ExternalHeightfieldFixed, tectonics disabled for that region
- [ ] Integration tests verify source switching

**Files to Modify**:

- `project/plugins/SimWorld.Ecs/TerrainSourceManager.cs`
- `project/plugins/SimWorld.Ecs/Systems/GeologySystem.cs`

**Files to Create**:

- `project/tests/SimWorld.Tests.Integration/Geology/TerrainSourceSwitchingTests.cs`

**Testing**:

- [ ] Test switching from Procedural to External
- [ ] Test tectonics disabled for Fixed regions
- Run `dotnet build && dotnet test`

---

## Phase 11: Testing and Validation (Tasks 46-47)

### Task 46: Create Oracle Tests

**Priority**: High
**Complexity**: Complex
**Dependencies**: Task 34, 38, 41
**Estimated Effort**: Large (8-10 hours)
**Status**: ⏳ Pending

**Description**:
Create comprehensive oracle tests for deterministic replay and causality.

**Acceptance Criteria**:

- [ ] Oracle test: Geological event replay reconstructs heightfield
- [ ] Oracle test: Climate causality chain (IceAge → Extinction)
- [ ] Oracle test: River graph integrity after 100K ticks
- [ ] Oracle test: External heightfield checksum verification
- [ ] All oracle tests pass with 100% reproducibility

**Files to Create**:

- `project/tests/SimWorld.Tests.Oracle/Geology/GeologyReplayTests.cs`
- `project/tests/SimWorld.Tests.Oracle/Climate/ClimateCausalityTests.cs`
- `project/tests/SimWorld.Tests.Oracle/Hydrology/RiverGraphIntegrityTests.cs`
- `project/tests/SimWorld.Tests.Oracle/Geology/ExternalImportChecksumTests.cs`

**Testing**:

- Run `dotnet test --filter "Category=Oracle"`
- Verify 100% pass rate

---

### Task 47: Create Performance Benchmarks

**Priority**: Medium
**Complexity**: Medium
**Dependencies**: Task 28, 34
**Estimated Effort**: Medium (5-6 hours)
**Status**: ⏳ Pending

**Description**:
Create performance benchmarks for heightfield simulation and event emission.

**Acceptance Criteria**:

- [ ] Benchmark: Heightfield simulation 512x512 at 60 FPS
- [ ] Benchmark: Event emission overhead < 1% of simulation time
- [ ] Benchmark: 10M tick geological evolution completes in reasonable time
- [ ] All benchmarks meet performance targets

**Files to Create**:

- `project/tests/SimWorld.Tests.Benchmarks/Geology/HeightfieldSimulationBenchmark.cs`
- `project/tests/SimWorld.Tests.Benchmarks/Events/EventEmissionOverheadBenchmark.cs`

**Testing**:

- Run `dotnet run --project tests/SimWorld.Tests.Benchmarks`
- Verify performance targets met

---

## Summary

### Phase Progress

| Phase                           | Tasks | Status         | Dependencies |
| ------------------------------- | ----- | -------------- | ------------ |
| Phase 1: Data Models & Schemas  | 1-8   | ⏳ Not Started | None         |
| Phase 2: Event Schemas          | 9-17  | ⏳ Not Started | Phase 1      |
| Phase 3: ArangoDB & Repos       | 18-23 | ⏳ Not Started | Phase 1      |
| Phase 4: Significance Policies  | 24-27 | ⏳ Not Started | Phase 2      |
| Phase 5: Heightfield Simulation | 28-32 | ⏳ Not Started | Phase 1      |
| Phase 6: Geology ECS System     | 33-35 | ⏳ Not Started | Phases 4, 5  |
| Phase 7: Climate Simulation     | 36-38 | ⏳ Not Started | Phase 4      |
| Phase 8: Hydrology Simulation   | 39-41 | ⏳ Not Started | Phase 4      |
| Phase 9: Causality Integration  | 42-43 | ⏳ Not Started | Phases 6, 7  |
| Phase 10: Terrain Source Mgmt   | 44-45 | ⏳ Not Started | Phases 5, 6  |
| Phase 11: Testing & Validation  | 46-47 | ⏳ Not Started | All phases   |

### Critical Path

1. **Week 1**: Phases 1-2 (Data models, schemas) - Foundation
2. **Week 2**: Phases 3-4 (Repositories, policies) - Infrastructure
3. **Week 3**: Phase 5 (Heightfield simulation) - Core simulation
4. **Week 4**: Phase 6 (Geology ECS) - Event emission
5. **Week 5**: Phases 7-8 (Climate, Hydrology) - Additional domains
6. **Week 6**: Phases 9-10 (Causality, Terrain mgmt) - Integration
7. **Week 7-8**: Phase 11 (Testing, validation) - Quality assurance

### Next Steps

1. Begin with **Task 1**: Create Plate Data Model
2. Work sequentially through Phase 1 (Data Models and Schemas)
3. Run `dotnet build && dotnet test` after each task (automation rule)
4. Update task status in this file as tasks complete
5. Mark tasks ✅ Done when all acceptance criteria met
6. Commit implementation AND task status updates together

---

**Task List Status**: Ready for implementation
**Total Estimated Effort**: 6-8 weeks (1 developer, full-time)
