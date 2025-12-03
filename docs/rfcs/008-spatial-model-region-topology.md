# RFC-008: Spatial Model & Region Topology

## Status: Draft

## Author: (Planning Document)

## Created: 2024-12-01

## Updated: 2024-12-02 (Clarified canonical spatial units)

## Depends On: RFC-001, RFC-002, RFC-004, RFC-005

---

## 1. Overview

This RFC defines the **Unified Spatial Model** for Sim-World, addressing how regions are represented, evolve, split, merge, and relate across all domain layers.

> **Canonical Spatial Units**: All spatial measurements in this RFC (area, length, radius, distances) use **canonical units** as defined in **RFC-004 §2.7**. Real-world interpretations depend on the world's `CanonicalScale` configuration.

The core insight from Build-World RFC-018 is that **all spatial structures can be viewed as cell graphs**. This RFC extends that concept with:

1. **Unified Region Identity** - Consistent `RegionId` across all layers
2. **Voronoi-based Topology** - Base tessellation inherited from Build-World
3. **Hierarchical Subdivision** - Multi-scale regions (plate → realm → province)
4. **Boundary Evolution** - Split, merge, and redraw operations
5. **Cross-Layer Alignment** - Same region can have geology, climate, culture data

---

## 2. Core Concepts

### 2.1 The Cell Graph Abstraction

From Build-World RFC-018, all spatial structures are **cell graphs**:

| Structure    | Cell Type | Connectivity      | Regularity |
| ------------ | --------- | ----------------- | ---------- |
| Square Grid  | Square    | D4 (4) or D8 (8)  | Regular    |
| Hex Grid     | Hexagon   | D6 (6)            | Regular    |
| Voronoi Mesh | Polygon   | Variable (avg ~6) | Irregular  |

Sim-World treats **Voronoi as the canonical topology**, with grid overlays for tactical scales.

### 2.2 Region Identity

Every region has a stable, world-unique identifier:

```csharp
/// <summary>
/// Unified region identifier used across all domain layers.
/// Format: "region_{worldId}_{hierarchyPath}"
/// Example: "region_world001_0.3.2" (L0=0, L1=3, L2=2)
/// </summary>
public readonly record struct RegionId(string Value)
{
    public static RegionId Create(string worldId, params int[] hierarchyPath)
    {
        var path = string.Join(".", hierarchyPath);
        return new RegionId($"region_{worldId}_{path}");
    }

    public int Level => Value.Split('.').Length - 1;
    public RegionId? Parent => Level == 0 ? null :
        new RegionId(Value[..Value.LastIndexOf('.')]);
}
```

### 2.3 Hierarchy Levels

> **Scale Examples**: The scales shown below assume an Earth-like world where 1 CLU = 1 km. For other world scales, multiply by the world's `CanonicalScale.LengthInMeters / 1000`.

```
Level 0: World / Tectonic Plates
├── ~100-2000 cells
├── Formed at world genesis
├── Stores: PlateId, Velocity, BoundaryType
└── Scale: continental (~1000+ CLU diameter)

Level 1: Realms / Macro Regions
├── 5-20 child cells per parent
├── Formed during geological stabilization
├── Stores: RealmType, DominantBiome, PrimaryCulture
└── Scale: regional (~100-500 CLU diameter)

Level 2: Provinces / Districts
├── 3-10 child cells per parent
├── Formed as cultures develop
├── Stores: ProvinceType, LocalEconomy, Settlement density
└── Scale: provincial (~10-100 CLU diameter)

Level 3+: Grid/Hex Overlay (tactical)
├── Regular grid over world
├── Each cell assigned to containing Voronoi region
├── Stores: Terrain, Vegetation, Buildings
└── Scale: local (~0.1-10 CLU per cell)
```

---

## 3. Data Model

### 3.1 Region Entity

```csharp
/// <summary>
/// A spatial region in the world. Core entity for all spatial operations.
/// All spatial values (Area, Site coordinates, Vertices) are in canonical units.
/// See RFC-004 §2.7 for CanonicalLength/CanonicalArea definitions.
/// </summary>
public record Region
{
    public required RegionId Id { get; init; }
    public required string WorldId { get; init; }

    // Topology
    public required int Level { get; init; }                 // 0, 1, 2, ...
    public required RegionId? ParentId { get; init; }        // null for L0
    public required List<RegionId> ChildIds { get; init; }   // empty if not subdivided
    public required List<RegionId> NeighborIds { get; init; }

    // Geometry (all in canonical units)
    public required Point2 Site { get; init; }               // Generator/centroid (CLU)
    public required List<Point2> Vertices { get; init; }     // Polygon boundary (CLU)
    public required CanonicalArea Area { get; init; }        // Region area (CLU²)

    // Voronoi Mapping (for L0-L2)
    public List<int>? VoronoiCellIds { get; init; }         // Underlying Voronoi cells

    // Lifecycle
    public required CanonicalTick FormedTick { get; init; }
    public CanonicalTick? DissolvedTick { get; init; }       // null if still exists
    public required RegionStatus Status { get; init; }

    // Classification
    public required RegionType Type { get; init; }
}

public enum RegionStatus { Active, Merged, Split, Dissolved }

public enum RegionType
{
    VoronoiCell,      // Base topology from Voronoi tessellation
    TectonicPlate,    // Geology layer (L0)
    ClimateZone,      // Climate layer
    Biome,            // Species layer
    Realm,            // Political/cultural macro region (L1)
    Province,         // Political sub-region (L2)
    District,         // Local area (L2-L3)
    Watershed,        // Hydrology layer
    GridCell          // Tactical overlay (L3+)
}
```

### 3.2 Polygon Invariants

> **See also**: RFC-019 defines complete polygon specification including validation utilities.

All region polygons (`Region.Vertices`) MUST satisfy these invariants:

| Invariant        | Requirement             | Rationale                                         |
| ---------------- | ----------------------- | ------------------------------------------------- |
| **Winding**      | Counter-clockwise (CCW) | Standard math convention; signed area is positive |
| **Simplicity**   | No self-intersections   | Prevents rendering/area calculation bugs          |
| **Holes**        | Not directly supported  | Use child regions with `RegionType.Hole` instead  |
| **Closure**      | Implicit (first ≠ last) | `[A,B,C]` means triangle, not `[A,B,C,A]`         |
| **Min vertices** | ≥ 3                     | Triangles are smallest valid polygon              |
| **Precision**    | Double-precision floats | Epsilon for comparisons: 1e-9 CLU                 |

**Validation**:

```csharp
/// <summary>
/// Validates a region polygon meets all invariants.
/// </summary>
public static class RegionPolygonValidator
{
    public const double Epsilon = 1e-9;

    public static bool IsValid(IReadOnlyList<Point2> vertices, out string? error)
    {
        error = null;

        if (vertices.Count < 3)
        {
            error = "Polygon must have at least 3 vertices";
            return false;
        }

        if (!IsCounterClockwise(vertices))
        {
            error = "Polygon must be counter-clockwise";
            return false;
        }

        if (!IsSimple(vertices))
        {
            error = "Polygon must not self-intersect";
            return false;
        }

        return true;
    }

    /// <summary>
    /// Signed area: positive = CCW, negative = CW.
    /// </summary>
    public static double SignedArea(IReadOnlyList<Point2> vertices)
    {
        double sum = 0;
        for (int i = 0; i < vertices.Count; i++)
        {
            var j = (i + 1) % vertices.Count;
            sum += (vertices[j].X - vertices[i].X) * (vertices[j].Y + vertices[i].Y);
        }
        return -sum / 2.0;
    }

    public static bool IsCounterClockwise(IReadOnlyList<Point2> vertices)
        => SignedArea(vertices) > 0;

    public static bool IsSimple(IReadOnlyList<Point2> vertices)
    {
        // O(n²) check for non-adjacent edge intersections
        // See RFC-019 for optimized implementation
        var n = vertices.Count;
        for (int i = 0; i < n; i++)
        {
            for (int j = i + 2; j < n; j++)
            {
                if (j == (i + n - 1) % n) continue; // Skip adjacent
                if (EdgesIntersect(vertices[i], vertices[(i+1)%n],
                                   vertices[j], vertices[(j+1)%n]))
                    return false;
            }
        }
        return true;
    }
}
```

**Shared Edges**: Adjacent regions share boundary vertices exactly (within epsilon). When region A and B share edge P1→P2:

- A's vertices include [P1, P2] in CCW order
- B's vertices include [P2, P1] in CCW order (reversed from B's perspective)

### 3.3 Region Boundary (Edge)

```csharp
/// <summary>
/// An edge between two adjacent regions.
/// Stored in ArangoDB edge collection: region_borders
/// All spatial values are in canonical units.
/// </summary>
public record RegionBoundary
{
    public required string Id { get; init; }              // Edge document ID
    public required RegionId FromRegionId { get; init; }
    public required RegionId ToRegionId { get; init; }

    // Geometry (in canonical units)
    public required List<Point2> EdgeVertices { get; init; }  // Polyline (CLU)
    public required CanonicalLength Length { get; init; }     // Edge length (CLU)

    // Classification
    public required BoundaryType Type { get; init; }

    // Lifecycle
    public required CanonicalTick FormedTick { get; init; }
    public CanonicalTick? DissolvedTick { get; init; }
}

public enum BoundaryType
{
    Internal,         // Within same parent
    TectonicDivergent,
    TectonicConvergent,
    TectonicTransform,
    Political,        // State/culture border
    Natural,          // River, mountain range
    Coastline
}
```

### 3.3 ArangoDB Collections

```
Document Collections:
├── regions           # Region entities (all levels)
├── region_snapshots  # Historical region states

Edge Collections:
├── region_borders    # Adjacency relationships
├── region_contains   # Parent → Child hierarchy
├── region_evolved_from  # Split/merge lineage
```

---

## 4. Region Mutation Operations

### 4.1 Region Split

When a region divides (continental rifting, political schism):

```json
{
  "eventType": "RegionSplit",
  "tick": 1800000,
  "domainLayer": "Spatial",
  "entityType": "Region",
  "entityId": "region_world001_0.5",
  "payload": {
    "cause": "ContinentalRifting",
    "parentRegionId": "region_world001_0.5",
    "childRegions": [
      { "id": "region_world001_0.5.0", "name": "Laurasia", "area": 125000 },
      { "id": "region_world001_0.5.1", "name": "Gondwana", "area": 180000 }
    ],
    "boundaryType": "TectonicDivergent",
    "splitAxis": { "x": 0.3, "y": 0.7 }
  }
}
```

**Split Algorithm:**

```csharp
public interface IRegionSplitter
{
    /// <summary>
    /// Split a region into N child regions.
    /// Child sites are generated inside parent polygon.
    /// Children never cross parent boundaries.
    /// </summary>
    SplitResult Split(
        Region parent,
        int childCount,
        SplitStrategy strategy,
        Random rng);
}

public enum SplitStrategy
{
    VoronoiSubdivision,  // Generate child sites, compute clipped Voronoi
    AxisAligned,          // Split along major/minor axis
    RiverBased,           // Split along existing river
    CulturalCenters       // Split around settlement locations
}
```

### 4.2 Region Merge

When regions combine (political unification, lake formation):

```json
{
  "eventType": "RegionMerge",
  "tick": 12500000,
  "domainLayer": "Spatial",
  "entityType": "Region",
  "entityId": "region_world001_1.3.5",
  "payload": {
    "cause": "PoliticalUnification",
    "sourceRegions": ["region_world001_1.3.5", "region_world001_1.3.6"],
    "resultRegion": {
      "id": "region_world001_1.3.5",
      "name": "United Kingdom",
      "area": 45000
    },
    "dissolvedRegion": "region_world001_1.3.6"
  }
}
```

### 4.3 Boundary Change

When borders shift without full split/merge:

```json
{
  "eventType": "BoundaryChange",
  "tick": 3500050,
  "domainLayer": "Spatial",
  "entityType": "RegionBoundary",
  "entityId": "border_coastal_001",
  "payload": {
    "cause": "SeaLevelRise",
    "affectedRegions": ["region_world001_0.12", "region_world001_0.13"],
    "oldBoundary": "LINESTRING(...)",
    "newBoundary": "LINESTRING(...)",
    "areaTransferred": -15000
  }
}
```

---

## 5. Cross-Layer Alignment

### 5.1 The Same Region, Many Attributes

A single `RegionId` can have data in multiple layers:

```
region_world001_1.3.5:
├── Geology: { elevation: 450, rockType: "granite", age: 2500000 }
├── Climate: { avgTemp: 15.2, rainfall: 800, koppen: "Cfb" }
├── Biome: { type: "TemperateForest", biodiversity: 0.7 }
├── Culture: { primaryCulture: "culture_elvish", language: "lang_silvan" }
├── Political: { stateId: "state_woodland_realm", isCapital: false }
└── Settlement: { settlementId: "settlement_rivendell", population: 5000 }
```

### 5.2 Layer-Specific Region Collections

Each layer can store region-specific data:

```csharp
// Geology layer data for a region
public record GeologyRegionData
{
    public required RegionId RegionId { get; init; }
    public required float Elevation { get; init; }
    public required string RockType { get; init; }
    public required float SedimentDepth { get; init; }
    public required CanonicalTick GeologicalAge { get; init; }
}

// Climate layer data for a region
public record ClimateRegionData
{
    public required RegionId RegionId { get; init; }
    public required float AverageTemperature { get; init; }
    public required float AnnualRainfall { get; init; }
    public required string KoppenClassification { get; init; }
}

// Political layer data for a region
public record PoliticalRegionData
{
    public required RegionId RegionId { get; init; }
    public required string? StateId { get; init; }
    public required string? CultureId { get; init; }
    public required bool IsCapitalRegion { get; init; }
    public required int Population { get; init; }
}
```

### 5.3 Querying Across Layers

```aql
// Get all data for a region across layers
LET region = DOCUMENT("regions", "region_world001_1.3.5")
LET geology = FIRST(FOR g IN geology_data FILTER g.regionId == region._key RETURN g)
LET climate = FIRST(FOR c IN climate_data FILTER c.regionId == region._key RETURN c)
LET political = FIRST(FOR p IN political_data FILTER p.regionId == region._key RETURN p)

RETURN {
    region: region,
    geology: geology,
    climate: climate,
    political: political
}
```

---

## 6. Voronoi Integration

### 6.1 Voronoi Cell Mapping

Level 0-2 regions are built on Voronoi tessellation:

```csharp
/// <summary>
/// Maps regions to underlying Voronoi cells.
/// A region may contain multiple Voronoi cells.
/// </summary>
public record RegionVoronoiMapping
{
    public required RegionId RegionId { get; init; }

    /// <summary>
    /// The Voronoi cell IDs that compose this region.
    /// When a region splits, cells are reassigned.
    /// </summary>
    public required List<int> VoronoiCellIds { get; init; }

    /// <summary>
    /// Version tick - when this mapping was last updated.
    /// </summary>
    public required CanonicalTick VersionTick { get; init; }
}
```

### 6.2 Hierarchical Subdivision Algorithm

```csharp
public interface IHierarchicalVoronoiSubdivider
{
    /// <summary>
    /// Subdivide a parent region into child regions using constrained Voronoi.
    /// Child sites are generated inside parent polygon.
    /// Resulting cells are clipped to parent boundary.
    /// </summary>
    SubdivisionResult Subdivide(
        Region parent,
        int targetChildCount,
        SubdivisionParams parameters,
        Random rng);
}

public record SubdivisionParams
{
    /// <summary>
    /// Minimum area for a child region (prevents tiny slivers).
    /// Value is in canonical area units (CLU²).
    /// Default: 100 CLU² (at Earth scale with 1 CLU = 1 km, this is 100 km²).
    /// </summary>
    public CanonicalArea MinChildArea { get; init; } = new(100.0);

    /// <summary>Site placement strategy</summary>
    public SitePlacementStrategy SitePlacement { get; init; } = SitePlacementStrategy.PoissonDisk;

    /// <summary>Whether to use Lloyd relaxation for more even cells</summary>
    public bool UseLloydRelaxation { get; init; } = true;

    /// <summary>Number of Lloyd iterations</summary>
    public int LloydIterations { get; init; } = 3;
}

public enum SitePlacementStrategy
{
    Random,           // Uniform random inside polygon
    PoissonDisk,      // Even spacing via Poisson disk sampling
    FeatureBased,     // Bias toward geographic features (rivers, mountains)
    SettlementBased   // Center on existing settlements
}
```

---

## 7. Graph Queries

### 7.1 Region Ancestry

```aql
// Get full ancestry of a region (back to L0)
FOR v, e, p IN 1..10 OUTBOUND "regions/region_world001_1.3.5" region_contains
  RETURN { region: v, relationship: e }
```

### 7.2 Region Neighbors

```aql
// Get all neighbors of a region
FOR v IN 1 ANY "regions/region_world001_1.3.5" region_borders
  RETURN v
```

### 7.3 Regions Affected by Event

```aql
// Find all regions affected by a geological event
FOR evt IN events
  FILTER evt.eventType == "PlateUplift" AND evt.tick >= @startTick AND evt.tick <= @endTick
  LET affectedRegions = (
    FOR regionId IN evt.payload.affectedRegionIds
      RETURN DOCUMENT("regions", regionId)
  )
  RETURN { event: evt, regions: affectedRegions }
```

---

## 8. Integration with Event Sourcing

All region mutations emit events to the hash chain:

| Event Type        | Trigger                | Payload                    |
| ----------------- | ---------------------- | -------------------------- |
| `RegionFormed`    | Genesis, Subdivision   | parentId, geometry, type   |
| `RegionSplit`     | Rifting, Schism        | parentId, childIds, cause  |
| `RegionMerge`     | Unification, Flooding  | sourceIds, resultId, cause |
| `BoundaryChange`  | Erosion, Sea level     | oldBoundary, newBoundary   |
| `RegionDissolved` | Submersion, Annexation | regionId, cause, successor |

---

## 9. Performance Considerations

### 9.1 Indexing Strategy

```javascript
// ArangoDB index definitions
db.regions.ensureIndex({ type: "persistent", fields: ["worldId", "level"] });
db.regions.ensureIndex({ type: "persistent", fields: ["parentId"] });
db.regions.ensureIndex({
  type: "persistent",
  fields: ["status", "formedTick"],
});
db.regions.ensureIndex({ type: "geo", fields: ["site"], geoJson: false });
```

### 9.2 Caching

- Cache Level 0-1 regions in memory (small count, frequently accessed)
- Lazy-load Level 2+ regions on demand
- Use spatial indexes for point-in-polygon queries

---

## 10. Implementation via Build-World RFC-018

Sim-world's spatial model is **implemented on top of build-world RFC-018: Hierarchical Voronoi Subdivision with Hybrid Grid System**. This section defines the exact mapping between the two systems.

### 10.1 Region ↔ HierarchicalVoronoiCell

Sim-world `Region` entities wrap build-world `HierarchicalVoronoiCell` geometry:

| Sim-World (RFC-008)  | Build-World (RFC-018)              | Notes                               |
| -------------------- | ---------------------------------- | ----------------------------------- |
| `Region`             | `HierarchicalVoronoiCell`          | Sim-world adds history/events       |
| `RegionId`           | `HierarchicalId`                   | `region_{worldId}_{hierarchicalId}` |
| `Region.Site`        | `HierarchicalVoronoiCell.Site`     | Same value (in CLU)                 |
| `Region.Vertices`    | `HierarchicalVoronoiCell.Vertices` | Same values (in CLU)                |
| `Region.Area`        | Computed from vertices             | `CanonicalArea` type                |
| `Region.Level`       | `HierarchicalVoronoiCell.Level`    | 0, 1, 2, ...                        |
| `Region.ParentId`    | `HierarchicalVoronoiCell.ParentId` | Converted to `RegionId`             |
| `Region.NeighborIds` | Graph adjacency                    | From `ICellGraph<T>.GetNeighbors()` |

### 10.2 Hierarchy Level Mapping

```
Build-World Level          Sim-World Region Type       Scale (Earth-like)
──────────────────────────────────────────────────────────────────────────
Level 0                     TectonicPlate / Realm       ~1000+ CLU diameter
Level 1                     Realm / Kingdom             ~100-500 CLU
Level 2                     Province / District         ~10-100 CLU
Level 3+ (Grid Overlay)     GridCell                    ~0.1-10 CLU per cell
```

### 10.3 GridCell ↔ GridOverlayCell

For tactical/detailed scales, sim-world uses build-world's grid overlay:

| Sim-World (RFC-008/012) | Build-World (RFC-018)                    |
| ----------------------- | ---------------------------------------- |
| Grid-based ECS entity   | `GridOverlayCell`                        |
| `GridRef` component     | `GridOverlayCell.Coord`                  |
| `ContainingRegionId`    | `GridOverlayCell.ContainingCellIds`      |
| Terrain/Climate data    | `GridOverlayCell.Properties` (inherited) |

### 10.4 Workflow: Creating Regions from Build-World

```csharp
/// <summary>
/// Creates sim-world Region entities from build-world hierarchical Voronoi.
/// </summary>
public class RegionFactory
{
    private readonly IHierarchicalVoronoiSubdivider _subdivider;
    private readonly string _worldId;

    /// <summary>
    /// Imports a build-world hierarchical level into sim-world regions.
    /// </summary>
    public IReadOnlyList<Region> ImportLevel(
        HierarchicalVoronoiLevel buildWorldLevel,
        CanonicalTick formedTick)
    {
        return buildWorldLevel.Cells.Select(cell => new Region
        {
            Id = RegionId.Create(_worldId, ParseHierarchyPath(cell.HierarchicalId)),
            WorldId = _worldId,
            Level = cell.Level,
            ParentId = cell.ParentId != null
                ? RegionId.Create(_worldId, ParseHierarchyPath(cell.ParentId))
                : null,
            ChildIds = cell.ChildIds
                .Select(id => RegionId.Create(_worldId, ParseHierarchyPath(id)))
                .ToList(),
            NeighborIds = new List<RegionId>(), // Populated from graph
            Site = cell.Site,
            Vertices = cell.Vertices.ToList(),
            Area = new CanonicalArea(ComputePolygonArea(cell.Vertices)),
            VoronoiCellIds = null, // Only for leaf regions mapping to base cells
            FormedTick = formedTick,
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = LevelToRegionType(cell.Level)
        }).ToList();
    }

    private static RegionType LevelToRegionType(int level) => level switch
    {
        0 => RegionType.TectonicPlate,
        1 => RegionType.Realm,
        2 => RegionType.Province,
        _ => RegionType.District
    };
}
```

### 10.5 Spatial Queries Delegation

Sim-world delegates pure geometric queries to build-world:

| Query                               | Delegated To                        |
| ----------------------------------- | ----------------------------------- |
| "Which region contains this point?" | Build-world point-in-polygon        |
| "What are this region's neighbors?" | `ICellGraph<T>.GetNeighbors()`      |
| "Subdivide this region"             | `IHierarchicalVoronoiSubdivider`    |
| "Generate grid for viewport"        | `IHybridGridOverlay.GenerateGrid()` |

Sim-world handles:

| Query                               | Sim-World Responsibility     |
| ----------------------------------- | ---------------------------- |
| "What happened to this region?"     | Event log query              |
| "Who controls this region?"         | Cross-layer attribute lookup |
| "When did this region form?"        | `Region.FormedTick`          |
| "What events affected this region?" | ArangoDB graph traversal     |

### 10.6 Tile Schema & Visualization

Regions are rendered to tiles via the BruTile/MBTiles pipeline (RFC-014 §7):

1. **Canonical Extent** (RFC-004 §2.7.5) defines the world's bounding box in `CanonicalLength` units
2. **WorldTileSchema** (RFC-014 §7.3) maps canonical extent to tile XYZ indices
3. **RegionRenderer** clips and renders region polygons at each zoom level

```
Tile Zoom Level → Region Detail Level Mapping:

  Tile Z0-Z2   ─┬─▶  L0 Regions (tectonic plates, continental masses)
  Tile Z3-Z5   ─┼─▶  L1 Regions (realms, kingdoms)
  Tile Z6-Z8   ─┼─▶  L2 Regions (provinces, biome patches)
  Tile Z9+     ─┴─▶  L3+ Grid cells (tactical scale)
```

This alignment ensures that each tile zoom level renders appropriate region detail.

---

## 11. Summary

RFC-008 establishes:

1. **Unified `RegionId`** - Consistent identity across all layers
2. **Hierarchical structure** - L0 (plates) → L1 (realms) → L2 (provinces) → L3+ (grid)
3. **Voronoi-based topology** - Organic boundaries with constrained subdivision
4. **Mutation operations** - Split, merge, boundary change with full event logging
5. **Cross-layer alignment** - Same region, multiple layer attributes
6. **Graph queries** - Ancestry, neighbors, affected regions
7. **Build-World Integration** - Geometry backed by RFC-018 `HierarchicalVoronoiCell` and `GridOverlayCell`

This forms the spatial foundation for all other domain layers (Geology, Climate, Culture, Species).

---

## Appendix A: Related RFCs

| RFC                     | Relationship                                                                                |
| ----------------------- | ------------------------------------------------------------------------------------------- |
| RFC-001                 | Architecture foundation, unified RegionId concept                                           |
| RFC-002                 | Event sourcing for region mutations                                                         |
| RFC-004                 | Canonical spatial units (CanonicalLength, CanonicalArea, CanonicalScale, CanonicalExtent)   |
| RFC-005                 | Geology/climate layer uses regions                                                          |
| RFC-006                 | Culture/political layer uses regions                                                        |
| RFC-009                 | Snapshots include region state                                                              |
| RFC-012                 | ECS worlds use regions and grid cells                                                       |
| RFC-014                 | Tile rendering pipeline using region polygons                                               |
| **Build-World RFC-018** | **Geometry provider**: Hierarchical Voronoi cells, grid overlay, cell graph abstractions    |
| **Build-World RFC-021** | **Tile caching pattern**: BruTile + MBTiles for visualization (adopted pattern, not LiteDB) |
