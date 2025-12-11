# RFC-015: Temporal Terrain Keyframes & External Heightfield Import

## Status: Implemented

## Author: (Planning Document)

## Created: 2024-12-03

## Depends On: RFC-001, RFC-002, RFC-004, RFC-005, RFC-009, RFC-012, RFC-013

---

### Implementation Status

- **Status**: Core RFC-015 concepts are implemented in code and covered by tests.
- **Contracts**: `SimWorld.Abstractions.Geology` defines `TerrainConfig`, `TerrainKeyframe`, `TerrainAnchoringConfig`, `TerrainTimeline`, `TerrainSourceKind`, `TerrainKeyframeSourceKind`, and service interfaces `ITerrainKeyframeService` and `IHeightfieldKeyframeStore`.
- **Plugins**: `SimWorld.Geology` and `SimWorld.Geology.Gpu` implement `TerrainKeyframeService`, `HeightfieldSimulator`, `AnchoringJob`, and heightfield keyframe stores (in-memory and GPU).
- **Integration**: `GeologySystem` uses `HeightfieldSimulator` to apply tectonics, erosion, and anchoring; spatial services operate over validated regions per RFC-019.
- **Tests**: Unit tests (HeightfieldSimulator, AnchoringJob, DI wiring) and spatial integration tests validate anchoring behavior and polygon invariants.

## 1. Overview

Sim-World already supports:

- Canonical spatial units and real-world imports (RFC-004).
- Traceable geology with GPU-backed heightfields (RFC-005, RFC-013).
- Multi-world ECS with a Physical World owning heightmaps (RFC-012).
- Event-sourced history and snapshots for reconstruction (RFC-002, RFC-009).

This RFC extends that design to support **temporal terrain keyframes** backed by **external heightfields** (e.g., modern DEMs, paleoDEMs):

- Worlds can be initialized from **real-world terrain** instead of purely procedural tectonics.
- Worlds can define a **sequence of terrain keyframes** at different geological times (e.g., 200 Ma → 100 Ma → present).
- The **Physical World** simulates terrain evolution **between** keyframes, with configurable **anchoring** so the simulation stays "near" external data when required.
- All keyframes and interpolation are fully **traceable** in the event log and world hash tree (RFC-001/RFC-002).

The goal is to enable:

- "Earth-like" worlds using real DEM,
- Paleo-geographic worlds using paleoDEMs,
- Alternate geological timelines that branch from shared keyframes.

---

## 2. Goals & Non-Goals

### 2.1 Goals

1. **External Terrain Backend**
   Define a first-class way to use external heightfields (DEM/paleoDEM) as terrain sources.

2. **Temporal Keyframes**
   Allow a world to declare multiple terrain keyframes at specific canonical ticks and geological ages.

3. **Anchored Simulation**
   Define how tectonics/erosion simulation evolves terrain between keyframes while remaining compatible with the external data.

4. **Full Traceability**
   Represent keyframes and their usage in the event log and world hash tree, so any world state can be audited.

5. **Branching Timelines**
   Support multiple alternate terrain futures/pasts by branching from keyframe-aligned ticks (leveraging existing hash-chain semantics).

### 2.2 Non-Goals

1. **Perfect Physical Reconstruction**
   We do **not** attempt to physically reconstruct real Earth evolution; simulation is "plausible," not strictly geophysically accurate.

2. **DEM Storage Format Standardization**
   This RFC does not mandate a specific DEM file format (GeoTIFF, NetCDF, etc.); it treats external data as opaque byte blobs identified and hashed.

3. **New GIS / Tile Formats**
   Tile rendering remains governed by RFC-014 (Avalonia host & MBTiles).

---

## 3. Core Concepts

### 3.1 Terrain Sources

We generalize terrain origin into a `TerrainSource` concept (extends RFC-005 §2.2):

```csharp
public enum TerrainSourceKind
{
    /// <summary>
    /// Heightfield is generated entirely by the tectonics + erosion pipeline.
    /// </summary>
    ProceduralTectonics,

    /// <summary>
    /// Heightfield is imported from an external DEM and considered authoritative;
    /// tectonic/erosion systems must not modify elevation in affected regions.
    /// </summary>
    ExternalHeightfieldFixed,

    /// <summary>
    /// Heightfield is imported from an external DEM as the initial condition;
    /// tectonic/erosion systems may modify elevation thereafter.
    /// </summary>
    ExternalHeightfieldSeeded,

    /// <summary>
    /// Terrain is defined by a timeline of terrain keyframes;
    /// tectonics/erosion interpolate/extrapolate between them with configurable anchoring.
    /// </summary>
    ExternalKeyframed
}
```

- **ProceduralTectonics** – Heightfield is generated entirely by the tectonics + erosion pipeline (RFC-005, RFC-013).
- **ExternalHeightfieldFixed** – Heightfield is imported from an external DEM and considered **authoritative**; tectonic/erosion systems must not modify elevation in affected regions.
- **ExternalHeightfieldSeeded** – Heightfield is imported from an external DEM as the **initial condition**; tectonic/erosion systems may modify elevation thereafter.
- **ExternalKeyframed** (new) – Terrain is defined by a **timeline of terrain keyframes**; tectonics/erosion interpolate/extrapolate between them with configurable anchoring.

### 3.2 Terrain Keyframe

A **Terrain Keyframe** is a logically named, time-stamped terrain state backed by an external heightfield or by a procedural snapshot.

> **Keyframe ID Uniqueness**: Implementations MUST ensure `TerrainKeyframe.Id` is globally unique across all worlds (e.g., prefix with `worldId` like `kf_{worldId}_{age}`), since helper services like `IHeightfieldKeyframeStore` may only accept `keyframeId` without `worldId`.

```csharp
/// <summary>
/// A terrain keyframe represents a specific terrain state at a point in time,
/// backed by external data or a procedural snapshot.
/// </summary>
public record TerrainKeyframe
{
    /// <summary>
    /// Unique identifier for this keyframe (e.g., "kf_world1_100Ma").
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// The world this keyframe belongs to.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Canonical time at which this keyframe is considered "active" in the world.
    /// </summary>
    public required CanonicalTick Tick { get; init; }

    /// <summary>
    /// Optional real-world age annotation (e.g., 100 million years before present).
    /// </summary>
    public double? AgeInMillionsOfYears { get; init; }

    /// <summary>
    /// Source of the terrain field.
    /// </summary>
    public required TerrainKeyframeSourceKind SourceKind { get; init; }

    /// <summary>
    /// Reference to external dataset if SourceKind is ExternalDataset.
    /// Example: "PaleoDEM-100Ma", "SRTM-1arcsec"
    /// </summary>
    public string? ExternalSourceId { get; init; }

    /// <summary>
    /// Version of the external dataset ("v1.2", timestamp, etc.).
    /// </summary>
    public string? ExternalSourceVersion { get; init; }

    /// <summary>
    /// Hash for integrity verification of raw bytes after resample/reproj.
    /// </summary>
    public required string HeightfieldChecksum { get; init; }

    /// <summary>
    /// Anchoring / blending configuration for simulation between keyframes.
    /// </summary>
    public required TerrainAnchoringConfig Anchoring { get; init; }
}

/// <summary>
/// Source kind for a terrain keyframe.
/// </summary>
public enum TerrainKeyframeSourceKind
{
    /// <summary>DEM/PaleoDEM import from external dataset.</summary>
    ExternalDataset,

    /// <summary>Snapshot of fully simulated terrain at a point in time.</summary>
    ProceduralSnapshot
}

/// <summary>
/// Configuration for how simulation anchors to keyframe terrain.
/// All distances are in canonical units (RFC-004).
/// </summary>
public record TerrainAnchoringConfig
{
    /// <summary>
    /// Strength of anchoring: 0.0 (no anchoring) to 1.0 (hard anchoring).
    /// </summary>
    public float AnchorStrength { get; init; }

    /// <summary>
    /// Maximum allowed deviation from target in canonical length units.
    /// </summary>
    public float MaxDriftClu { get; init; }

    /// <summary>
    /// If true, do not allow sign changes (land↔ocean) from anchoring alone.
    /// </summary>
    public bool LockBathymetry { get; init; }
}
```

All distances, elevations, and drift limits are in **canonical units** (RFC-004).

### 3.3 Keyframe Timeline

A **Terrain Timeline** is an ordered list of keyframes for a given world. This is an **in-memory view** derived from `TerrainConfig.Keyframes` (§4.1) — it is not stored as a separate entity.

```csharp
/// <summary>
/// Timeline of terrain keyframes for a world, sorted by tick ascending.
/// This is an in-memory helper type derived from TerrainConfig.Keyframes,
/// not a separately stored entity.
/// </summary>
public record TerrainTimeline
{
    /// <summary>The world this timeline belongs to.</summary>
    public required string WorldId { get; init; }

    /// <summary>Keyframes sorted by Tick ascending.</summary>
    public required List<TerrainKeyframe> Keyframes { get; init; }
}
```

Between `Keyframe[i]` at `Tick_i` and `Keyframe[i+1]` at `Tick_{i+1}`, the Physical World:

- Runs tectonics/erosion as usual (RFC-005/RFC-013).
- Applies **anchoring rules** (see §6) to keep the simulated heightfield near the two keyframes.

---

## 4. World Configuration Additions

### 4.1 WorldMetadata Extension

RFC-004 defines `CanonicalScale` and world metadata schemas. We extend world metadata to include **terrain configuration** and optional keyframe timeline.

**Schema sketch:**

> **Note:** The JSON `terrain.sourceKind` maps to `TerrainConfig.TerrainSource` (enum `TerrainSourceKind`) in C#. See RFC-005 §2.2 for the canonical C# type definition.

```json
{
  "$id": "https://sim-world.local/schemas/world-metadata.schema.json",
  "type": "object",
  "required": ["canonicalScale", "terrain"],
  "properties": {
    "canonicalScale": { "$ref": "canonical-scale.schema.json" },
    "terrain": {
      "type": "object",
      "required": ["sourceKind"],
      "properties": {
        "sourceKind": {
          "type": "string",
          "enum": [
            "ProceduralTectonics",
            "ExternalHeightfieldFixed",
            "ExternalHeightfieldSeeded",
            "ExternalKeyframed"
          ]
        },
        "externalSourceId": { "type": ["string", "null"] },
        "externalSourceVersion": { "type": ["string", "null"] },
        "keyframes": {
          "type": "array",
          "items": { "$ref": "terrain-keyframe.schema.json" }
        },
        "extrapolationMode": {
          "type": "string",
          "enum": ["HoldLastKeyframe", "FreeTectonics"],
          "default": "HoldLastKeyframe"
        }
      }
    }
  }
}
```

**Rules:**

- If `sourceKind == "ExternalKeyframed"`, `keyframes.length >= 1`.
- If `keyframes.length == 1`, simulation is just **anchored** around a single external terrain (like DEM-seeded + anchor).
- If `keyframes.length > 1`, simulation defines evolution across the full timeline.

---

## 5. Events & Hash Chain Representation

We extend the geology event model (RFC-005) and event sourcing (RFC-002, RFC-011) with keyframe-related events.

### 5.1 `TerrainKeyframeRegistered`

Occurs when a terrain keyframe is first defined for a world.

```json
{
  "eventType": "TerrainKeyframeRegistered",
  "tick": 0,
  "domainLayer": "Geology",
  "entityType": "TerrainKeyframe",
  "entityId": "kf_world1_100Ma",
  "payload": {
    "worldId": "world1",
    "tick": 1000000,
    "ageInMillionsOfYears": 100.0,
    "sourceKind": "ExternalDataset",
    "externalSourceId": "PaleoDEM-100Ma",
    "externalSourceVersion": "v1",
    "heightfieldChecksum": "sha256:abc123...",
    "anchoring": {
      "anchorStrength": 0.6,
      "maxDriftClu": 2.0,
      "lockBathymetry": true
    }
  }
}
```

### 5.2 `TerrainKeyframeApplied`

Represents the **moment in simulation** when a keyframe's terrain becomes the active reference for anchoring.

- Normally emitted once, when simulation crosses that keyframe's tick.
- Used by debugging tools and replay to understand when anchoring constraints changed.

```json
{
  "eventType": "TerrainKeyframeApplied",
  "tick": 1000000,
  "domainLayer": "Geology",
  "entityType": "TerrainKeyframe",
  "entityId": "kf_world1_100Ma",
  "payload": {
    "worldId": "world1",
    "activeFromTick": 1000000,
    "nextKeyframeId": "kf_world1_0Ma"
  }
}
```

### 5.3 `ExternalHeightfieldImported` (Tile/Region granularity)

This event is defined in RFC-005 §2.3 for recording external heightfield imports. When used with keyframes, the event includes a `keyframeId` reference:

```json
{
  "eventType": "ExternalHeightfieldImported",
  "tick": 0,
  "domainLayer": "Geology",
  "entityType": "Region",
  "entityId": "region_plate_001",
  "payload": {
    "worldId": "world1",
    "keyframeId": "kf_world1_0Ma",
    "sourceId": "SRTM-1arcsec",
    "sourceVersion": "2020-06",
    "resolutionMeters": 90.0,
    "crs": "EPSG:4326",
    "importMode": "Seeded",
    "checksum": "sha256:def456..."
  }
}
```

### 5.4 `TerrainSourceChanged`

Lifecycle event for switching terrain modes (e.g., from Procedural to ExternalKeyframed). See RFC-005 §2.3 for full payload schema.

```json
{
  "eventType": "TerrainSourceChanged",
  "tick": 0,
  "domainLayer": "Geology",
  "entityType": "World",
  "entityId": "world1",
  "payload": {
    "previousSource": "ProceduralTectonics",
    "newSource": "ExternalKeyframed",
    "reason": "Switching to paleo keyframed mode"
  }
}
```

All new events follow RFC-011's schema versioning and migration rules.

---

## 6. Simulation Semantics Between Keyframes

This is the core of how **ExternalKeyframed** works.

### 6.1 Interval Definition

Let:

- Timeline keyframes: `KF0, KF1, ..., KFn`, sorted by `Tick`.
- For a simulation tick `T`, find the enclosing interval `[KFi, KFi+1]` such that:

```text
KFi.Tick <= T <= KFi+1.Tick
```

If `T < KF0.Tick`: **pre-first interval** (backward extrapolation).
If `T > KFn.Tick`: **post-last interval** (forward extrapolation).

### 6.2 Anchored Evolution

Within an interval `[KFi, KFi+1]`, the Physical World:

1. Runs GPU jobs (`Tectonics`, `Erosion`, `Climate`, etc.) on the **current heightfield** as usual (RFC-013).

2. Computes a **target heightfield** `H_target` by blending the two keyframe heightfields according to interpolation fraction `u`:

   ```text
   u = (T - KFi.Tick) / (KFi+1.Tick - KFi.Tick)   // 0..1
   H_target = blend( H_KFi, H_KFi+1, u )
   ```

3. Applies **anchoring** to the simulated heightfield `H_sim'`:

   ```text
   // Per-cell anchoring, in canonical units / meters
   float anchorStrength = Anchoring.AnchorStrength;  // 0..1
   float maxDrift = Anchoring.MaxDriftClu.ToMeters(scale); // via RFC-004

   float h_current = H_sim'[x, y];
   float h_target  = H_target[x, y];

   // Clamp difference to maxDrift
   float diff = clamp(h_target - h_current, -maxDrift, maxDrift);

   float h_anchored = h_current + anchorStrength * diff;
   H_next[x, y] = h_anchored;
   ```

4. If `LockBathymetry == true`, the sign of elevation (land vs ocean) cannot flip solely due to anchoring; only tectonics/erosion can cause coastal changes.

This yields:

| AnchorStrength | MaxDrift | Behavior                                         |
| -------------- | -------- | ------------------------------------------------ |
| `0.0`          | any      | **Free tectonics**, keyframes only for reference |
| `1.0`          | `0`      | Terrain equals blended keyframe at all times     |
| `0.3–0.7`      | non-zero | "Earth-like, but with procedural variation"      |

### 6.3 Pre-First and Post-Last Intervals

If simulation time is outside the keyframe range:

- **Before earliest keyframe** (`T < KF0.Tick`):

  - Use `H_target = H_KF0` (constant target).
  - Anchoring uses `KF0.Anchoring` config.
  - Optional `AgeInMillionsOfYears` for labeling.

- **After last keyframe** (`T > KFn.Tick`):

  - Use `H_target = H_KFn` (constant target) or a user-defined **extrapolation policy**.
  - Anchoring uses `KFn.Anchoring` config.

- **Single keyframe** (`keyframes.length == 1`):
  - `H_target` is always that keyframe's heightfield.
  - Anchoring uses that keyframe's `Anchoring` config.
  - Effectively "DEM-seeded + continuous anchoring."

> **Edge case handling:** If the interval has only one non-null side (i.e., `Previous` is null or `Next` is null from `ITerrainKeyframeService.GetActiveInterval`), `H_target` is the non-null keyframe's heightfield, and anchoring uses that keyframe's config.

Policy is configured per-world:

```csharp
/// <summary>
/// How to handle simulation beyond the last keyframe.
/// </summary>
public enum TerrainExtrapolationMode
{
    /// <summary>Clamp to H_KFn, continue anchoring to last keyframe.</summary>
    HoldLastKeyframe,

    /// <summary>Ignore anchoring beyond last keyframe, allow free tectonics.</summary>
    FreeTectonics
}
```

---

## 7. ECS & GPU Integration

### 7.1 Physical World Responsibilities (RFC-012)

The **Physical World** already owns:

- `HeightFieldRef` components for terrain.
- GPU job orchestration (via `TectonicsSystem`, `ErosionSystem`, etc.).

Add:

- `TerrainTimelineRef` component or service that exposes the active `TerrainKeyframe` interval at a given tick.
- During each epoch:

  1. Determine current interval `[KFi, KFi+1]`.
  2. Ensure the two keyframe heightfields (`H_KFi`, `H_KFi+1`) are loaded in GPU-readable buffers (may be separate from active simulation buffer).
  3. Run main tectonics/erosion jobs to produce `H_sim'`.
  4. Run an **anchoring job** (GPU or CPU) that applies the anchoring equations from §6.2.
  5. Emit summary events (`TectonicsEpochSummary`, `ErosionEpochSummary`) as usual, plus any keyframe-applied events when crossing keyframe ticks.

```csharp
/// <summary>
/// Service for managing terrain keyframe data during simulation.
/// </summary>
public interface ITerrainKeyframeService
{
    /// <summary>
    /// Get the active keyframe interval for a given tick.
    /// </summary>
    /// <returns>
    /// Tuple of (previous keyframe, next keyframe, interpolation fraction).
    /// If before first keyframe, previous is null.
    /// If after last keyframe, next is null.
    /// </returns>
    (TerrainKeyframe? Previous, TerrainKeyframe? Next, float Fraction)
        GetActiveInterval(string worldId, long tick);

    /// <summary>
    /// Get the anchoring configuration for the current simulation state.
    /// </summary>
    TerrainAnchoringConfig GetAnchoringConfig(string worldId, long tick);
}
```

### 7.2 Buffer Manager Extensions (RFC-013)

The buffer manager (RFC-013) must support **static heightfield buffers** for keyframes:

```csharp
/// <summary>
/// Store for keyframe heightfield GPU buffers.
/// </summary>
public interface IHeightfieldKeyframeStore
{
    /// <summary>
    /// Get or load GPU buffer for a keyframe.
    /// Heights are in meters (matching main heightfield buffer layout).
    /// </summary>
    Task<GpuBufferRef> GetKeyframeBufferAsync(string keyframeId, CancellationToken ct);

    /// <summary>
    /// Preload keyframe buffers for an interval (for performance).
    /// </summary>
    Task PreloadIntervalAsync(string worldId, long tick, CancellationToken ct);

    /// <summary>
    /// Release keyframe buffers no longer needed.
    /// </summary>
    void ReleaseKeyframeBuffer(string keyframeId);
}
```

- Heights in these buffers are in **meters** (matching the main heightfield buffer layout per RFC-013 §14.1).
- External DEMs are resampled and converted via `RealWorldImporter` (RFC-004) before upload.

We do **not** emit per-cell events; anchoring is purely internal to simulation, as per RFC-005's "simulation vs history" split. Summary events may include anchoring stats (mean deviation from keyframe, etc.) if desired.

### 7.3 Anchoring GPU Job

A dedicated GPU job for applying anchoring:

```csharp
/// <summary>
/// GPU job that applies anchoring constraints to a simulated heightfield.
/// </summary>
public record AnchoringJob : IGpuJob
{
    public string JobType => "Anchoring";

    /// <summary>Simulated heightfield buffer (read/write).</summary>
    public required int SimulatedBufferId { get; init; }

    /// <summary>Previous keyframe heightfield buffer (read-only).</summary>
    public required int PreviousKeyframeBufferId { get; init; }

    /// <summary>Next keyframe heightfield buffer (read-only).</summary>
    public required int NextKeyframeBufferId { get; init; }

    /// <summary>Interpolation fraction between keyframes (0..1).</summary>
    public required float InterpolationFraction { get; init; }

    /// <summary>Anchoring strength (0..1).</summary>
    public required float AnchorStrength { get; init; }

    /// <summary>Maximum drift in meters.</summary>
    public required float MaxDriftMeters { get; init; }

    /// <summary>Whether to lock bathymetry (prevent land↔ocean flips).</summary>
    public required bool LockBathymetry { get; init; }

    // IGpuJob implementation...
}
```

---

## 8. Materialization, Snapshots & Time Travel

### 8.1 Materialized Terrain Views

RFC-009 defines projectors and snapshots. For terrain:

- A `TerrainProjector` subscribes to:

  - `TerrainKeyframeRegistered`
  - `TerrainKeyframeApplied`
  - `ExternalHeightfieldImported`
  - `TerrainSourceChanged`
  - Geology/tectonics/erosion events

- It materializes:
  - `terrain_keyframes` collection (metadata only).
  - `terrain_timeline` document per world.

Actual heightfields remain in:

- GPU buffers (live simulation).
- Optional derived artifacts (e.g., elevation MBTiles, see RFC-014).

### 8.2 Snapshots

A **WorldSnapshot** (RFC-009) already stores:

- `LastEventHash`
- `CollectionHashes`

Keyframes are part of normal projection state, so they are implicitly covered.

**Reconstruction at tick `T`:**

1. Load nearest snapshot ≤ `T`.
2. Replay event tail up to `T`.
3. The terrain timeline and keyframes for that world will be reconstructed.
4. The Physical World is then re-initialized:
   - Loads keyframe heightfields into keyframe buffers.
   - Replays the **simulation** between snapshot tick and target tick with the anchoring rules.

No special-case logic is required beyond the Physical World's awareness of `TerrainSourceKind.ExternalKeyframed`.

---

## 9. Ledger & Branching Timelines

### 9.1 Hash-Tree Integration (RFC-001 / RFC-002)

Keyframes are just another part of the event log and world hash tree:

- **TerrainKeyframeRegistered** events are leaf events in the Geology hash chain.
- External datasets are referenced via `ExternalSourceId`, `ExternalSourceVersion`, and `HeightfieldChecksum` to guarantee integrity.

The **world hash tree** (RFC-001) now has an additional conceptual subtree:

```text
GENESIS_HASH
   ├── Geology Hash Chain
   │    ├── PlateUplift, VolcanicEruption, ErosionEpochSummary, ...
   │    └── TerrainKeyframeRegistered, TerrainKeyframeApplied, ExternalHeightfieldImported
   ├── Species Hash Chain
   │    └── ...
   ├── Language Hash Chain
   │    └── ...
   └── ...
```

### 9.2 Forks / Alternate Histories

Because everything is event-sourced, we can:

- Branch at any tick where a keyframe has been applied.
- Create alternate futures:
  - One branch with strong anchoring around present-day DEM.
  - Another branch with free tectonics diverging into a fantasy supercontinent.
- Each branch is just a **different event sequence** sharing a common prefix hash.

No special mechanism is required beyond what RFC-001 and RFC-002 already define for multi-world / multi-branch histories.

---

## 10. Open Questions

1. **Keyframe Resolution & Storage**

   - Do we support global keyframes only, or also regional keyframes (e.g., high-res for one continent)?
   - Where are external DEMs stored (file system, object storage, separate DB), and how do we manage lifecycle?

2. **Anchoring Performance**

   - Should anchoring be its own dedicated GPU job?
   - Do we need multi-resolution anchoring (coarse at L0/L1, fine at grid-level)?

3. **PaleoDEM Alignment**

   - How do we align Earth paleoDEM plate reconstructions with Sim-World's plate layout?
   - Do we need a mapping layer for plate IDs / coordinate transforms?

4. **User-Facing Controls**

   - How does the Avalonia host (RFC-014) expose terrain timelines in the UI?
   - Timeline scrubber with keyframe markers, visual diff between keyframes?

5. **Validation**
   - How do we verify that anchored evolution behaves "nicely" and does not produce pathological artifacts at keyframe boundaries?

---

## Appendix: Related RFCs

| RFC     | Relationship                                                    |
| ------- | --------------------------------------------------------------- |
| RFC-001 | Architecture foundation, world hash tree                        |
| RFC-002 | Event sourcing, hash chain mechanics                            |
| RFC-004 | Canonical units, real-world import                              |
| RFC-005 | Traceable geology, terrain sources, external heightfield events |
| RFC-009 | World state materialization, snapshots                          |
| RFC-011 | Schema versioning for new event types                           |
| RFC-012 | ECS architecture, Physical World                                |
| RFC-013 | WebGPU pipeline, buffer management                              |
| RFC-014 | Avalonia host, MBTiles rendering                                |

---

## Appendix: Event Schema Registry

New event types introduced by this RFC (to be added to RFC-011 schema registry):

```
schemas/
├── events/
│   ├── terrain_keyframe_registered.v1.schema.json
│   ├── terrain_keyframe_applied.v1.schema.json
│   └── ... (existing events)
├── entities/
│   ├── terrain_keyframe.v1.schema.json
│   ├── terrain_timeline.v1.schema.json
│   └── terrain_anchoring_config.v1.schema.json
└── registry.json
```
