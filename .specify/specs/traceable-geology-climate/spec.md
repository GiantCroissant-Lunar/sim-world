# Specification: Traceable Geology & Climate

**Feature Name**: Traceable Geology & Climate
**RFC Reference**: `docs/rfcs/005-traceable-geology-climate.md`
**Created**: 2025-12-03
**Status**: Draft

---

## 1. Feature Overview

### What is being built?

A **Traceable Geology & Climate** system that integrates high-frequency, continuous physical simulations (tectonics, erosion, fluid dynamics, climate) with discrete, immutable event sourcing through the hash chain.

Three major subsystems:

1. **Geology Layer** - Tectonic plates, terrain heightfields, erosion, and volcanic activity
2. **Climate Layer** - Climate zones, ice ages, desertification, and atmospheric changes
3. **Hydrology Layer** - River systems, mega-floods, and water flow dynamics

### Why is it needed?

**Problem 1: Physical World Simulation**

- Without geology/climate, worlds are static and lifeless
- Can't simulate mountain formation, erosion, climate shifts
- No foundation for species adaptation and cultural migration
- Missing causality for biological and cultural evolution

**Problem 2: Simulation vs. History Dilemma**

- High-frequency physics (GPU, millions of ticks) generates too much data
- Cannot log every millimeter of plate drift or erosion
- Need to discretize continuous processes into significant events
- Must maintain hash chain integrity while running continuous simulations

**Problem 3: Terrain Source Flexibility**

- Need to support both procedural generation AND real-world data
- Must handle external heightfield imports (DEM, SRTM, PaleoDEM)
- Require different modes: fixed terrain, seeded terrain, keyframed terrain
- All terrain sources must be reproducible and traceable

**Problem 4: Causality Across Layers**

- Geological events trigger species extinctions
- Climate shifts cause cultural migrations
- Mountain uplift creates language isolation
- Need explicit causality tracking from physical events to cultural/biological responses

### Who will use it?

**Geology System:**

- **Simulation Engine**: Runs GPU-accelerated tectonics and erosion
- **Event Emitters**: Log significant geological events (PlateUplift, VolcanicEruption)
- **Terrain Systems**: Manage heightfields from procedural or external sources
- **World Builders**: Configure terrain sources and geological parameters

**Climate System:**

- **Climate Model**: Computes temperature, rainfall, biomes
- **Event Emitters**: Log climate shifts (IceAgeStart, Desertification)
- **Species Systems**: React to climate changes (adaptation, extinction)
- **Culture Systems**: React to climate changes (migration, technology development)

**Hydrology System:**

- **River Flow Simulation**: Computes water flow over terrain
- **Event Emitters**: Log major hydrological events (RiverCourseChange, MegaFlood)
- **Settlement Systems**: Use rivers for trade routes and water sources
- **Terrain Systems**: Model erosion from water flow

**Players/UI:**

- **History Viewers**: See geological timeline of world formation
- **Map Overlays**: Visualize tectonic plates, climate zones, rivers
- **Causality Explorers**: Trace how geological events affected cultures/species

---

## 2. Requirements

### 2.1 Functional Requirements: Geology Layer

#### FR-GEO-1: Tectonic Plate Model

- **MUST** define tectonic plates as persistent entities with ID, center, velocity, density
- **MUST** track plate boundaries (convergent, divergent, transform)
- **MUST** store formation tick for each plate
- **MUST** use canonical units (CLU) for positions, velocities, elevations
- **MUST** support plate splitting and merging through events

#### FR-GEO-2: Terrain Heightfield Sources

- **MUST** support ProceduralTectonics mode (default, fully simulated)
- **MUST** support ExternalHeightfieldFixed mode (imported DEM, tectonics disabled)
- **MUST** support ExternalHeightfieldSeeded mode (imported DEM as initial condition)
- **MUST** support ExternalKeyframed mode (timeline of terrain states, see RFC-015)
- **MUST** record terrain source in world configuration and events
- **MUST** convert all external elevation data to canonical units

#### FR-GEO-3: Terrain Source Configuration

- **MUST** allow world-level default terrain source
- **MUST** allow region-level terrain source overrides
- **MUST** enforce precedence: region-level > world-level
- **MUST** validate that simulation systems check terrain source before modifying elevation
- **MUST** emit TerrainSourceChanged event when source changes

#### FR-GEO-4: Geological Events

- **MUST** emit PlateUplift events for mountain formation (convergent boundaries)
- **MUST** emit VolcanicEruption events at hotspots and divergent boundaries
- **MUST** emit ErosionEpochSummary events for erosion over time windows
- **MUST** emit RegionSplit events when continents rift
- **MUST** emit CoastlineShift events when sea level changes
- **MUST** include spatial values in canonical units

#### FR-GEO-5: External Heightfield Import

- **MUST** emit ExternalHeightfieldImported event when importing DEM data
- **MUST** record sourceId, sourceVersion, regionId, tileId, resolution, CRS
- **MUST** record checksum (SHA256) of raw heightfield bytes
- **MUST** support real-world coordinate systems (EPSG:4326, etc.)
- **MUST** convert meters to canonical units based on world scale

#### FR-GEO-6: Region Boundary Evolution

- **MUST** track region boundaries as Voronoi cell compositions
- **MUST** support region splitting (reassigning Voronoi cells)
- **MUST** support region merging (combining Voronoi cells)
- **MUST** emit events when region topology changes
- **MUST** integrate with RFC-008 Voronoi spatial model

### 2.2 Functional Requirements: Climate Layer

#### FR-CLIM-1: Climate Zone Model

- **MUST** define climate zones per region with Köppen classification
- **MUST** track average temperature, annual rainfall, biome type
- **MUST** update climate zones at defined intervals (e.g., every 1000 ticks)
- **MUST** use CanonicalTick for lastUpdated timestamp
- **MUST** support multiple climate zones per region

#### FR-CLIM-2: Climate Significance Policy

- **MUST** only emit ClimateZoneShift events when thresholds exceeded
- **MUST** define temperature change threshold (e.g., 2.0°C)
- **MUST** define rainfall change threshold (e.g., 100 mm/year)
- **MUST** define biome shift threshold (e.g., 30% of zone area)
- **MUST** allow configuration of significance thresholds

#### FR-CLIM-3: Climate Events

- **MUST** emit IceAgeStart / IceAgeEnd events at global temperature thresholds
- **MUST** emit Desertification events when regions become arid
- **MUST** emit ClimateZoneShift events for significant climate changes
- **MUST** include cause/trigger information in event payloads
- **MUST** link climate events to geological causes (volcanic eruptions, orbital parameters)

#### FR-CLIM-4: Climate Drivers

- **MUST** model orbital parameters (Milankovitch cycles)
- **MUST** model atmospheric composition (CO2, volcanic ash)
- **MUST** model ocean currents (thermohaline circulation)
- **MUST** compute climate zones based on these drivers
- **MAY** use simplified models for Phase 1 (detailed models in Phase 2)

### 2.3 Functional Requirements: Hydrology Layer

#### FR-HYDRO-1: River System Model

- **MUST** define river segments as graph edges between Voronoi cells
- **MUST** map rivers to Voronoi cell boundaries
- **MUST** track volume (m³/s) and sediment load (kg/m³)
- **MUST** group segments into river systems with unique IDs
- **MUST** store VoronoiEdgeId for each river segment

#### FR-HYDRO-2: River Graph Integration

- **MUST** use ArangoDB edges (`flows_to`) for river flow direction
- **MUST** support graph traversal from source to mouth
- **MUST** allow multiple rivers per Voronoi edge (tributaries)
- **MUST** integrate with RFC-008 Voronoi spatial model

#### FR-HYDRO-3: Hydrological Events

- **MUST** emit RiverCourseChange events for major avulsion (river changes course)
- **MUST** emit MegaFlood events for catastrophic flooding
- **MUST** emit DeltaGrowth events for significant sediment deposition
- **MUST** include cause information (sediment buildup, glacial dam failure, etc.)
- **MUST** link hydrological events to geological/climate events

### 2.4 Non-Functional Requirements

#### NFR1: Performance

- **MUST** support GPU-accelerated heightfield simulation (WebGPU, see RFC-013)
- **MUST** batch event emission (e.g., one ErosionEpochSummary per 10,000 ticks)
- **MUST** minimize event emission overhead during high-frequency simulation
- **SHOULD** emit summary events instead of per-tick events
- **SHOULD** target < 16ms per simulation frame (60 FPS) for visual simulation

#### NFR2: Determinism

- **MUST** generate identical geology/climate given same seed and events
- **MUST** support event replay to reconstruct world state
- **MUST** use deterministic RNG for procedural terrain generation
- **MUST** ensure external heightfield imports are reproducible (checksum verification)

#### NFR3: Storage Efficiency

- **MUST** store heightfields in compact binary format (not event stream)
- **MUST** emit only significant geological events (not every erosion tick)
- **MUST** use epoch summaries for continuous processes
- **SHOULD** compress heightfield data when storing snapshots

#### NFR4: Scalability

- **MUST** support world-scale simulations (Earth-sized, 6371 CLU radius)
- **MUST** support regional simulations (100x100 CLU areas)
- **SHOULD** scale to 10M+ simulation ticks (geological timescales)
- **SHOULD** support parallel processing of independent regions

#### NFR5: Traceability

- **MUST** link all geological events to hash chain
- **MUST** include CausalEventId for causality tracking
- **MUST** record terrain source for reproducibility
- **MUST** support querying: "Why did this mountain form?" → PlateUplift event

#### NFR6: Extensibility

- **MUST** support adding new terrain source types without breaking existing worlds
- **MUST** version geological event schemas (RFC-011)
- **SHOULD** allow custom climate models via plugin interface
- **SHOULD** support custom significance policies

---

## 3. User Stories

### 3.1 Geology Layer Stories

#### US-GEO-1: Procedural Terrain Generation

**As a** world generator
**I want** to create a world with procedurally generated terrain from tectonics and erosion
**So that** the world has realistic mountain ranges, valleys, and coastlines

**Acceptance Criteria:**

- [ ] World configured with TerrainSource = ProceduralTectonics
- [ ] Tectonic plates initialized with random positions and velocities
- [ ] Heightfield computed from plate collisions and divergence
- [ ] PlateUplift events emitted at convergent boundaries
- [ ] VolcanicEruption events emitted at divergent boundaries
- [ ] Erosion simulation updates heightfield over time
- [ ] ErosionEpochSummary events logged every 10,000 ticks

#### US-GEO-2: External Heightfield Import (Fixed)

**As a** world builder
**I want** to import Earth DEM data as fixed terrain
**So that** I can run simulations on real-world geography without procedural changes

**Acceptance Criteria:**

- [ ] World configured with TerrainSource = ExternalHeightfieldFixed
- [ ] SRTM heightfield imported and converted to canonical units
- [ ] ExternalHeightfieldImported event emitted with sourceId, checksum
- [ ] Tectonic systems disabled for elevation modification
- [ ] TectonicsEpochSummary events still emitted (for observation only)
- [ ] Erosion systems disabled for fixed terrain

#### US-GEO-3: External Heightfield Import (Seeded)

**As a** world builder
**I want** to import PaleoDEM data as initial terrain, then run tectonics
**So that** I can simulate geological evolution from a known starting point

**Acceptance Criteria:**

- [ ] World configured with TerrainSource = ExternalHeightfieldSeeded
- [ ] PaleoDEM heightfield imported at tick 0
- [ ] ExternalHeightfieldImported event emitted with importMode = Seeded
- [ ] Tectonic simulation modifies terrain after tick 0
- [ ] PlateUplift events emitted as mountains grow
- [ ] Erosion simulation active throughout

#### US-GEO-4: Terrain Source Change

**As a** simulation controller
**I want** to switch from procedural to external heightfield mid-simulation
**So that** I can anchor simulation to known paleographic data at specific eras

**Acceptance Criteria:**

- [ ] TerrainSourceChanged event emitted at tick 1,000,000
- [ ] Event includes previousSource, newSource, reason
- [ ] Heightfield replaced with external data
- [ ] Simulation systems check new terrain source before continuing
- [ ] Event is part of hash chain for reproducibility

#### US-GEO-5: Region-Level Terrain Override

**As a** world builder
**I want** to use external heightfield for one region but procedural for others
**So that** I can combine real-world terrain with fictional terrain

**Acceptance Criteria:**

- [ ] World-level default: ProceduralTectonics
- [ ] Region "region_alps_001" configured with ExternalHeightfieldFixed
- [ ] ExternalHeightfieldImported event targets region_alps_001
- [ ] Tectonic systems modify procedural regions but not Alps region
- [ ] TerrainSourceChanged event can override per region

#### US-GEO-6: Mountain Formation from Plate Collision

**As a** geology simulation
**I want** to detect plate collisions and emit PlateUplift events
**So that** mountain ranges form with traceable history

**Acceptance Criteria:**

- [ ] Plates "plate_india" and "plate_eurasia" collide
- [ ] PlateUplift event emitted at tick 1,500,000
- [ ] Event payload: plateA, plateB, collisionType = Convergent
- [ ] upliftAmount = 4.5 CLU (4.5 km at Earth scale)
- [ ] affectedArea = 125,000 CLU² (Himalayan range size)
- [ ] Event linked to hash chain
- [ ] Terrain feature "mountain_himalaya_001" receives Primordial name

#### US-GEO-7: Volcanic Eruption

**As a** geology simulation
**I want** to detect volcanic hotspots and emit VolcanicEruption events
**So that** volcanoes form with traceable history and climate impact

**Acceptance Criteria:**

- [ ] Divergent boundary or hotspot detected
- [ ] VolcanicEruption event emitted at tick 1,500,050
- [ ] Event payload: magnitude = 7, ejectaVolume = 50 CLU³
- [ ] climateImpact = -0.5°C (cooling effect)
- [ ] Terrain feature "feature_volcano_001" created
- [ ] Climate system reads event and reduces global temperature

### 3.2 Climate Layer Stories

#### US-CLIM-1: Climate Zone Computation

**As a** climate simulation
**I want** to compute climate zones based on latitude, elevation, and ocean currents
**So that** each region has realistic temperature, rainfall, and biome

**Acceptance Criteria:**

- [ ] Climate zones recomputed every 1,000 ticks
- [ ] Köppen classification assigned (Af, Am, BWh, Cfb, etc.)
- [ ] Average temperature and annual rainfall calculated
- [ ] ClimateZone records stored in ArangoDB
- [ ] Only emit ClimateZoneShift event if thresholds exceeded

#### US-CLIM-2: Ice Age Start

**As a** climate simulation
**I want** to detect global cooling and emit IceAgeStart event
**So that** ice ages have traceable history and trigger species/culture responses

**Acceptance Criteria:**

- [ ] Global temperature drops below threshold (-4.5°C anomaly)
- [ ] IceAgeStart event emitted at tick 3,500,000
- [ ] Event payload: name = "The Long Winter", trigger = OrbitalEccentricity
- [ ] globalTempAnomaly = -4.5, seaLevelDrop = 120 meters
- [ ] Species systems react with extinction and migration events
- [ ] Culture systems react with migration events
- [ ] Event includes CausalEventId linking to orbital parameter change

#### US-CLIM-3: Desertification

**As a** climate simulation
**I want** to detect regions shifting to arid climate and emit Desertification events
**So that** desertification has traceable history

**Acceptance Criteria:**

- [ ] Region rainfall drops by 500 mm/year
- [ ] Desertification event emitted at tick 4,000,000
- [ ] Event payload: previousBiome = Savanna, newBiome = Desert
- [ ] cause = RainShadowEffect (mountain uplift blocked moisture)
- [ ] Event linked to PlateUplift event as causal parent
- [ ] Culture systems react with migration or adaptation

### 3.3 Hydrology Layer Stories

#### US-HYDRO-1: River System Generation

**As a** hydrology simulation
**I want** to generate river systems based on terrain heightfield
**So that** water flows realistically from high to low elevation

**Acceptance Criteria:**

- [ ] River segments created as ArangoDB edges (`flows_to`)
- [ ] Each segment maps to Voronoi edge ID
- [ ] Volume and sediment load calculated from terrain gradient
- [ ] River systems group segments from source to mouth
- [ ] Graph traversal from source to ocean succeeds

#### US-HYDRO-2: River Course Change (Avulsion)

**As a** hydrology simulation
**I want** to detect river avulsion and emit RiverCourseChange events
**So that** major river changes have traceable history

**Acceptance Criteria:**

- [ ] River "river_great_001" mouth changes from region A to region B
- [ ] RiverCourseChange event emitted at tick 4,200,000
- [ ] Event payload: oldMouthRegion, newMouthRegion, cause = SedimentBuildup
- [ ] River segments updated in graph
- [ ] Settlement systems react to new trade route

#### US-HYDRO-3: Mega-Flood

**As a** hydrology simulation
**I want** to detect catastrophic floods and emit MegaFlood events
**So that** major floods have traceable history and cause erosion

**Acceptance Criteria:**

- [ ] Glacial dam failure detected
- [ ] MegaFlood event emitted at tick 3,600,000
- [ ] Event payload: source = GlacialLakeBurst, peakDischarge = 10M m³/s
- [ ] erosionImpact = CanyonFormation
- [ ] Heightfield updated with erosion channels
- [ ] Terrain feature "canyon_001" created with Primordial name

---

## 4. Success Criteria

### 4.1 Geology Layer Success

- [ ] Can create worlds with ProceduralTectonics terrain source
- [ ] Can import external heightfields (SRTM, PaleoDEM) in fixed or seeded mode
- [ ] Tectonic simulation emits PlateUplift events at convergent boundaries
- [ ] Volcanic simulation emits VolcanicEruption events with climate impact
- [ ] Erosion simulation emits ErosionEpochSummary events periodically
- [ ] All geological events use canonical units (CLU)
- [ ] All geological events link to hash chain
- [ ] ExternalHeightfieldImported events include checksum for reproducibility
- [ ] TerrainSourceChanged events allow switching terrain modes
- [ ] Region-level terrain overrides work correctly

### 4.2 Climate Layer Success

- [ ] Climate zones computed based on latitude, elevation, currents
- [ ] ClimateZone records stored with Köppen classification
- [ ] ClimateZoneShift events only emitted when thresholds exceeded
- [ ] IceAgeStart / IceAgeEnd events triggered by temperature thresholds
- [ ] Desertification events track biome shifts
- [ ] Climate events include cause/trigger information
- [ ] Climate events link to geological events via CausalEventId

### 4.3 Hydrology Layer Success

- [ ] River segments stored as ArangoDB edges (`flows_to`)
- [ ] Rivers map to Voronoi edges from RFC-008
- [ ] River systems group segments from source to mouth
- [ ] RiverCourseChange events track major avulsion
- [ ] MegaFlood events track catastrophic flooding
- [ ] Hydrological events link to geological/climate causes

### 4.4 Integration Success

- [ ] Geological events cause climate changes (volcanic cooling)
- [ ] Climate events cause species responses (ice age extinctions)
- [ ] Climate events cause culture responses (migration)
- [ ] Geological events cause language isolation (mountain barriers)
- [ ] All events maintain hash chain integrity
- [ ] Event replay reconstructs geology, climate, and hydrology state

### 4.5 Performance Success

- [ ] GPU-accelerated heightfield simulation runs at 60 FPS
- [ ] Event emission overhead < 1% of simulation time
- [ ] ErosionEpochSummary batches 10,000 ticks into one event
- [ ] Heightfield snapshots stored in compact binary format
- [ ] World-scale simulation (6371 CLU radius) completes in reasonable time

---

## 5. Out of Scope

### 5.1 Geology Layer - Out of Scope

#### Advanced Plate Tectonics

- **NOT** implementing mantle convection simulation
- **NOT** implementing full 3D crust/mantle/core model
- **REASON**: Phase 1 focuses on surface 2D heightfield; 3D volume for Phase 2

#### Detailed Mineral Deposition

- **NOT** tracking specific mineral types (iron, gold, coal)
- **NOT** implementing ore vein generation
- **REASON**: Mineral resources are separate RFC (future)

#### Real-Time Terrain Deformation

- **NOT** implementing real-time earthquake visualization
- **NOT** implementing frame-by-frame erosion animation
- **REASON**: Simulation runs at high speed; visualization is separate concern

### 5.2 Climate Layer - Out of Scope

#### Full Atmospheric Simulation

- **NOT** implementing 3D atmospheric circulation cells
- **NOT** implementing weather systems (storms, fronts)
- **REASON**: Phase 1 uses simplified climate model; detailed model for Phase 2

#### Ocean Current Simulation

- **NOT** implementing full ocean circulation model
- **NOT** implementing salinity and temperature stratification
- **REASON**: Simplified thermohaline circulation approximation sufficient for Phase 1

#### Daily Weather Variation

- **NOT** implementing day-to-day weather changes
- **NOT** implementing seasonal weather patterns
- **REASON**: Climate system tracks long-term averages, not daily fluctuations

### 5.3 Hydrology Layer - Out of Scope

#### Groundwater Flow

- **NOT** implementing aquifer simulation
- **NOT** implementing water table dynamics
- **REASON**: Surface water only for Phase 1; groundwater for Phase 2

#### Lake Formation

- **NOT** implementing lake evaporation and refill cycles
- **NOT** implementing endorheic basins
- **REASON**: Focus on river systems first; lakes in Phase 2

#### Glacial Flow

- **NOT** implementing glacier advance and retreat
- **NOT** implementing glacial erosion (U-shaped valleys)
- **REASON**: Ice age events track temperature only; glacial mechanics for Phase 2

### 5.4 General - Out of Scope

#### Real-Time UI Visualization

- **NOT** implementing real-time 3D terrain rendering
- **NOT** implementing animated climate overlays
- **REASON**: Visualization is separate RFC (RFC-014)

#### Machine Learning Climate Prediction

- **NOT** using ML to predict climate patterns
- **REASON**: Deterministic physics-based models sufficient

#### Paleoclimate Data Import

- **NOT** importing real-world paleoclimate data
- **REASON**: Focus on fictional world generation; real-world data import optional

---

## 6. Integration Points

### 6.1 Depends On

- **RFC-001**: World architecture and event sourcing
- **RFC-002**: Hash chain and event store (geological events)
- **RFC-004**: Canonical time (ticks), canonical space (CLU), Primordial names for terrain
- **RFC-008**: Spatial model (Voronoi cells, region topology)

### 6.2 Provides For

- **RFC-003**: Language evolution (geological isolation causes language splits)
- **RFC-006**: Culture system (climate/geology trigger migrations, adaptations)
- **RFC-007**: Species system (geology/climate trigger extinctions, speciations)
- **RFC-009**: World state materialization (geological snapshots)
- **RFC-012**: ECS architecture (geology/climate/hydrology as ECS systems)
- **RFC-013**: WebGPU compute pipeline (GPU-accelerated heightfield simulation)
- **RFC-015**: Temporal terrain keyframes (ExternalKeyframed mode)

### 6.3 Schema Updates

**New Schemas:**

- `geology/plate.schema.json` - Tectonic plate definition
- `geology/terrain-source.schema.json` - Terrain source configuration
- `geology/climate-zone.schema.json` - Climate zone definition
- `geology/river-segment.schema.json` - River segment definition
- `events/geology/plate-uplift.schema.json` - PlateUplift event payload
- `events/geology/volcanic-eruption.schema.json` - VolcanicEruption event payload
- `events/geology/erosion-epoch-summary.schema.json` - ErosionEpochSummary payload
- `events/geology/external-heightfield-imported.schema.json` - ExternalHeightfieldImported payload
- `events/geology/terrain-source-changed.schema.json` - TerrainSourceChanged payload
- `events/climate/ice-age-start.schema.json` - IceAgeStart event payload
- `events/climate/desertification.schema.json` - Desertification event payload
- `events/hydrology/river-course-change.schema.json` - RiverCourseChange payload
- `events/hydrology/mega-flood.schema.json` - MegaFlood event payload

**Updated Schemas:**

- `world-metadata.schema.json` - Add terrainConfig field

**New Collections:**

- `plates` - Tectonic plate documents
- `climate_zones` - Climate zone documents
- `river_segments` - River segment edges (ArangoDB edge collection)

**New Edges:**

- `flows_to` - River flow direction (source region → target region)

---

## 7. Examples

### 7.1 Example 1: Procedural World with Mountain Formation

**Tick 0 - Genesis:**

```json
{
  "eventType": "Genesis",
  "tick": 0,
  "payload": {
    "terrainConfig": {
      "terrainSource": "ProceduralTectonics",
      "externalSourceId": null
    },
    "plates": [
      {
        "id": "plate_india",
        "center": { "x": 5000, "y": 2000 },
        "velocity": { "x": 0.05, "y": 0.05 },
        "density": 2.9
      },
      {
        "id": "plate_eurasia",
        "center": { "x": 5000, "y": 3000 },
        "velocity": { "x": 0.0, "y": -0.02 },
        "density": 2.7
      }
    ]
  }
}
```

**Tick 1,500,000 - Plate Collision Creates Himalayas:**

```json
{
  "eventType": "PlateUplift",
  "tick": 1500000,
  "domainLayer": "Geology",
  "entityType": "Region",
  "entityId": "region_himalaya_001",
  "payload": {
    "plateA": "plate_india",
    "plateB": "plate_eurasia",
    "collisionType": "Convergent",
    "upliftAmount": 4.5,
    "affectedArea": 125000
  }
}
```

**Terrain feature receives Primordial name:**

- TerrainFeature "mountain_himalaya_001" named "Kâroth-ûr" (Great Fire Mountain)

### 7.2 Example 2: External Heightfield Import (Earth DEM)

**Tick 0 - World Creation with External Terrain:**

```json
{
  "eventType": "Genesis",
  "tick": 0,
  "payload": {
    "terrainConfig": {
      "terrainSource": "ExternalHeightfieldFixed",
      "externalSourceId": "SRTM-1arcsec",
      "externalSourceVersion": "2023.1.0"
    }
  }
}
```

**Tick 0 - Heightfield Import:**

```json
{
  "eventType": "ExternalHeightfieldImported",
  "tick": 0,
  "domainLayer": "Geology",
  "entityType": "Region",
  "entityId": "region_001",
  "payload": {
    "sourceId": "SRTM-1arcsec",
    "sourceVersion": "2023.1.0",
    "regionId": "region_001",
    "tileId": "tile_N45E010",
    "resolutionMeters": 30.0,
    "crs": "EPSG:4326",
    "importMode": "Fixed",
    "checksum": "sha256:a3f2b8c9d4e5f6..."
  }
}
```

**Result:**

- Terrain is fixed; tectonic systems disabled for elevation changes
- Erosion systems disabled
- Simulation can run species/culture evolution on real Earth terrain

### 7.3 Example 3: Climate Shift Triggers Migration

**Tick 3,500,000 - Ice Age Starts:**

```json
{
  "eventType": "IceAgeStart",
  "tick": 3500000,
  "domainLayer": "Climate",
  "entityType": "World",
  "entityId": "world_001",
  "payload": {
    "name": "The Long Winter",
    "trigger": "OrbitalEccentricity",
    "globalTempAnomaly": -4.5,
    "seaLevelDrop": 120
  }
}
```

**Tick 3,500,100 - Species Extinction (Causal Response):**

```json
{
  "eventType": "SpeciesExtinction",
  "tick": 3500100,
  "domainLayer": "Species",
  "entityId": "species_woolly_mammoth",
  "causalEventId": "event_3500000_IceAgeStart",
  "payload": {
    "cause": "HabitatLoss",
    "extinctionType": "ClimateShift"
  }
}
```

**Tick 3,500,200 - Cultural Migration (Causal Response):**

```json
{
  "eventType": "CulturalMigration",
  "tick": 3500200,
  "domainLayer": "Culture",
  "entityId": "culture_northern_tribe",
  "causalEventId": "event_3500000_IceAgeStart",
  "payload": {
    "fromRegion": "region_arctic_001",
    "toRegion": "region_temperate_001",
    "cause": "ClimateShift",
    "populationMoved": 5000
  }
}
```

**Causality chain:**
IceAgeStart → SpeciesExtinction → CulturalMigration

---

## 8. Validation

### How to Verify This Specification

1. **Geology**: Create procedural world, verify PlateUplift and VolcanicEruption events
2. **External Import**: Import SRTM DEM, verify ExternalHeightfieldImported event and checksum
3. **Climate**: Run simulation, verify IceAgeStart triggers species/culture events
4. **Hydrology**: Generate rivers, verify river segments map to Voronoi edges
5. **Causality**: Trace SpeciesExtinction event back to IceAgeStart via CausalEventId

### Test Scenarios

**Scenario 1: Procedural Mountain Formation**

1. Create world with ProceduralTectonics
2. Initialize 5 tectonic plates
3. Run simulation for 2M ticks
4. Verify PlateUplift events emitted at convergent boundaries
5. Verify heightfield shows mountains at collision zones
6. Verify terrain features have Primordial names

**Scenario 2: External Heightfield Import**

1. Load Earth SRTM DEM for region
2. Configure ExternalHeightfieldFixed mode
3. Emit ExternalHeightfieldImported event
4. Verify heightfield matches SRTM data
5. Verify checksum matches source data
6. Verify tectonics disabled for this region

**Scenario 3: Ice Age Causality**

1. Run simulation until global temperature drops
2. Verify IceAgeStart event emitted
3. Verify species systems emit Extinction events with CausalEventId
4. Verify culture systems emit Migration events with CausalEventId
5. Query hash chain to reconstruct causality graph

**Scenario 4: River Course Change**

1. Run hydrology simulation with sediment transport
2. Detect river delta sediment buildup
3. Emit RiverCourseChange event when avulsion occurs
4. Verify river graph updated with new course
5. Verify old course marked as abandoned

---

## 9. Open Questions

### Questions to Resolve Before Implementation

1. **Erosion Event Frequency**: What is optimal epoch length? 10,000 ticks? 100,000 ticks?

   - **Impact**: More frequent = more events but finer granularity
   - **Recommendation**: Start with 10,000 ticks, make configurable

2. **Climate Model Complexity**: Simplified model or full atmospheric circulation?

   - **Options**:
     - A) Simplified: Temperature/rainfall based on latitude + elevation
     - B) Full: 3D atmospheric circulation cells
   - **Recommendation**: Simplified for Phase 1, full for Phase 2

3. **Heightfield Resolution**: What grid resolution for terrain? 256x256? 1024x1024?

   - **Impact**: Higher resolution = more detail but more memory/compute
   - **Recommendation**: Configurable per world; default 512x512

4. **External Heightfield Format**: Which formats to support? GeoTIFF? HDF5?

   - **Options**: GeoTIFF (industry standard), HDF5 (compact), PNG (simple)
   - **Recommendation**: GeoTIFF for Phase 1 (most common)

5. **Voronoi Resolution**: How many Voronoi cells for hydrology? 10K? 100K?

   - **Impact**: More cells = finer river networks but more edges
   - **Recommendation**: 50K cells for world-scale, 10K for regional

6. **GPU Pipeline Integration**: When to emit events during GPU simulation?
   - **Options**:
     - A) GPU computes, CPU emits events after frame
     - B) GPU writes event markers to buffer, CPU processes
   - **Recommendation**: Option A for simplicity (Phase 1)

---

**Next Steps:**

1. Review this specification with stakeholders
2. Create technical plan (plan.md) - HOW to implement
3. Break down into actionable tasks (tasks.md)
4. Begin Phase 1 implementation (schemas and data models)
