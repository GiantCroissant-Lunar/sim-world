# Implementation Plan: Traceable Geology & Climate

**Based on Spec**: `.specify/specs/traceable-geology-climate/spec.md`
**RFC Reference**: `docs/rfcs/005-traceable-geology-climate.md`
**Created**: 2025-12-03

---

## 1. Technical Approach

### 1.1 Architecture Overview

The Traceable Geology & Climate system implements three domain layers:

```
┌─────────────────────────────────────────────────────────────┐
│                    Simulation Loop (60 FPS)                  │
│  ┌────────────────────────────────────────────────────────┐ │
│  │ WebGPU Compute Shaders (RFC-013)                       │ │
│  │ - Heightfield simulation (tectonics, erosion)          │ │
│  │ - Climate zone computation                              │ │
│  │ - River flow simulation                                 │ │
│  └─────────────────┬──────────────────────────────────────┘ │
│                    │ Compute results                         │
│                    ▼                                         │
│  ┌────────────────────────────────────────────────────────┐ │
│  │ ECS Systems (Arch ECS)                                 │ │
│  │ - GeologySystem (reads heightfield, emits events)      │ │
│  │ - ClimateSystem (reads climate zones, emits events)    │ │
│  │ - HydrologySystem (reads flow data, emits events)      │ │
│  └─────────────────┬──────────────────────────────────────┘ │
│                    │ Event emission (significant changes)    │
│                    ▼                                         │
│  ┌────────────────────────────────────────────────────────┐ │
│  │ Event Store (RFC-002)                                  │ │
│  │ - Append events to hash chain                          │ │
│  │ - Maintain causality links                             │ │
│  └─────────────────┬──────────────────────────────────────┘ │
│                    │ Persist events                          │
│                    ▼                                         │
│  ┌────────────────────────────────────────────────────────┐ │
│  │ ArangoDB Storage                                       │ │
│  │ - WorldEvent collection (hash chain)                   │ │
│  │ - Plate documents, ClimateZone documents               │ │
│  │ - River edges (flows_to)                               │ │
│  └────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────┘
```

### 1.2 Key Components and Responsibilities

#### Contracts Layer (`project/contracts/`)

**SimWorld.Abstractions:**

- `Geology/Plate.cs` - Tectonic plate data model
- `Geology/TerrainConfig.cs` - Terrain source configuration
- `Geology/GeologyRegionData.cs` - Region-specific geology data
- `Climate/ClimateZone.cs` - Climate zone data model
- `Hydrology/RiverSegment.cs` - River segment data model
- `IGeologySystem.cs` - Geology ECS system interface
- `IClimateSystem.cs` - Climate ECS system interface
- `IHydrologySystem.cs` - Hydrology ECS system interface

**SimWorld.Core.Events:**

- `Geology/PlateUpliftEvent.cs` - Mountain formation event
- `Geology/VolcanicEruptionEvent.cs` - Volcanic activity event
- `Geology/ErosionEpochSummaryEvent.cs` - Erosion summary event
- `Geology/ExternalHeightfieldImportedEvent.cs` - External DEM import event
- `Geology/TerrainSourceChangedEvent.cs` - Terrain mode change event
- `Climate/IceAgeStartEvent.cs` - Ice age start event
- `Climate/DesertificationEvent.cs` - Desertification event
- `Hydrology/RiverCourseChangeEvent.cs` - River avulsion event
- `Hydrology/MegaFloodEvent.cs` - Catastrophic flood event

#### Plugin Layer (`project/plugins/`)

**SimWorld.Ecs:**

- `GeologySystem.cs` - Processes heightfield, detects geological events
- `ClimateSystem.cs` - Processes climate zones, detects climate events
- `HydrologySystem.cs` - Processes river flow, detects hydrological events
- `TerrainSourceManager.cs` - Manages terrain source per region

**SimWorld.Core:**

- `Geology/HeightfieldSimulator.cs` - CPU-side heightfield management
- `Geology/TectonicEngine.cs` - Plate movement and collision detection
- `Geology/ErosionEngine.cs` - Erosion and sedimentation computation
- `Climate/ClimateModelSimple.cs` - Simplified climate computation (Phase 1)
- `Hydrology/RiverFlowComputer.cs` - River volume and flow calculation

**SimWorld.Storage.ArangoDB:**

- `Repositories/PlateRepository.cs` - CRUD for plates
- `Repositories/ClimateZoneRepository.cs` - CRUD for climate zones
- `Repositories/RiverRepository.cs` - CRUD for river segments (edges)
- `TerrainSourceRepository.cs` - Retrieve terrain source config

### 1.3 Technology Choices

| Technology                   | Purpose                   | Rationale                                               |
| ---------------------------- | ------------------------- | ------------------------------------------------------- |
| **WebGPU Compute** (RFC-013) | Heightfield simulation    | GPU acceleration for high-resolution terrain (512x512+) |
| **Arch ECS**                 | Domain logic organization | Separation of data (components) and behavior (systems)  |
| **ArangoDB Edges**           | River graph modeling      | Native support for `flows_to` river flow direction      |
| **Microsoft.RulesEngine**    | Significance policies     | Configurable thresholds for event emission              |
| **SHA256**                   | Event hashing             | Hash chain integrity for geological events              |
| **System.Text.Json**         | Event serialization       | Standard .NET JSON library                              |
| **QuickType**                | DTO generation            | Schema-first development workflow                       |

### 1.4 Simulation vs. History Trade-Off

**Problem**: GPU simulation runs at 60 FPS (millions of ticks), but we can't emit millions of events.

**Solution**: Event batching and significance policies

```
┌─────────────────────────────────────────────────────────────┐
│ Simulation Tick: 1,000,000 to 1,010,000 (10,000 ticks)     │
│                                                              │
│ GPU Heightfield Updates: 10,000 frames                      │
│ - Plate drift: 500 meters                                   │
│ - Erosion: 2mm average                                      │
│ - Total data: 512x512 x 10,000 = 2.6 billion values        │
│                                                              │
│ ECS System Analysis (end of epoch):                         │
│ - Detect: Himalaya region uplift = 50 meters (significant!) │
│ - Emit: PlateUplift event (1 event for 10,000 ticks)       │
│                                                              │
│ Hash Chain: 1 event appended                                │
│ Storage: ~1 KB event vs. 10 GB heightfield history          │
└─────────────────────────────────────────────────────────────┘
```

**Significance Policies** (configurable):

- **Temperature change**: > 2.0°C → emit ClimateZoneShift
- **Rainfall change**: > 100 mm/year → emit ClimateZoneShift
- **Uplift amount**: > 0.5 CLU → emit PlateUplift
- **Eruption magnitude**: > 5 → emit VolcanicEruption
- **River avulsion**: > 10 CLU course change → emit RiverCourseChange

---

## 2. Implementation Steps

### Phase 1: Data Models and Schemas (Simple)

**Goal**: Define all data structures and JSON schemas

**Tasks**:

1. Create `Plate` record in `SimWorld.Abstractions/Geology/`
2. Create `TerrainConfig` record with `TerrainSourceKind` enum
3. Create `ClimateZone` record in `SimWorld.Abstractions/Climate/`
4. Create `RiverSegment` record in `SimWorld.Abstractions/Hydrology/`
5. Create `GeologyRegionData` record (links to RFC-008 regions)
6. Create JSON schemas for all models
7. Validate schemas with `task validate-schemas`
8. Generate DTOs with `task generate-dtos`

**Dependencies**: None

**Deliverables**:

- `project/contracts/SimWorld.Abstractions/Geology/Plate.cs`
- `project/contracts/SimWorld.Abstractions/Geology/TerrainConfig.cs`
- `project/contracts/SimWorld.Abstractions/Climate/ClimateZone.cs`
- `project/contracts/SimWorld.Abstractions/Hydrology/RiverSegment.cs`
- `project/schemas/geology/plate.schema.json`
- `project/schemas/geology/terrain-config.schema.json`
- `project/schemas/climate/climate-zone.schema.json`
- `project/schemas/hydrology/river-segment.schema.json`

### Phase 2: Event Schemas (Simple)

**Goal**: Define all geological, climate, and hydrological event schemas

**Tasks**:

1. Create `plate-uplift-event.schema.json`
2. Create `volcanic-eruption-event.schema.json`
3. Create `erosion-epoch-summary-event.schema.json`
4. Create `external-heightfield-imported-event.schema.json`
5. Create `terrain-source-changed-event.schema.json`
6. Create `ice-age-start-event.schema.json`
7. Create `desertification-event.schema.json`
8. Create `river-course-change-event.schema.json`
9. Create `mega-flood-event.schema.json`
10. Validate all schemas
11. Generate event payload DTOs

**Dependencies**: Phase 1

**Deliverables**:

- `project/schemas/events/geology/*.schema.json` (5 schemas)
- `project/schemas/events/climate/*.schema.json` (2 schemas)
- `project/schemas/events/hydrology/*.schema.json` (2 schemas)
- Generated DTOs in `SimWorld.Abstractions/Generated/`

### Phase 3: ArangoDB Collections and Repositories (Medium)

**Goal**: Create database collections and repositories

**Tasks**:

1. Create AQL init script for `plates` collection
2. Create AQL init script for `climate_zones` collection
3. Create AQL init script for `river_segments` edge collection
4. Create AQL init script for `flows_to` edge definition
5. Implement `PlateRepository` (CRUD operations)
6. Implement `ClimateZoneRepository` (CRUD operations)
7. Implement `RiverRepository` (edge CRUD, graph traversal)
8. Implement `TerrainSourceRepository` (retrieve config per region)
9. Write integration tests for all repositories

**Dependencies**: Phase 1

**Deliverables**:

- `project/scripts/geology/init-plates.aql`
- `project/scripts/climate/init-climate-zones.aql`
- `project/scripts/hydrology/init-rivers.aql`
- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/PlateRepository.cs`
- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/ClimateZoneRepository.cs`
- `project/plugins/SimWorld.Storage.ArangoDB/Repositories/RiverRepository.cs`
- `project/tests/SimWorld.Tests.Integration/Storage/PlateRepositoryTests.cs`

### Phase 4: Significance Policies (Medium)

**Goal**: Implement configurable significance policies for event emission

**Tasks**:

1. Create `ISignificancePolicy` interface
2. Implement `GeologySignificancePolicy` (uplift, eruption thresholds)
3. Implement `ClimateSignificancePolicy` (temperature, rainfall thresholds)
4. Implement `HydrologySignificancePolicy` (course change, flood thresholds)
5. Create `SignificancePolicyLoader` (load from JSON config)
6. Create JSON schema for policy configuration
7. Write unit tests for each policy

**Dependencies**: Phase 2

**Deliverables**:

- `project/contracts/SimWorld.Abstractions/EventSourcing/ISignificancePolicy.cs`
- `project/plugins/SimWorld.Ecs/Policies/GeologySignificancePolicy.cs`
- `project/plugins/SimWorld.Ecs/Policies/ClimateSignificancePolicy.cs`
- `project/plugins/SimWorld.Ecs/Policies/HydrologySignificancePolicy.cs`
- `project/schemas/policies/significance-policy.schema.json`

### Phase 5: Heightfield Simulation (Complex)

**Goal**: Implement CPU-side heightfield simulation (GPU in RFC-013)

**Tasks**:

1. Create `HeightfieldSimulator` class
2. Implement `TectonicEngine` (plate movement, collision detection)
3. Implement `ErosionEngine` (erosion and sedimentation)
4. Implement `HeightfieldImporter` (load GeoTIFF external data)
5. Implement `TerrainSourceManager` (switch terrain modes per region)
6. Create heightfield storage format (binary grid)
7. Write unit tests for each engine
8. Write integration test for full simulation cycle

**Dependencies**: Phase 1

**Deliverables**:

- `project/plugins/SimWorld.Core/Geology/HeightfieldSimulator.cs`
- `project/plugins/SimWorld.Core/Geology/TectonicEngine.cs`
- `project/plugins/SimWorld.Core/Geology/ErosionEngine.cs`
- `project/plugins/SimWorld.Core/Geology/HeightfieldImporter.cs`
- `project/plugins/SimWorld.Ecs/TerrainSourceManager.cs`
- `project/tests/SimWorld.Tests.Unit/Geology/TectonicEngineTests.cs`

### Phase 6: Geology ECS System (Complex)

**Goal**: Implement GeologySystem that processes heightfield and emits events

**Tasks**:

1. Create `GeologySystem` ECS system class
2. Implement `Update()` method (called every simulation tick)
3. Implement plate collision detection
4. Implement volcanic hotspot detection
5. Implement erosion epoch summary accumulation
6. Integrate with `ISignificancePolicy` to filter events
7. Emit geological events via `IEventStore`
8. Link events to hash chain with `PreviousHash`
9. Write unit tests for event emission logic
10. Write integration test with full ECS context

**Dependencies**: Phase 4, Phase 5

**Deliverables**:

- `project/plugins/SimWorld.Ecs/Systems/GeologySystem.cs`
- `project/tests/SimWorld.Tests.Unit/Ecs/GeologySystemTests.cs`
- `project/tests/SimWorld.Tests.Integration/Ecs/GeologySystemIntegrationTests.cs`

### Phase 7: Climate Simulation (Medium)

**Goal**: Implement simplified climate model and ClimateSystem

**Tasks**:

1. Create `ClimateModelSimple` (latitude + elevation → temp/rainfall)
2. Implement Köppen classification logic
3. Create `ClimateSystem` ECS system
4. Implement climate zone recomputation (every N ticks)
5. Implement ice age detection (global temperature thresholds)
6. Implement desertification detection (rainfall thresholds)
7. Integrate with `ClimateSignificancePolicy`
8. Emit climate events via `IEventStore`
9. Write unit tests for climate model
10. Write integration tests for ClimateSystem

**Dependencies**: Phase 4, Phase 6

**Deliverables**:

- `project/plugins/SimWorld.Core/Climate/ClimateModelSimple.cs`
- `project/plugins/SimWorld.Core/Climate/KoppenClassifier.cs`
- `project/plugins/SimWorld.Ecs/Systems/ClimateSystem.cs`
- `project/tests/SimWorld.Tests.Unit/Climate/ClimateModelTests.cs`

### Phase 8: Hydrology Simulation (Complex)

**Goal**: Implement river flow simulation and HydrologySystem

**Tasks**:

1. Create `RiverFlowComputer` (compute volume from heightfield gradient)
2. Implement `RiverGraphBuilder` (generate river segments from heightfield)
3. Create `HydrologySystem` ECS system
4. Implement river avulsion detection (course change)
5. Implement mega-flood detection (glacial dam burst, extreme discharge)
6. Integrate with `HydrologySignificancePolicy`
7. Emit hydrological events via `IEventStore`
8. Link river segments to Voronoi edges (RFC-008 integration)
9. Write unit tests for flow computation
10. Write integration tests for HydrologySystem

**Dependencies**: Phase 4, Phase 5, RFC-008 (Voronoi spatial model)

**Deliverables**:

- `project/plugins/SimWorld.Core/Hydrology/RiverFlowComputer.cs`
- `project/plugins/SimWorld.Core/Hydrology/RiverGraphBuilder.cs`
- `project/plugins/SimWorld.Ecs/Systems/HydrologySystem.cs`
- `project/tests/SimWorld.Tests.Unit/Hydrology/RiverFlowTests.cs`

### Phase 9: Causality Integration (Medium)

**Goal**: Link geological/climate events to species/culture responses

**Tasks**:

1. Update `ClimateSystem` to set `CausalEventId` on climate events
2. Update `GeologySystem` to set `CausalEventId` on geological events
3. Create `CausalityTracker` service to query causality chains
4. Implement graph traversal for causality (ArangoDB AQL)
5. Write integration test: IceAgeStart → SpeciesExtinction (with causality)
6. Write integration test: PlateUplift → LanguageSplit (with causality)
7. Update event schemas to document causality patterns

**Dependencies**: Phase 6, Phase 7, Phase 8

**Deliverables**:

- `project/plugins/SimWorld.Core/Services/CausalityTracker.cs`
- `project/tests/SimWorld.Tests.Integration/Causality/GeologyToCultureTests.cs`

### Phase 10: Terrain Source Management (Medium)

**Goal**: Implement terrain source switching and external data import

**Tasks**:

1. Implement `ExternalHeightfieldImported` event emission
2. Implement `TerrainSourceChanged` event emission
3. Create `HeightfieldImporter` for GeoTIFF loading
4. Implement checksum computation (SHA256) for heightfield data
5. Implement world-level and region-level terrain source configuration
6. Update `GeologySystem` to check terrain source before modifying elevation
7. Write unit tests for terrain source precedence
8. Write integration test for external import workflow

**Dependencies**: Phase 5, Phase 6

**Deliverables**:

- `project/plugins/SimWorld.Core/Geology/HeightfieldImporter.cs`
- `project/plugins/SimWorld.Ecs/TerrainSourceManager.cs`
- `project/tests/SimWorld.Tests.Integration/Geology/ExternalImportTests.cs`

### Phase 11: Testing and Validation (Medium)

**Goal**: Create comprehensive test coverage and oracle tests

**Tasks**:

1. Create oracle test for geological event replay
2. Create oracle test for climate causality chains
3. Create oracle test for river graph integrity
4. Create oracle test for heightfield import checksums
5. Write performance benchmark for heightfield simulation
6. Write performance benchmark for event emission overhead
7. Create end-to-end test: full geological evolution (10M ticks)
8. Validate hash chain integrity after geological events

**Dependencies**: Phase 9, Phase 10

**Deliverables**:

- `project/tests/SimWorld.Tests.Oracle/Geology/GeologyReplayTests.cs`
- `project/tests/SimWorld.Tests.Oracle/Climate/ClimateCausalityTests.cs`
- `project/tests/SimWorld.Tests.Benchmarks/GeologyBenchmarks.cs`
- `project/tests/SimWorld.Tests.Integration/EndToEnd/GeologicalEvolutionTests.cs`

---

## 3. Data Models

### 3.1 Geology Domain

#### Plate Entity

```csharp
namespace SimWorld.Abstractions.Geology;

/// <summary>
/// Tectonic plate entity.
/// Stored in ArangoDB 'plates' collection.
/// </summary>
public record Plate
{
    /// <summary>Unique plate identifier (e.g., "plate_india")</summary>
    public required string Id { get; init; }

    /// <summary>World this plate belongs to</summary>
    public required string WorldId { get; init; }

    /// <summary>Plate center position (canonical units)</summary>
    public required Vector2 Center { get; init; }

    /// <summary>Drift velocity (CLU/tick)</summary>
    public required Vector2 Velocity { get; init; }

    /// <summary>Plate density (oceanic ~3.0, continental ~2.7 g/cm³)</summary>
    public required float Density { get; init; }

    /// <summary>Base elevation of plate (canonical length)</summary>
    public required CanonicalLength ElevationBase { get; init; }

    /// <summary>Tick when plate formed</summary>
    public required CanonicalTick FormedTick { get; init; }

    /// <summary>Boundary segment IDs (references to plate boundaries)</summary>
    public required List<string> BoundaryIds { get; init; }
}
```

#### TerrainConfig Model

```csharp
namespace SimWorld.Abstractions.Geology;

/// <summary>
/// Terrain heightfield source configuration.
/// Maps to WorldMetadata.terrainConfig in JSON schema (RFC-015 §4.1).
/// </summary>
public record TerrainConfig
{
    /// <summary>Source type for terrain heightfield</summary>
    public required TerrainSourceKind TerrainSource { get; init; }

    /// <summary>
    /// Logical identifier for external dataset (e.g., "SRTM-1arcsec", "PaleoDEM-100Ma").
    /// Required when TerrainSource is ExternalHeightfieldFixed or ExternalHeightfieldSeeded.
    /// </summary>
    public string? ExternalSourceId { get; init; }

    /// <summary>
    /// Semantic version or timestamp of the external dataset.
    /// Required when TerrainSource is ExternalHeightfieldFixed or ExternalHeightfieldSeeded.
    /// </summary>
    public string? ExternalSourceVersion { get; init; }

    /// <summary>
    /// Keyframe timeline for ExternalKeyframed mode (see RFC-015).
    /// </summary>
    public List<TerrainKeyframe>? Keyframes { get; init; }

    /// <summary>
    /// How to handle simulation beyond the last keyframe.
    /// Only applies when TerrainSource is ExternalKeyframed.
    /// </summary>
    public TerrainExtrapolationMode ExtrapolationMode { get; init; } = TerrainExtrapolationMode.HoldLastKeyframe;
}

/// <summary>Terrain source kinds</summary>
public enum TerrainSourceKind
{
    ProceduralTectonics,
    ExternalHeightfieldFixed,
    ExternalHeightfieldSeeded,
    ExternalKeyframed
}

/// <summary>Extrapolation behavior for keyframed terrain</summary>
public enum TerrainExtrapolationMode
{
    HoldLastKeyframe,
    FreeTectonics
}
```

#### GeologyRegionData Model

```csharp
namespace SimWorld.Abstractions.Geology;

/// <summary>
/// Geology-specific data for a region.
/// Links to Region from RFC-008 via RegionId.
/// </summary>
public record GeologyRegionData
{
    /// <summary>References RFC-008 Region</summary>
    public required string RegionId { get; init; }

    /// <summary>
    /// Voronoi cell IDs that compose this region.
    /// When a region splits, cells are reassigned.
    /// </summary>
    public required List<int> VoronoiCellIds { get; init; }

    /// <summary>Version tick - when this mapping was last updated</summary>
    public required CanonicalTick VersionTick { get; init; }

    /// <summary>
    /// Optional region-specific terrain source override.
    /// If null, uses world-level default.
    /// </summary>
    public TerrainConfig? TerrainSourceOverride { get; init; }
}
```

### 3.2 Climate Domain

#### ClimateZone Entity

```csharp
namespace SimWorld.Abstractions.Climate;

/// <summary>
/// Climate zone for a region.
/// Stored in ArangoDB 'climate_zones' collection.
/// </summary>
public record ClimateZone
{
    /// <summary>Unique climate zone ID</summary>
    public required string Id { get; init; }

    /// <summary>Region this climate zone belongs to</summary>
    public required string RegionId { get; init; }

    /// <summary>Köppen climate classification (e.g., Af, BWh, Cfb)</summary>
    public required KoppenClassification Type { get; init; }

    /// <summary>Average annual temperature (°C)</summary>
    public required float AvgTemp { get; init; }

    /// <summary>Annual rainfall (mm/year)</summary>
    public required float AnnualRainfall { get; init; }

    /// <summary>Tick when climate zone was last updated</summary>
    public required CanonicalTick LastUpdated { get; init; }
}

/// <summary>Köppen climate classification types</summary>
public enum KoppenClassification
{
    Af,  // Tropical rainforest
    Am,  // Tropical monsoon
    Aw,  // Tropical savanna
    BWh, // Hot desert
    BWk, // Cold desert
    BSh, // Hot semi-arid
    BSk, // Cold semi-arid
    Csa, // Mediterranean hot summer
    Csb, // Mediterranean warm summer
    Cfa, // Humid subtropical
    Cfb, // Oceanic
    Dfa, // Hot summer continental
    Dfb, // Warm summer continental
    Dfc, // Subarctic
    ET,  // Tundra
    EF   // Ice cap
}
```

### 3.3 Hydrology Domain

#### RiverSegment Entity

```csharp
namespace SimWorld.Abstractions.Hydrology;

/// <summary>
/// A river segment is an edge between two Voronoi cells.
/// Stored in ArangoDB 'river_segments' edge collection.
/// </summary>
public record RiverSegment
{
    /// <summary>Unique river segment ID</summary>
    public required string Id { get; init; }

    /// <summary>Source Voronoi cell/region (upstream)</summary>
    public required string SourceRegionId { get; init; }

    /// <summary>Target Voronoi cell/region (downstream)</summary>
    public required string TargetRegionId { get; init; }

    /// <summary>Voronoi edge ID this river segment follows</summary>
    public required int VoronoiEdgeId { get; init; }

    /// <summary>Water volume (m³/s)</summary>
    public required float Volume { get; init; }

    /// <summary>Sediment load (kg/m³)</summary>
    public required float SedimentLoad { get; init; }

    /// <summary>Parent river system ID</summary>
    public required string RiverId { get; init; }
}
```

### 3.4 Event Payloads

#### PlateUplift Event

```json
{
  "$schema": "https://sim-world.local/schemas/events/geology/plate-uplift.v1.schema.json",
  "type": "object",
  "properties": {
    "plateA": { "type": "string", "description": "First plate ID" },
    "plateB": { "type": "string", "description": "Second plate ID" },
    "collisionType": {
      "type": "string",
      "enum": ["Convergent", "Divergent", "Transform"],
      "description": "Type of plate boundary interaction"
    },
    "upliftAmount": {
      "type": "number",
      "description": "Elevation gain in canonical units (CLU)"
    },
    "affectedArea": {
      "type": "number",
      "description": "Affected area in canonical square units (CLU²)"
    }
  },
  "required": [
    "plateA",
    "plateB",
    "collisionType",
    "upliftAmount",
    "affectedArea"
  ]
}
```

#### VolcanicEruption Event

```json
{
  "$schema": "https://sim-world.local/schemas/events/geology/volcanic-eruption.v1.schema.json",
  "type": "object",
  "properties": {
    "magnitude": {
      "type": "integer",
      "minimum": 0,
      "maximum": 8,
      "description": "Volcanic Explosivity Index (VEI)"
    },
    "ejectaVolume": {
      "type": "number",
      "description": "Volume of ejecta in cubic canonical units (CLU³)"
    },
    "climateImpact": {
      "type": "number",
      "description": "Global temperature change in °C (negative = cooling)"
    }
  },
  "required": ["magnitude", "ejectaVolume", "climateImpact"]
}
```

#### ExternalHeightfieldImported Event

```json
{
  "$schema": "https://sim-world.local/schemas/events/geology/external-heightfield-imported.v1.schema.json",
  "type": "object",
  "properties": {
    "sourceId": {
      "type": "string",
      "description": "External dataset ID (e.g., 'SRTM-1arcsec')"
    },
    "sourceVersion": {
      "type": "string",
      "description": "Version or timestamp of dataset"
    },
    "regionId": {
      "type": "string",
      "description": "Region this import applies to"
    },
    "tileId": {
      "type": "string",
      "description": "Optional tile identifier within dataset"
    },
    "resolutionMeters": {
      "type": "number",
      "description": "Nominal cell size in meters"
    },
    "crs": {
      "type": "string",
      "description": "Coordinate reference system (e.g., 'EPSG:4326')"
    },
    "importMode": {
      "type": "string",
      "enum": ["Fixed", "Seeded"],
      "description": "Import mode: Fixed (no tectonics) or Seeded (initial condition)"
    },
    "checksum": {
      "type": "string",
      "pattern": "^sha256:[a-f0-9]{64}$",
      "description": "SHA256 hash of raw heightfield bytes"
    }
  },
  "required": [
    "sourceId",
    "sourceVersion",
    "regionId",
    "resolutionMeters",
    "crs",
    "importMode",
    "checksum"
  ]
}
```

#### IceAgeStart Event

```json
{
  "$schema": "https://sim-world.local/schemas/events/climate/ice-age-start.v1.schema.json",
  "type": "object",
  "properties": {
    "name": {
      "type": "string",
      "description": "Name of ice age (e.g., 'The Long Winter')"
    },
    "trigger": {
      "type": "string",
      "enum": ["OrbitalEccentricity", "VolcanicWinter", "SolarVariation"],
      "description": "What triggered the ice age"
    },
    "globalTempAnomaly": {
      "type": "number",
      "description": "Global temperature change in °C (negative)"
    },
    "seaLevelDrop": {
      "type": "number",
      "description": "Sea level drop in meters"
    }
  },
  "required": ["name", "trigger", "globalTempAnomaly", "seaLevelDrop"]
}
```

---

## 4. Integration Points

### 4.1 Integration with RFC-002 (Event Sourcing)

**Event Emission Pattern:**

```csharp
// In GeologySystem.Update()
public async Task Update(World world, float deltaTime)
{
    // 1. Process heightfield (GPU or CPU simulation)
    var heightfield = await _heightfieldSimulator.SimulateAsync(world, deltaTime);

    // 2. Detect significant changes
    var upliftEvents = DetectPlateUplift(heightfield, world.CurrentTick);

    // 3. Filter through significance policy
    var significantEvents = upliftEvents
        .Where(e => _significancePolicy.ShouldEmit(e, world))
        .ToList();

    // 4. Emit events to event store
    foreach (var evt in significantEvents)
    {
        var worldEvent = new WorldEvent
        {
            Tick = world.CurrentTick,
            EventType = "PlateUplift",
            DomainLayer = "Geology",
            EntityType = "Region",
            EntityId = evt.RegionId,
            Payload = JsonSerializer.SerializeToElement(evt),
            CausalEventId = evt.CauseEventId, // Link to volcanic eruption, etc.
            PreviousHash = await _eventStore.GetLatestHashAsync(world.Id),
            Hash = null // Computed by event store
        };

        await _eventStore.AppendEventAsync(worldEvent);
    }
}
```

### 4.2 Integration with RFC-004 (Canonical Time & Space)

**Canonical Units Usage:**

```csharp
// Plate model uses canonical units
public record Plate
{
    public required CanonicalLength ElevationBase { get; init; } // CLU, not meters
    public required Vector2 Velocity { get; init; }             // CLU/tick
}

// Event payload uses canonical units
public record PlateUpliftEvent
{
    public required double UpliftAmount { get; init; } // In CLU, converted to meters for display
}

// Display conversion (in UI layer)
var upliftMeters = upliftAmount.ToMeters(world.CanonicalScale);
Console.WriteLine($"Mountain uplift: {upliftMeters:F1} meters");
```

**Canonical Time for Events:**

```csharp
// ClimateSystem recomputes every 1000 ticks
public async Task Update(World world, float deltaTime)
{
    if (world.CurrentTick.Value % 1000 == 0)
    {
        // Recompute climate zones
        var zones = await _climateModel.ComputeZonesAsync(world);

        // Emit ClimateZoneShift events if significant
        await EmitClimateEventsAsync(zones, world.CurrentTick);
    }
}
```

### 4.3 Integration with RFC-008 (Spatial Model & Voronoi)

**River Segment Mapping to Voronoi Edges:**

```csharp
// RiverGraphBuilder generates river segments from heightfield
public async Task<List<RiverSegment>> BuildRiverGraphAsync(
    Heightfield heightfield,
    VoronoiDiagram voronoi,
    string worldId)
{
    var segments = new List<RiverSegment>();

    foreach (var edge in voronoi.Edges)
    {
        // Compute flow from elevation gradient
        var gradient = ComputeGradient(heightfield, edge);
        if (gradient > MinFlowGradient)
        {
            var segment = new RiverSegment
            {
                Id = $"river_segment_{edge.Id}",
                SourceRegionId = edge.Cell1.RegionId,
                TargetRegionId = edge.Cell2.RegionId,
                VoronoiEdgeId = edge.Id, // Links to Voronoi spatial model
                Volume = ComputeVolume(gradient, heightfield),
                SedimentLoad = ComputeSediment(gradient),
                RiverId = "river_" + AssignRiverSystem(edge, voronoi)
            };
            segments.Add(segment);
        }
    }

    return segments;
}
```

**Region Boundary Evolution:**

```csharp
// GeologyRegionData tracks Voronoi cells per region
public record GeologyRegionData
{
    public required List<int> VoronoiCellIds { get; init; } // From RFC-008
}

// When continent rifts, reassign Voronoi cells
public async Task SplitRegionAsync(string regionId, CanonicalTick tick)
{
    var regionData = await _geologyRepository.GetRegionDataAsync(regionId);
    var cells = regionData.VoronoiCellIds;

    // Split cells into two new regions
    var (cellsA, cellsB) = PartitionCells(cells);

    var newRegionA = new GeologyRegionData
    {
        RegionId = $"{regionId}_laurasia",
        VoronoiCellIds = cellsA,
        VersionTick = tick
    };

    var newRegionB = new GeologyRegionData
    {
        RegionId = $"{regionId}_gondwana",
        VoronoiCellIds = cellsB,
        VersionTick = tick
    };

    // Emit RegionSplit event
    await EmitRegionSplitEventAsync(regionId, newRegionA, newRegionB, tick);
}
```

### 4.4 Integration with RFC-013 (WebGPU Compute Pipeline)

**GPU-Accelerated Heightfield Simulation:**

```csharp
// HeightfieldSimulator delegates to WebGPU compute shader
public class HeightfieldSimulator
{
    private readonly IWebGpuComputePipeline _gpuPipeline;

    public async Task<Heightfield> SimulateAsync(World world, float deltaTime)
    {
        // Upload current heightfield to GPU buffer
        var gpuBuffer = await _gpuPipeline.UploadHeightfieldAsync(world.Heightfield);

        // Run tectonic compute shader
        await _gpuPipeline.RunShaderAsync("tectonics.wgsl", gpuBuffer, world.Plates);

        // Run erosion compute shader
        await _gpuPipeline.RunShaderAsync("erosion.wgsl", gpuBuffer);

        // Download result from GPU
        var updatedHeightfield = await _gpuPipeline.DownloadHeightfieldAsync(gpuBuffer);

        return updatedHeightfield;
    }
}
```

### 4.5 Integration with Species & Culture Systems

**Causality Flow:**

```
GeologySystem: PlateUplift (tick 1,500,000)
       ↓ (CausalEventId)
ClimateSystem: RainShadowDesertification (tick 1,500,100)
       ↓ (CausalEventId)
SpeciesSystem: SpeciesExtinction (tick 1,500,200)
       ↓ (CausalEventId)
CultureSystem: CulturalMigration (tick 1,500,300)
```

**Example: Climate Event Triggers Species Response:**

```csharp
// ClimateSystem emits Desertification event
await _eventStore.AppendEventAsync(new WorldEvent
{
    EventType = "Desertification",
    Tick = currentTick,
    CausalEventId = plateUpliftEventId, // Links to mountain formation
    Payload = new DesertificationEvent { ... }
});

// SpeciesSystem listens to climate events
public async Task OnClimateEventAsync(WorldEvent climateEvent)
{
    if (climateEvent.EventType == "Desertification")
    {
        var affectedSpecies = await FindSpeciesInRegionAsync(climateEvent.EntityId);

        foreach (var species in affectedSpecies)
        {
            await _eventStore.AppendEventAsync(new WorldEvent
            {
                EventType = "SpeciesExtinction",
                Tick = climateEvent.Tick + 100, // Later tick
                CausalEventId = climateEvent.Id, // Links to desertification
                Payload = new SpeciesExtinctionEvent
                {
                    SpeciesId = species.Id,
                    Cause = "HabitatLoss"
                }
            });
        }
    }
}
```

---

## 5. Testing Strategy

### 5.1 Unit Tests

**Geology Domain:**

- `TectonicEngineTests` - Plate collision detection
- `ErosionEngineTests` - Erosion computation accuracy
- `HeightfieldImporterTests` - GeoTIFF loading and conversion
- `GeologySignificancePolicyTests` - Event filtering thresholds

**Climate Domain:**

- `ClimateModelTests` - Temperature/rainfall computation
- `KoppenClassifierTests` - Climate classification logic
- `ClimateSignificancePolicyTests` - Event filtering

**Hydrology Domain:**

- `RiverFlowComputerTests` - Flow volume calculation
- `RiverGraphBuilderTests` - River segment generation

### 5.2 Integration Tests

**Repository Tests:**

- `PlateRepositoryTests` - CRUD operations against ArangoDB
- `ClimateZoneRepositoryTests` - CRUD operations
- `RiverRepositoryTests` - Edge CRUD and graph traversal

**ECS System Tests:**

- `GeologySystemIntegrationTests` - Full GeologySystem update cycle
- `ClimateSystemIntegrationTests` - Full ClimateSystem update cycle
- `HydrologySystemIntegrationTests` - Full HydrologySystem update cycle

**Event Emission Tests:**

- `GeologicalEventEmissionTests` - Verify events appended to hash chain
- `ClimateEventEmissionTests` - Verify climate events
- `CausalityIntegrationTests` - Verify causality links

### 5.3 Oracle Tests

**Geological Event Replay:**

```csharp
[Fact]
public async Task GeologyReplay_RecreatesHeightfield()
{
    // 1. Run simulation for 1M ticks, emit geological events
    var world = await RunGeologySimulationAsync(ticks: 1_000_000);
    var events = await _eventStore.GetEventsAsync(world.Id);

    // 2. Clear heightfield
    world.Heightfield = new Heightfield(512, 512);

    // 3. Replay events
    foreach (var evt in events)
    {
        await _replayEngine.ApplyEventAsync(world, evt);
    }

    // 4. Verify heightfield matches original
    Assert.Equal(originalHeightfield, world.Heightfield);
}
```

**Climate Causality Chain:**

```csharp
[Fact]
public async Task IceAge_TriggersSpeciesExtinction_WithCausality()
{
    // 1. Emit IceAgeStart event
    var iceAgeEvent = await EmitIceAgeStartAsync(tick: 3_500_000);

    // 2. Run species system
    await _speciesSystem.UpdateAsync(world);

    // 3. Verify SpeciesExtinction event emitted
    var extinctionEvents = await _eventStore.GetEventsByTypeAsync("SpeciesExtinction");
    Assert.NotEmpty(extinctionEvents);

    // 4. Verify causality link
    var extinction = extinctionEvents.First();
    Assert.Equal(iceAgeEvent.Id, extinction.CausalEventId);
}
```

**Heightfield Import Checksum:**

```csharp
[Fact]
public async Task ExternalImport_ChecksumVerification()
{
    // 1. Load GeoTIFF file
    var geotiff = await File.ReadAllBytesAsync("test-data/SRTM_N45E010.tif");

    // 2. Compute expected checksum
    var expectedChecksum = "sha256:" + SHA256.HashData(geotiff).ToHexString();

    // 3. Import heightfield
    var importEvent = await _heightfieldImporter.ImportAsync(geotiff, worldId);

    // 4. Verify checksum in event
    Assert.Equal(expectedChecksum, importEvent.Payload.Checksum);
}
```

### 5.4 Performance Benchmarks

**Heightfield Simulation:**

```csharp
[Benchmark]
public async Task HeightfieldSimulation_512x512_60FPS()
{
    var heightfield = new Heightfield(512, 512);
    var stopwatch = Stopwatch.StartNew();

    for (int i = 0; i < 60; i++) // Simulate 1 second at 60 FPS
    {
        await _heightfieldSimulator.SimulateAsync(world, deltaTime: 1/60f);
    }

    stopwatch.Stop();
    Assert.True(stopwatch.ElapsedMilliseconds < 1000); // Should complete in < 1 second
}
```

**Event Emission Overhead:**

```csharp
[Benchmark]
public async Task EventEmission_10000Ticks_LessThan1Percent()
{
    var totalSimTime = 0.0;
    var totalEventTime = 0.0;

    for (int tick = 0; tick < 10_000; tick++)
    {
        var simStopwatch = Stopwatch.StartNew();
        await _geologySystem.SimulateAsync(world);
        totalSimTime += simStopwatch.Elapsed.TotalMilliseconds;

        var eventStopwatch = Stopwatch.StartNew();
        await _geologySystem.EmitEventsAsync(world);
        totalEventTime += eventStopwatch.Elapsed.TotalMilliseconds;
    }

    var overhead = (totalEventTime / totalSimTime) * 100;
    Assert.True(overhead < 1.0); // Event emission < 1% of simulation time
}
```

---

## 6. File Structure

```
project/
├── contracts/
│   ├── SimWorld.Abstractions/
│   │   ├── Geology/
│   │   │   ├── Plate.cs
│   │   │   ├── TerrainConfig.cs
│   │   │   ├── GeologyRegionData.cs
│   │   │   └── IGeologySystem.cs
│   │   ├── Climate/
│   │   │   ├── ClimateZone.cs
│   │   │   ├── KoppenClassification.cs
│   │   │   └── IClimateSystem.cs
│   │   ├── Hydrology/
│   │   │   ├── RiverSegment.cs
│   │   │   └── IHydrologySystem.cs
│   │   └── EventSourcing/
│   │       └── ISignificancePolicy.cs
│   └── SimWorld.Core.Events/
│       ├── Geology/
│       │   ├── PlateUpliftEvent.cs
│       │   ├── VolcanicEruptionEvent.cs
│       │   ├── ErosionEpochSummaryEvent.cs
│       │   ├── ExternalHeightfieldImportedEvent.cs
│       │   └── TerrainSourceChangedEvent.cs
│       ├── Climate/
│       │   ├── IceAgeStartEvent.cs
│       │   └── DesertificationEvent.cs
│       └── Hydrology/
│           ├── RiverCourseChangeEvent.cs
│           └── MegaFloodEvent.cs
├── plugins/
│   ├── SimWorld.Ecs/
│   │   ├── Systems/
│   │   │   ├── GeologySystem.cs
│   │   │   ├── ClimateSystem.cs
│   │   │   └── HydrologySystem.cs
│   │   ├── Policies/
│   │   │   ├── GeologySignificancePolicy.cs
│   │   │   ├── ClimateSignificancePolicy.cs
│   │   │   └── HydrologySignificancePolicy.cs
│   │   └── TerrainSourceManager.cs
│   ├── SimWorld.Core/
│   │   ├── Geology/
│   │   │   ├── HeightfieldSimulator.cs
│   │   │   ├── TectonicEngine.cs
│   │   │   ├── ErosionEngine.cs
│   │   │   └── HeightfieldImporter.cs
│   │   ├── Climate/
│   │   │   ├── ClimateModelSimple.cs
│   │   │   └── KoppenClassifier.cs
│   │   ├── Hydrology/
│   │   │   ├── RiverFlowComputer.cs
│   │   │   └── RiverGraphBuilder.cs
│   │   └── Services/
│   │       └── CausalityTracker.cs
│   └── SimWorld.Storage.ArangoDB/
│       └── Repositories/
│           ├── PlateRepository.cs
│           ├── ClimateZoneRepository.cs
│           └── RiverRepository.cs
├── schemas/
│   ├── geology/
│   │   ├── plate.schema.json
│   │   ├── terrain-config.schema.json
│   │   └── geology-region-data.schema.json
│   ├── climate/
│   │   └── climate-zone.schema.json
│   ├── hydrology/
│   │   └── river-segment.schema.json
│   ├── events/
│   │   ├── geology/
│   │   │   ├── plate-uplift-event.schema.json
│   │   │   ├── volcanic-eruption-event.schema.json
│   │   │   ├── erosion-epoch-summary-event.schema.json
│   │   │   ├── external-heightfield-imported-event.schema.json
│   │   │   └── terrain-source-changed-event.schema.json
│   │   ├── climate/
│   │   │   ├── ice-age-start-event.schema.json
│   │   │   └── desertification-event.schema.json
│   │   └── hydrology/
│   │       ├── river-course-change-event.schema.json
│   │       └── mega-flood-event.schema.json
│   └── policies/
│       └── significance-policy.schema.json
├── scripts/
│   ├── geology/
│   │   └── init-plates.aql
│   ├── climate/
│   │   └── init-climate-zones.aql
│   └── hydrology/
│       └── init-rivers.aql
└── tests/
    ├── SimWorld.Tests.Unit/
    │   ├── Geology/
    │   │   ├── TectonicEngineTests.cs
    │   │   └── ErosionEngineTests.cs
    │   ├── Climate/
    │   │   └── ClimateModelTests.cs
    │   └── Hydrology/
    │       └── RiverFlowTests.cs
    ├── SimWorld.Tests.Integration/
    │   ├── Storage/
    │   │   ├── PlateRepositoryTests.cs
    │   │   └── RiverRepositoryTests.cs
    │   ├── Ecs/
    │   │   └── GeologySystemIntegrationTests.cs
    │   └── Causality/
    │       └── GeologyToCultureTests.cs
    ├── SimWorld.Tests.Oracle/
    │   ├── Geology/
    │   │   └── GeologyReplayTests.cs
    │   └── Climate/
    │       └── ClimateCausalityTests.cs
    └── SimWorld.Tests.Benchmarks/
        └── GeologyBenchmarks.cs
```

---

## 7. Risk Mitigation

### 7.1 Technical Risks

**Risk 1: GPU Simulation Performance**

- **Risk**: Heightfield simulation too slow for 60 FPS at 512x512 resolution
- **Mitigation**:
  - Start with CPU implementation in Phase 1
  - Profile GPU compute shaders in RFC-013 Phase 2
  - Reduce resolution if needed (256x256)
  - Use LOD (Level of Detail) for distant regions

**Risk 2: Event Emission Overhead**

- **Risk**: Emitting events every frame slows down simulation
- **Mitigation**:
  - Use epoch-based batching (emit every 10,000 ticks)
  - Implement significance policies to filter trivial events
  - Async event emission (don't block simulation loop)
  - Benchmark and optimize event serialization

**Risk 3: Heightfield Storage Size**

- **Risk**: Storing heightfield snapshots for every event is prohibitively large
- **Mitigation**:
  - Store heightfields in separate binary storage (not event stream)
  - Use compression (zlib, LZ4)
  - Store deltas instead of full snapshots
  - Reference heightfield by tick, not inline in events

**Risk 4: Causality Chain Complexity**

- **Risk**: Traversing long causality chains (geology → climate → species → culture) is slow
- **Mitigation**:
  - Index CausalEventId in ArangoDB for fast lookups
  - Cache causality graphs for recent events
  - Limit causality chain depth (e.g., max 10 hops)

### 7.2 Integration Risks

**Risk 1: RFC-008 Voronoi Integration**

- **Risk**: RFC-008 Voronoi spatial model not implemented yet
- **Mitigation**:
  - Define river segment interface to be Voronoi-agnostic
  - Use placeholder grid-based regions for Phase 1
  - Refactor to Voronoi edges when RFC-008 available

**Risk 2: RFC-013 WebGPU Dependency**

- **Risk**: WebGPU compute pipeline not available in Phase 1
- **Mitigation**:
  - Implement CPU-based heightfield simulation first
  - Design HeightfieldSimulator interface to be GPU-agnostic
  - Swap CPU implementation with GPU in Phase 2

---

## 8. Next Steps

1. **Review plan with stakeholders** - Validate technical approach
2. **Create tasks.md** - Break plan into 30+ actionable tasks with acceptance criteria
3. **Begin Phase 1** - Create data models and schemas
4. **Run `dotnet build && dotnet test`** after each task (automation rule)
5. **Update task status** in tasks.md as work progresses (spec-kit workflow)

---

**Plan Status**: Ready for task breakdown
**Estimated Implementation Time**: 6-8 weeks (1 developer, full-time)
