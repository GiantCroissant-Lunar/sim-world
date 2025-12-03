# RFC-005: Traceable Geology & Climate

## Status: Draft

## Author: (Planning Document)

## Created: 2024-12-01

## Updated: 2024-12-02 (Added external heightfield sources and terrain source events)

## Depends On: RFC-001, RFC-002, RFC-004

---

## 1. Overview

This RFC defines the **Traceable Geology & Climate** system for Sim-World. It addresses the challenge of integrating high-frequency, continuous physical simulations (tectonics, erosion, fluid dynamics) with a discrete, immutable **Hash Chain**.

The core principle is **"Simulation vs. History"**:

- **Simulation** runs at high resolution (GPU, millions of ticks).
- **History** records only significant state changes (Epochs, Cataclysms, Formation events).

> **Spatial Units**: All spatial measurements in this RFC (elevation, distances, areas, volumes) use **canonical units** as defined in **RFC-004 §2.7**. Real-world interpretations (meters, km², etc.) depend on the world's `CanonicalScale` configuration.

---

## 2. Geology Layer

### 2.1 Tectonic Plates

Plates are the fundamental movers of the world. In Sim-World, they are entities with history.

#### Data Model (ArangoDB `plates` collection)

> **Note**: All spatial values (`Center`, `Velocity`, `ElevationBase`) are in canonical units. See RFC-004 §2.7.

```csharp
public record Plate
{
    public required string Id { get; init; }           // "plate_001"
    public required string WorldId { get; init; }

    // Physical Properties (all in canonical units)
    public required Vector2 Center { get; init; }
    public required Vector2 Velocity { get; init; }    // Drift direction/speed (CLU/tick)
    public required float Density { get; init; }       // Oceanic vs Continental
    public required CanonicalLength ElevationBase { get; init; }  // Base elevation

    // History
    public required CanonicalTick FormedTick { get; init; }
    public required List<string> BoundaryIds { get; init; } // References to boundary segments
}
```

### 2.2 Terrain Heightfield Sources

The geology subsystem operates on a **heightfield** per region/grid. The origin of this heightfield is abstracted behind a `TerrainSource` concept:

- **`ProceduralTectonics`** – Heightfield is generated entirely by tectonic and erosion simulation (default).
- **`ExternalHeightfieldFixed`** – Heightfield is imported from external data (e.g., DEM, SRTM, PaleoDEM) and treated as authoritative; tectonic processes that would modify elevation are disabled.
- **`ExternalHeightfieldSeeded`** – Heightfield is imported from external data as the initial condition; tectonics and erosion may modify elevation thereafter.
- **`ExternalKeyframed`** – Terrain is defined by a timeline of terrain keyframes; tectonics/erosion interpolate/extrapolate between them with configurable anchoring. See **RFC-015** for details.

The chosen `TerrainSource` is recorded in world configuration and in the geology event stream so that world evolution is fully reproducible.

When using an external source, all elevation values are first converted into canonical units as defined in RFC-004 §2.7.

#### Terrain Source Configuration

```csharp
/// <summary>
/// Configuration for terrain heightfield source.
/// Maps directly to WorldMetadata.terrain in JSON schema (RFC-015 §4.1).
/// </summary>
public record TerrainConfig
{
    /// <summary>
    /// Source type for terrain heightfield.
    /// </summary>
    public required TerrainSourceKind TerrainSource { get; init; }

    /// <summary>
    /// Logical identifier for external dataset (e.g., "SRTM-1arcsec", "PaleoDEM-100Ma").
    /// Required when TerrainSource is ExternalHeightfieldFixed or ExternalHeightfieldSeeded.
    /// For ExternalKeyframed, external sources are defined per keyframe (see RFC-015).
    /// </summary>
    public string? ExternalSourceId { get; init; }

    /// <summary>
    /// Semantic version or timestamp of the external dataset.
    /// Required when TerrainSource is ExternalHeightfieldFixed or ExternalHeightfieldSeeded.
    /// For ExternalKeyframed, external sources are defined per keyframe (see RFC-015).
    /// </summary>
    public string? ExternalSourceVersion { get; init; }

    /// <summary>
    /// Keyframe timeline for ExternalKeyframed mode.
    /// See RFC-015 for details.
    /// </summary>
    public List<TerrainKeyframe>? Keyframes { get; init; }

    /// <summary>
    /// How to handle simulation beyond the last keyframe.
    /// Only applies when TerrainSource is ExternalKeyframed.
    /// </summary>
    public TerrainExtrapolationMode ExtrapolationMode { get; init; } = TerrainExtrapolationMode.HoldLastKeyframe;
}

/// <summary>
/// Terrain source kinds for world/region configuration.
/// </summary>
public enum TerrainSourceKind
{
    ProceduralTectonics,
    ExternalHeightfieldFixed,
    ExternalHeightfieldSeeded,
    ExternalKeyframed
}

/// <summary>
/// How to handle simulation beyond the last keyframe.
/// </summary>
public enum TerrainExtrapolationMode
{
    HoldLastKeyframe,
    FreeTectonics
}
```

#### Scope & Resolution Rules

- **World-level** `TerrainConfig.TerrainSource` is the **default** for all regions in that world.
- **Region-level** overrides are possible via `TerrainSourceChanged` events targeting a specific region.
- When both world-level and region-level sources exist, **region-level takes precedence** for that region from the event's tick onwards.
- Simulation systems **MUST** query the effective terrain source per region before modifying elevation.

### 2.3 Geological Events

Instead of logging every millimeter of drift, we log **macro-events**.

#### Event: `PlateUplift`

Occurs when plates collide and create mountain ranges.

> **Spatial values**: `upliftAmount` and `affectedArea` are in canonical units. For an Earth-scale world (1 CLU = 1 km), `upliftAmount: 4.5` means 4.5 km of uplift.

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

#### Event: `VolcanicEruption`

Occurs at hotspots or divergent boundaries.

> **Spatial values**: `ejectaVolume` is in cubic canonical units (CLU³).

```json
{
  "eventType": "VolcanicEruption",
  "tick": 1500050,
  "domainLayer": "Geology",
  "entityType": "TerrainFeature",
  "entityId": "feature_volcano_001",
  "payload": {
    "magnitude": 7,
    "ejectaVolume": 50,
    "climateImpact": -0.5
  }
}
```

#### Event: `ExternalHeightfieldImported`

Records that a heightfield tile or region was populated from an external dataset.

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
    "importMode": "Seeded",
    "checksum": "sha256:a3f2b8c9d4e5f6..."
  }
}
```

**Payload Schema (v1):**

| Field              | Type    | Description                                                                                                                 |
| ------------------ | ------- | --------------------------------------------------------------------------------------------------------------------------- |
| `sourceId`         | string  | Logical identifier for the external dataset (e.g., "SRTM-1arcsec", "PaleoDEM-100Ma")                                        |
| `sourceVersion`    | string  | Version or timestamp of the dataset                                                                                         |
| `regionId`         | string  | Which region this import applies to                                                                                         |
| `tileId`           | string? | Optional tile identifier within the dataset                                                                                 |
| `resolutionMeters` | float   | Nominal cell size in meters                                                                                                 |
| `crs`              | string  | Coordinate reference system description                                                                                     |
| `importMode`       | enum    | `Fixed` or `Seeded` (maps to `TerrainSourceKind.ExternalHeightfieldFixed` or `TerrainSourceKind.ExternalHeightfieldSeeded`) |
| `checksum`         | string  | Hash of the raw heightfield bytes for verification                                                                          |

#### Event: `TerrainSourceChanged`

Records a change in terrain source for a world or region (e.g., from procedural to external or vice versa).

- When `entityType` is `"World"`, the change applies as the new default for all regions.
- When `entityType` is `"Region"`, the change overrides the world default for that specific region.

```json
{
  "eventType": "TerrainSourceChanged",
  "tick": 1000000,
  "domainLayer": "Geology",
  "entityType": "World",
  "entityId": "world_001",
  "payload": {
    "previousSource": "ProceduralTectonics",
    "newSource": "ExternalHeightfieldSeeded",
    "externalSourceId": "PaleoDEM-100Ma",
    "reason": "Switching to paleographic reconstruction for Mesozoic simulation"
  }
}
```

> **Policy:** Tectonic and erosion systems **MUST** check the active `TerrainSource` for each affected region/tile. If the source is `ExternalHeightfieldFixed`, they emit summary events (e.g., `TectonicsEpochSummary`) but do **not** modify elevation.

### 2.4 Erosion & Sedimentation

Erosion is continuous. We log it via **Epoch Summaries**.

#### Event: `ErosionEpochSummary`

Logged every X ticks (e.g., 10,000 years).

> **Spatial values**: `totalSedimentMoved`, `growth`, and `amount` are in canonical units. Mass values remain in real-world units (tons, kg) as they depend on physical constants.

```json
{
  "eventType": "ErosionEpochSummary",
  "tick": 2000000,
  "domainLayer": "Geology",
  "entityType": "World",
  "entityId": "world_001",
  "payload": {
    "duration": 10000,
    "totalSedimentMoved": 5000000000,
    "majorRiverDeltas": [{ "regionId": "region_nile_delta", "growth": 50 }],
    "maxErosionPoint": { "x": 100, "y": 50, "amount": -0.2 }
  }
}
```

---

## 2.5 Region Boundary Evolution

Geological events can modify region boundaries. This section defines how regions split, merge, and redraw.

### Region Mutation Events

```json
// Region split due to rifting
{
  "eventType": "RegionSplit",
  "tick": 1800000,
  "domainLayer": "Geology",
  "entityType": "Region",
  "entityId": "region_pangaea_001",
  "payload": {
    "cause": "ContinentalRifting",
    "childRegions": ["region_laurasia_001", "region_gondwana_001"],
    "boundaryType": "Divergent"
  }
}

// Coastline change due to sea level
{
  "eventType": "CoastlineShift",
  "tick": 3500050,
  "domainLayer": "Geology",
  "entityType": "Region",
  "entityId": "region_coastal_001",
  "payload": {
    "cause": "SeaLevelChange",
    "oldBoundary": "POLYGON(...)",
    "newBoundary": "POLYGON(...)",
    "areaChange": -15000  // sq km lost to sea
  }
}
```

### Voronoi Graph Integration

Regions are built on top of the Voronoi tessellation from Build-World.

> **See RFC-008**: For the canonical `RegionVoronoiMapping` definition, region split/merge semantics, boundary evolution, and Voronoi cell reassignment, see **RFC-008: Spatial Model & Region Topology**.

The `GeologyRegionData` record (below) links to regions via `RegionId`, with the Voronoi mapping defined in RFC-008:

```csharp
/// <summary>
/// Geology-specific data for a region. Links to Region via RegionId.
/// The Region → Voronoi cell mapping is defined in RFC-008.
/// </summary>
public record GeologyRegionData
{
    public required string RegionId { get; init; }  // References RFC-008 Region

    /// <summary>
    /// The Voronoi cell IDs that compose this region.
    /// When a region splits, cells are reassigned.
    /// </summary>
    public required List<int> VoronoiCellIds { get; init; }

    /// <summary>
    /// Version tick - when this mapping was last updated.
    /// </summary>
    public required long VersionTick { get; init; }
}
```

---

## 3. Climate Layer

### 3.1 Climate Model

Climate is driven by:

1.  **Orbital Parameters** (Milankovitch cycles)
2.  **Atmospheric Composition** (CO2, Volcanic ash)
3.  **Ocean Currents** (Thermohaline circulation)

#### Data Model (ArangoDB `climate_zones` collection)

```csharp
public record ClimateZone
{
    public required string Id { get; init; }
    public required string RegionId { get; init; }

    public required KoppenClassification Type { get; init; } // Af, Am, BWh, etc.
    public required float AvgTemp { get; init; }
    public required float AnnualRainfall { get; init; }

    public required CanonicalTick LastUpdated { get; init; }
}
```

### 3.2 Climate Events

#### Climate Zone Recomputation

Climate zones are recomputed continuously during simulation, but we only log events when **significant changes** occur:

```csharp
public class ClimateSignificancePolicy : IEventSignificancePolicy
{
    // Recompute climate every N ticks
    public const int RecomputeInterval = 1000;

    // Only log events if these thresholds are exceeded
    public const float TempChangeThreshold = 2.0f;      // °C
    public const float RainfallChangeThreshold = 100f;  // mm/year
    public const float BiomeShiftThreshold = 0.3f;      // 30% of zone

    public bool ShouldEmit(WorldEvent candidate, IWorldStateContext ctx)
    {
        if (candidate.EventType == "ClimateZoneShift")
        {
            var tempDelta = candidate.Payload.GetProperty("tempDelta").GetSingle();
            var rainfallDelta = candidate.Payload.GetProperty("rainfallDelta").GetSingle();

            return Math.Abs(tempDelta) > TempChangeThreshold
                || Math.Abs(rainfallDelta) > RainfallChangeThreshold;
        }
        return true;  // Other climate events (IceAge, Desertification) always log
    }
}
```

#### Event: `IceAgeStart` / `IceAgeEnd`

Triggered by global temperature thresholds.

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
    "seaLevelDrop": 120 // meters
  }
}
```

#### Event: `Desertification`

Triggered when a region shifts from habitable to arid.

```json
{
  "eventType": "Desertification",
  "tick": 4000000,
  "domainLayer": "Climate",
  "entityType": "Region",
  "entityId": "region_sahara_001",
  "payload": {
    "cause": "RainShadowEffect",
    "previousBiome": "Savanna",
    "newBiome": "Desert",
    "rainfallChange": -500 // mm/year
  }
}
```

---

## 4. Hydrology Layer

### 4.1 River Systems

Rivers are **graph edges** in ArangoDB, directly mapped to Voronoi cell boundaries:

```csharp
/// <summary>
/// A river segment is an edge between two Voronoi cells.
/// This aligns hydrology with the underlying spatial graph.
/// </summary>
public record RiverSegment
{
    public required string Id { get; init; }

    /// <summary>
    /// Source Voronoi cell/region.
    /// </summary>
    public required string SourceRegionId { get; init; }

    /// <summary>
    /// Destination Voronoi cell/region (downstream).
    /// </summary>
    public required string TargetRegionId { get; init; }

    /// <summary>
    /// The Voronoi edge ID that this river segment follows.
    /// </summary>
    public required int VoronoiEdgeId { get; init; }

    public required float Volume { get; init; }        // m³/s
    public required float SedimentLoad { get; init; }  // kg/m³
    public required string RiverId { get; init; }      // Parent river system
}
```

#### Edge: `flows_to`

```json
{
  "_from": "region_source_001",
  "_to": "region_downstream_001",
  "volume": 5000, // m3/s
  "sedimentLoad": 0.5
}
```

### 4.2 Hydrology Events

#### Event: `RiverCourseChange`

Major avulsion events (e.g., Yellow River shifting course).

```json
{
  "eventType": "RiverCourseChange",
  "tick": 4200000,
  "domainLayer": "Hydrology",
  "entityType": "River",
  "entityId": "river_great_001",
  "payload": {
    "oldMouthRegion": "region_coast_A",
    "newMouthRegion": "region_coast_B",
    "cause": "SedimentBuildup"
  }
}
```

#### Event: `MegaFlood`

Catastrophic dam failures (e.g., Missoula Floods).

```json
{
  "eventType": "MegaFlood",
  "tick": 3600000,
  "domainLayer": "Hydrology",
  "entityType": "Region",
  "entityId": "region_canyon_001",
  "payload": {
    "source": "GlacialLakeBurst",
    "peakDischarge": 10000000, // m3/s
    "erosionImpact": "CanyonFormation"
  }
}
```

---

## 5. Integration with Traceable World

### 5.1 Primordial Naming

As defined in RFC-004, geological features receive **Primordial Names** upon formation.

- **Volcano formed**: Named _Ûr-Goth_ (Fire Mountain) in Primordial.
- **River formed**: Named _Lîn-Dôr_ (Water Path).

These names are stored in the `TerrainFeature` entity and linked to the `TerrainFormed` event.

### 5.2 Impact on Species/Culture

Geological events trigger downstream events in other layers:

1.  **IceAgeStart** (Climate)
    -> Triggers **Migration** (Culture)
    -> Triggers **Extinction** (Species)
    -> Triggers **Adaptation** (Species)

2.  **PlateUplift** (Geology)
    -> Creates **MountainBarrier**
    -> Causes **LanguageSplit** (Isolation)
    -> Causes **Speciation** (Allopatric)

This causality is tracked via the `CausalEventId` field in `WorldEvent`.

---

## 6. Summary

RFC-005 brings the physical world into the **Traceable** paradigm. By discretizing continuous physics into **Events** (Uplift, Eruption, Climate Shift) and **Epochs**, we create a permanent, queryable history of the planet itself, which serves as the stage for biological and cultural evolution.

---

## 7. Open Questions

1. **Erosion Event Frequency**: What is the optimal epoch length for erosion summary events? (Currently 10,000 ticks)
2. **Climate Model Complexity**: Should we simulate full atmospheric/oceanic circulation, or use simplified models?
3. **Voronoi Resolution**: How many cells are needed to adequately represent geological/hydrological features?
4. **GPU Integration**: How do we balance GPU-accelerated simulation with event emission overhead?

---

## Appendix: Related RFCs

| RFC     | Relationship                                                               |
| ------- | -------------------------------------------------------------------------- |
| RFC-001 | Architecture foundation                                                    |
| RFC-002 | Event sourcing details                                                     |
| RFC-004 | Canonical time, space (CanonicalLength, CanonicalScale), primordial naming |
| RFC-006 | Cultural responses to geological events                                    |
| RFC-007 | Species responses to environmental changes                                 |
| RFC-008 | Spatial model and Voronoi integration details                              |
| RFC-011 | Versioning and migration for external heightfield events                   |
| RFC-012 | ECS architecture, Physical World heightfield initialization                |
| RFC-013 | WebGPU pipeline, GPU buffer upload for external heightfields               |
| RFC-015 | Temporal terrain keyframes, ExternalKeyframed mode, anchored simulation    |
