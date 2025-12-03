# RFC-004: Canonical Time, Space & Primordial Language

## Status: Draft

## Author: (Planning Document)

## Created: 2024-12-01

## Updated: 2024-12-02 (Added Canonical Space/Scale)

## Depends On: RFC-001, RFC-002

---

## 1. Overview

This RFC defines three foundational concepts for Sim-World:

1. **Canonical Time** - The absolute, monotonic time that drives all evolution
2. **Canonical Space** - The unified spatial unit for all distances, areas, and heights
3. **Primordial Language** - The meta-language that exists before cultures, providing "true names"

These concepts separate the **simulation substrate** from **cultural constructs**.

> **Design Principle**: Just as calendars are cultural projections of canonical ticks, maps and legends are cultural projections of canonical spatial units. The simulation operates in abstract units; real-world interpretations are per-world mappings.

---

## 2. Canonical Time

### 2.1 Design Principle

> **Time exists before calendars. Calendars are cultural inventions that map canonical time to human-meaningful periods.**

The simulation runs on **ticks** - an absolute, monotonic counter that:

- Starts at 0 (world genesis)
- Increments uniformly
- Is independent of any calendar system
- Drives ALL world evolution

### 2.2 Tick Semantics

```
Tick 0          → World Genesis
Tick 1-1M       → Geological formation (no life)
Tick 1M-10M     → Species evolution (no sentience)
Tick 10M+       → Cultures emerge, calendars invented
```

The **tick rate** can represent different real-time scales:

- 1 tick = 1,000 years (geological scale)
- 1 tick = 1 year (cultural scale)
- 1 tick = 1 day (detailed simulation)

But the tick itself is **unitless** - it's just an ordering.

### 2.3 Data Model

```csharp
/// <summary>
/// Canonical time - the absolute simulation clock.
/// All events, changes, and evolution are indexed by tick.
/// </summary>
/// <remarks>
/// <b>Wire/Storage Format</b>: In storage (ArangoDB) and wire formats (JSON),
/// canonical time is represented as a <c>long</c> integer field named <c>tick</c>.
/// This is identical to <c>CanonicalTick.Value</c> in code.
/// See RFC-002 WorldEvent schema where <c>tick</c> is the serialized form.
/// </remarks>
public readonly record struct CanonicalTick(long Value) : IComparable<CanonicalTick>
{
    public static readonly CanonicalTick Genesis = new(0);

    public CanonicalTick Next() => new(Value + 1);
    public CanonicalTick Add(long delta) => new(Value + delta);

    public int CompareTo(CanonicalTick other) => Value.CompareTo(other.Value);

    public static bool operator <(CanonicalTick a, CanonicalTick b) => a.Value < b.Value;
    public static bool operator >(CanonicalTick a, CanonicalTick b) => a.Value > b.Value;
    // ... other operators
}
```

### 2.4 Calendars as Projections

Calendars are **cultural constructs** that project canonical ticks onto named periods:

```csharp
public interface ICalendar
{
    /// <summary>
    /// The tick when this calendar was invented/adopted.
    /// </summary>
    CanonicalTick OriginTick { get; }

    /// <summary>
    /// The culture that created this calendar.
    /// </summary>
    string? CultureId { get; }

    /// <summary>
    /// Convert a canonical tick to a calendar date string.
    /// Returns null if tick is before calendar origin.
    /// </summary>
    string? FormatDate(CanonicalTick tick);

    /// <summary>
    /// Parse a calendar date string to canonical tick.
    /// </summary>
    CanonicalTick? ParseDate(string dateString);
}

// Example: Elvish calendar invented at tick 10,500,000
public class ElvishCalendar : ICalendar
{
    public CanonicalTick OriginTick => new(10_500_000);
    public string? CultureId => "culture_elvish_highborn";

    public string? FormatDate(CanonicalTick tick)
    {
        if (tick < OriginTick) return null; // Before calendar existed

        var yearsSinceOrigin = tick.Value - OriginTick.Value;
        var age = yearsSinceOrigin / 3000;
        var yearInAge = yearsSinceOrigin % 3000;

        return $"Year {yearInAge} of the {OrdinalAge(age)} Age";
    }
}
```

### 2.5.1 Calendar Definition Schema

For complex calendar systems (Mayan long-count, lunisolar, etc.), we use a JSON-driven definition:

```csharp
/// <summary>
/// JSON-driven calendar definition supporting complex calendar systems.
/// </summary>
public record CalendarDefinition
{
    public required string Id { get; init; }           // "calendar_elvish"
    public required string Name { get; init; }         // "Elvish Reckoning"
    public required string? CultureId { get; init; }   // Owning culture
    public required CanonicalTick OriginTick { get; init; }  // When calendar starts

    /// <summary>
    /// Named eras with start ticks. Eras can reset year counting.
    /// </summary>
    public required List<CalendarEra> Eras { get; init; }

    /// <summary>
    /// Cyclical periods (e.g., Mayan b'ak'tun, Chinese 60-year cycle).
    /// </summary>
    public List<CalendarCycle>? Cycles { get; init; }

    /// <summary>
    /// Leap rules for intercalation.
    /// </summary>
    public LeapRules? LeapRules { get; init; }

    /// <summary>
    /// How years overflow at era boundaries.
    /// </summary>
    public EraOverflowBehavior OverflowBehavior { get; init; }
}

public record CalendarEra(
    string Name,              // "First Age", "Era of the Sun"
    CanonicalTick StartTick,  // When era begins
    bool ResetsYearCount      // Does year reset to 1 at era start?
);

public record CalendarCycle(
    string Name,              // "Katun", "Cycle"
    int Length,               // Length in base units (years, days)
    string Unit,              // "years", "days"
    bool NestedIn             // Part of larger cycle hierarchy?
);

public record LeapRules(
    int BaseYearLength,       // Days in normal year
    List<LeapRule> Rules      // When to add leap days
);

public record LeapRule(
    int Frequency,            // Every N years
    int Offset,               // Starting from year M
    int DaysAdded,            // How many days to add
    string? Exception         // Exception rule (e.g., "except centuries not divisible by 400")
);

public enum EraOverflowBehavior
{
    ContinueCounting,    // Year 3001 of First Age = Year 1 of Second Age
    ResetToOne,          // Era change resets to Year 1
    NegativeYears        // Allow "Year -50 of Second Age" (before era officially starts)
}
```

### 2.5 Multiple Calendar Coexistence

At any given tick, multiple calendars may be active:

```
Tick 15,000,000:
├── Canonical: Tick 15,000,000
├── Elvish Calendar: "Year 1500 of the Second Age"
├── Dwarven Calendar: "Year of the Iron Crown, 847"
├── Human Calendar: "1247 After Founding"
└── (Ancient calendars may be extinct but still calculable)
```

### 2.6 Events Reference Canonical Time

All `WorldEvent` records use canonical ticks, never calendar dates:

```json
{
  "eventType": "SettlementFounded",
  "tick": 12500000, // ← Canonical time
  "payload": {
    "settlementId": "settlement_riverdale",
    "foundedBy": "culture_human_river",
    "localDate": "Year 47 of King Aldric" // ← Optional: cultural reference
  }
}
```

---

## 2.7 Canonical Space & Scale

### 2.7.1 Design Principle

> **Space exists before maps. Maps are cultural inventions that project canonical spatial units to human-meaningful measurements.**

Just as time has a canonical representation (ticks) with cultural projections (calendars), space has a canonical representation (canonical length units) with cultural projections (maps, legends, measurement systems).

### 2.7.2 The Problem

Without canonical spatial units:

- Distance constraints ("towns 10km apart") are ad-hoc and inconsistent
- Importing real-world data requires custom scaling each time
- Regions might accidentally represent wildly different real scales between worlds
- Erosion/climate tuning can't be meaningfully transferred ("does this make sense for a 1,000km-wide map or a 50km region?")

### 2.7.3 CanonicalLength Type

```csharp
/// <summary>
/// Canonical length unit for Sim-World.
/// This is the only "official" distance unit inside the simulation.
/// Real-world mappings (e.g., meters, kilometers) are defined per world.
/// </summary>
/// <remarks>
/// <b>Wire/Storage Format</b>: In storage (ArangoDB) and wire formats (JSON),
/// canonical length is represented as a <c>double</c> field named <c>length</c>,
/// <c>radius</c>, <c>elevation</c>, <c>distance</c>, etc.
/// This is identical to <c>CanonicalLength.Value</c> in code.
/// </remarks>
public readonly record struct CanonicalLength(double Value)
    : IComparable<CanonicalLength>
{
    public static readonly CanonicalLength Zero = new(0);

    public CanonicalLength Add(CanonicalLength other) => new(Value + other.Value);
    public CanonicalLength Subtract(CanonicalLength other) => new(Value - other.Value);
    public CanonicalLength Scale(double factor) => new(Value * factor);

    public int CompareTo(CanonicalLength other) => Value.CompareTo(other.Value);

    public static bool operator <(CanonicalLength a, CanonicalLength b) => a.Value < b.Value;
    public static bool operator >(CanonicalLength a, CanonicalLength b) => a.Value > b.Value;
    public static bool operator <=(CanonicalLength a, CanonicalLength b) => a.Value <= b.Value;
    public static bool operator >=(CanonicalLength a, CanonicalLength b) => a.Value >= b.Value;

    public static CanonicalLength operator +(CanonicalLength a, CanonicalLength b) => a.Add(b);
    public static CanonicalLength operator -(CanonicalLength a, CanonicalLength b) => a.Subtract(b);
    public static CanonicalLength operator *(CanonicalLength a, double factor) => a.Scale(factor);
}
```

### 2.7.4 Derived Types: Area

```csharp
/// <summary>
/// Canonical area unit for Sim-World (derived from CanonicalLength).
/// </summary>
public readonly record struct CanonicalArea(double Value)
{
    public static readonly CanonicalArea Zero = new(0);

    public static CanonicalArea FromSquare(CanonicalLength side)
        => new(side.Value * side.Value);

    public static CanonicalArea FromRectangle(CanonicalLength width, CanonicalLength height)
        => new(width.Value * height.Value);

    public CanonicalLength ToEquivalentSquareSide()
        => new(Math.Sqrt(Value));
}
```

### 2.7.5 Per-World Scale Mapping

Each world defines how canonical units map to real-world measurements:

```csharp
/// <summary>
/// Defines how canonical spatial units map to real-world measurements.
/// Stored in WorldMetadata and used for import/export/display.
/// </summary>
public record CanonicalScale
{
    /// <summary>
    /// Length of 1 canonical length unit (CLU) in meters.
    /// Example: 1000.0 means 1 CLU = 1 kilometer.
    /// </summary>
    public required double LengthInMeters { get; init; }

    /// <summary>
    /// Approximate radius of this world in canonical units.
    /// Useful for converting lat/lon or Earth-sized assumptions.
    /// Example: 6371.0 for Earth-like world where 1 CLU = 1 km.
    /// </summary>
    public required CanonicalLength WorldRadius { get; init; }

    /// <summary>
    /// Optional: average surface gravity in m/s², if needed for physics.
    /// Earth = 9.81 m/s².
    /// </summary>
    public double? GravityInMetersPerSecondSquared { get; init; }

    /// <summary>
    /// Optional: world surface area in canonical area units.
    /// Derived from WorldRadius if not specified.
    /// </summary>
    public CanonicalArea? SurfaceArea { get; init; }

    /// <summary>
    /// Canonical extent of the world for tile schema mapping.
    /// Defines the bounding box in canonical units.
    /// Used by BruTile to map world coordinates to tile XYZ indices.
    /// </summary>
    public required CanonicalExtent WorldExtent { get; init; }
}

/// <summary>
/// Bounding box in canonical units, used for tile schema mapping.
/// </summary>
public readonly record struct CanonicalExtent(
    double MinX,
    double MinY,
    double MaxX,
    double MaxY
)
{
    public double Width => MaxX - MinX;
    public double Height => MaxY - MinY;

    /// <summary>Standard unit square extent (0,0) to (1,1).</summary>
    public static readonly CanonicalExtent UnitSquare = new(0, 0, 1, 1);

    /// <summary>Centered extent from (-R,-R) to (R,R).</summary>
    public static CanonicalExtent Centered(double radius) =>
        new(-radius, -radius, radius, radius);
}
```

### 2.7.6 Tile Schema Mapping

The `CanonicalExtent` enables BruTile to generate tiles over the fantasy world:

```csharp
/// <summary>
/// Custom tile schema for a sim-world world.
/// Maps canonical world coordinates to BruTile XYZ tile indices.
/// </summary>
public class WorldTileSchema : ITileSchema
{
    private readonly CanonicalExtent _worldExtent;
    private readonly int _tileSize;
    private readonly int _maxZoom;

    public WorldTileSchema(
        CanonicalExtent worldExtent,
        int tileSize = 256,
        int maxZoom = 10)
    {
        _worldExtent = worldExtent;
        _tileSize = tileSize;
        _maxZoom = maxZoom;

        // BruTile requires extent in its coordinate system
        Extent = new Extent(
            worldExtent.MinX,
            worldExtent.MinY,
            worldExtent.MaxX,
            worldExtent.MaxY);
    }

    public Extent Extent { get; }
    public string Name => "SimWorld";
    public string Format => "png";
    public string Srs => "SIMWORLD:1";  // Custom SRS for fantasy world

    // ... resolution and tile calculation methods
}
```

> **Note**: Unlike Earth maps (EPSG:3857), sim-world uses a custom "projection" that directly maps canonical coordinates to a tile grid. This avoids unnecessary spherical projection math for flat fantasy maps.

### 2.7.6a Earth-like Defaults Quick Reference

> **Complete constants**: See **RFC-018** for comprehensive Earth-scale defaults, domain-specific thresholds, conversion utilities, and world presets.

For convenience, here are the key Earth-like defaults:

| Measurement         | Earth Default  | Unit      | Notes                               |
| ------------------- | -------------- | --------- | ----------------------------------- |
| **1 CLU**           | 1 km           | Length    | Standard Earth-like scale           |
| **World radius**    | 6,371 CLU      | Length    | Earth's radius                      |
| **Sea level**       | 0 CLU          | Elevation | Reference datum                     |
| **Max mountain**    | 9 CLU          | Elevation | ~Everest                            |
| **Max ocean**       | -11 CLU        | Elevation | ~Mariana Trench                     |
| **Plate velocity**  | 0.005 CLU/tick | Velocity  | ~5 cm/year at geological tick rate  |
| **Geological tick** | 100,000 years  | Time      | Plate tectonics scale               |
| **Biological tick** | 10,000 years   | Time      | Speciation scale                    |
| **Cultural tick**   | 100 years      | Time      | Settlement/language drift           |
| **Historical tick** | 1 year         | Time      | Detailed historical                 |
| **Town spacing**    | 10 CLU         | Distance  | Minimum major settlement separation |
| **Daily walk**      | 30 CLU         | Distance  | Human travel constraint             |

**Tick rate selection** depends on simulation phase:

```csharp
public enum SimulationPhase
{
    Geological,   // 1 tick = 100,000 years (plate tectonics)
    Biological,   // 1 tick = 10,000 years (speciation)
    Cultural,     // 1 tick = 100 years (cultural drift)
    Political,    // 1 tick = 10 years (political events)
    Historical    // 1 tick = 1 year (detailed)
}
```

**See RFC-018** for:

- Complete `EarthDefaults` static class with all constants
- `WorldScalePresets` (EarthLike, SmallWorld, Regional, Continental)
- Köppen climate classification thresholds
- Plate tectonics constants (densities, rates)
- Settlement, language, and species thresholds
- Full conversion utility implementations

````

### 2.7.6 Example Configurations

**Earth-like World (1 CLU = 1 km)**:
```json
{
  "canonicalScale": {
    "lengthInMeters": 1000.0,
    "worldRadius": 6371.0,
    "gravityInMetersPerSecondSquared": 9.81
  }
}
````

**High-Detail Regional Map (1 CLU = 100 m)**:

```json
{
  "canonicalScale": {
    "lengthInMeters": 100.0,
    "worldRadius": 63710.0,
    "gravityInMetersPerSecondSquared": 9.81
  }
}
```

**Coarse Continental View (1 CLU = 10 km)**:

```json
{
  "canonicalScale": {
    "lengthInMeters": 10000.0,
    "worldRadius": 637.1,
    "gravityInMetersPerSecondSquared": 9.81
  }
}
```

### 2.7.7 Conversion Utilities

```csharp
public static class CanonicalScaleExtensions
{
    /// <summary>
    /// Convert canonical length to meters using world scale.
    /// </summary>
    public static double ToMeters(this CanonicalLength length, CanonicalScale scale)
        => length.Value * scale.LengthInMeters;

    /// <summary>
    /// Convert meters to canonical length using world scale.
    /// </summary>
    public static CanonicalLength FromMeters(double meters, CanonicalScale scale)
        => new(meters / scale.LengthInMeters);

    /// <summary>
    /// Convert canonical area to square meters.
    /// </summary>
    public static double ToSquareMeters(this CanonicalArea area, CanonicalScale scale)
        => area.Value * scale.LengthInMeters * scale.LengthInMeters;

    /// <summary>
    /// Convert canonical area to square kilometers.
    /// </summary>
    public static double ToSquareKilometers(this CanonicalArea area, CanonicalScale scale)
        => area.ToSquareMeters(scale) / 1_000_000.0;

    /// <summary>
    /// Convert canonical length to kilometers for display.
    /// </summary>
    public static double ToKilometers(this CanonicalLength length, CanonicalScale scale)
        => length.ToMeters(scale) / 1000.0;
}
```

### 2.7.8 Usage in Domain Rules

All internal simulation rules use canonical units:

```csharp
public static class SettlementRules
{
    /// <summary>
    /// Minimum distance between major settlements in canonical units.
    /// At Earth scale (1 CLU = 1 km), this is ~10 km.
    /// </summary>
    public static readonly CanonicalLength MinTownSpacing = new(10.0);

    /// <summary>
    /// Typical region radius for cultural zones.
    /// At Earth scale, this is ~50 km.
    /// </summary>
    public static readonly CanonicalLength DefaultRegionRadius = new(50.0);

    /// <summary>
    /// Default grid cell size for tactical overlays.
    /// At Earth scale, this is ~1 km per cell.
    /// </summary>
    public static readonly CanonicalLength DefaultGridCellSize = new(1.0);
}

public static class GeologyRules
{
    /// <summary>
    /// Erosion simulation cell size.
    /// At Earth scale, this is ~500 meters.
    /// </summary>
    public static readonly CanonicalLength ErosionCellSize = new(0.5);

    /// <summary>
    /// Maximum mountain height (extreme peaks like Everest).
    /// At Earth scale, this is ~9 km.
    /// </summary>
    public static readonly CanonicalLength MaxMountainHeight = new(9.0);
}
```

### 2.7.9 Importing Real-World Data

With canonical scale defined, importing real-world data becomes straightforward:

```csharp
public class RealWorldImporter
{
    private readonly CanonicalScale _scale;

    public RealWorldImporter(CanonicalScale scale)
    {
        _scale = scale;
    }

    /// <summary>
    /// Import elevation data (meters) to canonical units.
    /// </summary>
    public CanonicalLength ImportElevation(double metersAboveSeaLevel)
        => CanonicalScaleExtensions.FromMeters(metersAboveSeaLevel, _scale);

    /// <summary>
    /// Import distance (kilometers) to canonical units.
    /// </summary>
    public CanonicalLength ImportDistanceKm(double kilometers)
        => CanonicalScaleExtensions.FromMeters(kilometers * 1000.0, _scale);

    /// <summary>
    /// Import area (square kilometers) to canonical units.
    /// </summary>
    public CanonicalArea ImportAreaKm2(double squareKilometers)
    {
        var metersPerClu = _scale.LengthInMeters;
        var km2PerClu2 = (metersPerClu * metersPerClu) / 1_000_000.0;
        return new CanonicalArea(squareKilometers / km2PerClu2);
    }
}
```

### 2.7.10 Schema Addition: WorldMetadata

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://sim-world.local/schemas/canonical-scale.schema.json",
  "title": "CanonicalScale",
  "type": "object",
  "required": ["lengthInMeters", "worldRadius"],
  "properties": {
    "lengthInMeters": {
      "type": "number",
      "exclusiveMinimum": 0,
      "description": "Length of 1 canonical length unit in meters"
    },
    "worldRadius": {
      "type": "number",
      "exclusiveMinimum": 0,
      "description": "World radius in canonical length units"
    },
    "gravityInMetersPerSecondSquared": {
      "type": ["number", "null"],
      "exclusiveMinimum": 0,
      "description": "Surface gravity in m/s² (optional)"
    },
    "surfaceArea": {
      "type": ["number", "null"],
      "exclusiveMinimum": 0,
      "description": "Surface area in canonical area units (optional, derived from radius if not specified)"
    }
  }
}
```

### 2.7.11 Integration with Build-World

**Build-world RFC-018** defines world coordinates for Voronoi cells, grid overlays, and all spatial structures. To ensure consistency:

> **Rule**: All build-world world coordinates and lengths are interpreted as **CanonicalLength** units in sim-world.

This means:

| Build-World Concept                | Sim-World Interpretation            |
| ---------------------------------- | ----------------------------------- |
| `Point2<double>.X/Y`               | Position in canonical length units  |
| `ICell.Position`                   | Cell center in CLU                  |
| `ICell.Area`                       | Cell area in CLU² (`CanonicalArea`) |
| `CellEdge.Length`                  | Edge length in CLU                  |
| `HierarchicalVoronoiCell.Vertices` | Polygon vertices in CLU             |
| `GridOverlayCell.WorldCenter`      | Grid cell center in CLU             |

**Bridge Code:**

```csharp
/// <summary>
/// Converts build-world spatial values to sim-world canonical types.
/// </summary>
public static class BuildWorldBridge
{
    public static CanonicalLength ToCanonicalLength(double buildWorldValue)
        => new(buildWorldValue);

    public static CanonicalArea ToCanonicalArea(double buildWorldArea)
        => new(buildWorldArea);

    /// <summary>
    /// Converts a build-world HierarchicalVoronoiCell to sim-world Region geometry.
    /// </summary>
    public static RegionGeometry ToRegionGeometry(
        HierarchicalVoronoiCell cell,
        string worldId)
    {
        return new RegionGeometry
        {
            RegionId = RegionId.Create(worldId, cell.HierarchicalId),
            Site = cell.Site,
            Vertices = cell.Vertices,
            Area = new CanonicalArea(ComputePolygonArea(cell.Vertices)),
            Level = cell.Level,
            ParentId = cell.ParentId != null
                ? RegionId.Create(worldId, cell.ParentId)
                : null
        };
    }
}
```

This ensures a **single coherent scale** across:

- Voronoi cells (build-world)
- Region entities (sim-world)
- Grid overlays (build-world)
- Physical ECS world (sim-world)
- Erosion, climate, settlement rules (both)

---

## 3. Primordial Language

### 3.1 Design Principle

> **The world has a language before any culture exists. All cultural languages are derived echoes of this primordial tongue.**

The **Primordial Language** (working names: "True Speech", "Ur-Tongue", "Divine Language") is:

- Created at tick 0 (or can be considered eternal)
- Not spoken by any mortal culture
- Contains the "true names" of all things
- The etymological root of all cultural languages

### 3.2 Philosophical Basis

This concept draws from:

- **Tolkien's Valarin** - Language of the Valar (gods)
- **Plato's Forms** - True essences behind appearances
- **Kabbalistic "Lashon HaKodesh"** - Divine language of creation
- **True Name magic** - Knowing something's true name grants power

### 3.3 Practical Benefits

| Benefit                | Explanation                                                                       |
| ---------------------- | --------------------------------------------------------------------------------- |
| **Consistent naming**  | Mountains, rivers, species have stable "true names" before any culture names them |
| **Etymology tracking** | All words trace back to Primordial roots                                          |
| **Pre-cultural lore**  | World history can be narrated before cultures exist                               |
| **Magic system hook**  | "True names" can be a gameplay/lore element                                       |
| **Translation anchor** | Different cultures' words map to same Primordial concept                          |

### 3.4 Data Model

```csharp
/// <summary>
/// A word in the Primordial Language - the "true name" of a concept.
/// </summary>
public record PrimordialLexeme
{
    public required string Id { get; init; }           // "prim_water_001"

    /// <summary>
    /// The true phonological form in Primordial.
    /// This is the "root" from which all cultural words derive.
    /// </summary>
    public required string TrueForm { get; init; }     // "lîn" (with diacritics)

    /// <summary>
    /// The semantic meaning (English gloss for our reference).
    /// </summary>
    public required string Meaning { get; init; }      // "flowing water, river"

    /// <summary>
    /// Semantic field for categorization.
    /// </summary>
    public required SemanticField Field { get; init; } // WATER

    /// <summary>
    /// Tick when this concept was "named" (usually 0 for core vocabulary).
    /// </summary>
    public required CanonicalTick CreatedTick { get; init; }

    /// <summary>
    /// Whether this is a compound derived from other Primordial roots.
    /// </summary>
    public List<string>? CompoundOf { get; init; }
}
```

### 3.5 Cultural Language Derivation

When a culture's language forms, it "hears" Primordial imperfectly:

```
PRIMORDIAL: "lîn" (flowing water)
    │
    ├── Proto-Elvish (tick 10.5M): "lina" (initial borrowing)
    │   │
    │   ├── Classical Elvish: "lin" (vowel shortening)
    │   │   │
    │   │   └── Modern Elvish: "linvaar" (compound: lin + vaar "great")
    │   │
    │   └── Silvan Elvish: "lena" (vowel shift e←i)
    │
    └── Proto-Dwarven (tick 11M): "luhn" (different hearing)
        │
        └── Mountain Dwarven: "lun" (simplification)
```

### 3.6 Primordial Phonology

The Primordial Language has a **rich but coherent phoneme inventory** - it is not simply "all possible sounds", but rather a self-consistent phonological system from which cultural languages derive subsets:

```csharp
public static class PrimordialPhonology
{
    /*
     * DESIGN PRINCIPLE:
     * Primordial is NOT a concatenation of all possible phonemes.
     * It is a maximally-rich but INTERNALLY CONSISTENT system.
     *
     * Constraints:
     * 1. Phonemes must be articulatorily distinct
     * 2. The system must be typologically plausible
     * 3. Cultural languages are SUBSETS of this inventory
     * 4. No phoneme exists that couldn't be produced by a humanoid vocal tract
     */

    // Core consonants (24 - rich but realistic)
    public static readonly string[] Consonants = new[]
    {
        // Stops (voiceless/voiced pairs)
        "p", "b", "t", "d", "k", "g", "ʔ",
        // Fricatives (common cross-linguistically)
        "f", "v", "s", "z", "ʃ", "h",
        // Nasals
        "m", "n", "ŋ",
        // Liquids
        "l", "r",
        // Glides
        "w", "j",
        // Extended (for diversity, but not "everything")
        "θ", "x", "ɾ"
    };

    // Core vowels (10 - five qualities with length distinction)
    public static readonly string[] Vowels = new[]
    {
        "a", "e", "i", "o", "u",       // Short vowels
        "ā", "ē", "ī", "ō", "ū"        // Long vowels (marked with macron)
    };

    // Diphthongs (6 - common falling diphthongs)
    public static readonly string[] Diphthongs = new[]
    {
        "ai", "au", "ei", "eu", "oi", "ou"
    };

    /// <summary>
    /// Generate a subset phonology for a cultural language.
    /// Cultural languages "hear" Primordial imperfectly.
    /// </summary>
    public static PhonemeInventory DeriveSubset(float complexity, Random rng)
    {
        // Higher complexity = more phonemes retained
        var consonantCount = (int)(Consonants.Length * complexity);
        var vowelCount = (int)(Vowels.Length * complexity);

        return new PhonemeInventory(
            Consonants.OrderBy(_ => rng.Next()).Take(consonantCount).ToList(),
            Vowels.OrderBy(_ => rng.Next()).Take(vowelCount).ToList(),
            complexity > 0.7 ? Diphthongs.ToList() : new List<string>()
        );
    }
}
```

### 3.7 True Names for World Features

Every generated terrain feature gets a Primordial name at creation:

```csharp
public class TerrainFeature
{
    public required string Id { get; init; }
    public required TerrainType Type { get; init; }
    public required CanonicalTick FormedTick { get; init; }

    /// <summary>
    /// The Primordial "true name" of this feature.
    /// Generated when the feature forms, before any culture.
    /// </summary>
    public required string PrimordialName { get; init; }  // "Kâroth-lîn" (Great River Mountain)

    /// <summary>
    /// Cultural names given by different peoples.
    /// Key = cultureId, Value = local name
    /// </summary>
    public Dictionary<string, string> CulturalNames { get; init; } = new();
}
```

### 3.8 Primordial Name Generation

```csharp
public interface IPrimordialNameGenerator
{
    /// <summary>
    /// Generate a Primordial true name for a concept.
    /// </summary>
    string GenerateTrueName(SemanticField field, params string[] modifiers);

    /// <summary>
    /// Generate a true name for a terrain feature based on its properties.
    /// </summary>
    string GenerateTerrainName(TerrainFeature feature);

    /// <summary>
    /// Generate a true name for a species based on its traits.
    /// </summary>
    string GenerateSpeciesName(Species species);
}

public class PrimordialNameGenerator : IPrimordialNameGenerator
{
    private readonly Dictionary<SemanticField, List<string>> _roots;

    public string GenerateTerrainName(TerrainFeature feature)
    {
        // Compose from Primordial roots based on feature properties
        var parts = new List<string>();

        if (feature.Elevation > 2000)
            parts.Add(GetRoot(SemanticField.EARTH, "high")); // "kâr"

        if (feature.HasRiver)
            parts.Add(GetRoot(SemanticField.WATER, "flowing")); // "lîn"

        if (feature.IsVolcanic)
            parts.Add(GetRoot(SemanticField.FIRE, "burning")); // "ûr"

        return string.Join("-", parts);  // "Kâr-lîn" (High River)
    }
}
```

### 3.9 Query: Etymology to Primordial Root

```aql
// Given a Modern Elvish word, trace to Primordial root
LET modernWord = DOCUMENT("lexemes", "lex_linvaar_modern_elvish")

FOR ancestor, edge, path IN 1..20 OUTBOUND modernWord derived_from
    LET isPrimordial = ancestor.languageId == "primordial"
    RETURN {
        form: ancestor.protoForm,
        language: DOCUMENT("languages", ancestor.languageId).name,
        soundChange: edge.soundChangeApplied,
        isPrimordial: isPrimordial
    }

// Result:
// { form: "linvaar", language: "Modern Elvish", soundChange: null, isPrimordial: false }
// { form: "lin", language: "Classical Elvish", soundChange: "compound-split", isPrimordial: false }
// { form: "lina", language: "Proto-Elvish", soundChange: "a-loss", isPrimordial: false }
// { form: "lîn", language: "Primordial", soundChange: "initial-borrowing", isPrimordial: true }
```

---

## 4. Integration: Time + Space + Primordial Language

### 4.1 World Genesis Event

The genesis event includes canonical scale configuration:

```json
{
  "id": "evt_genesis_001",
  "worldId": "world_001",
  "tick": 0,
  "eventType": "Genesis",
  "domainLayer": "World",
  "entityType": "World",
  "entityId": "world_001",
  "payload": {
    "seed": 12345678901234567890,
    "primordialVocabularySize": 500,
    "canonicalScale": {
      "lengthInMeters": 1000.0,
      "worldRadius": 6371.0,
      "gravityInMetersPerSecondSquared": 9.81
    },
    "parameters": {
      "plateCount": 8,
      "simulationScale": "geological"
    }
  },
  "previousHash": null,
  "hash": "abc123..."
}
```

### 4.2 Terrain Formation (Pre-Cultural)

```json
{
  "eventType": "TerrainFormed",
  "tick": 500000,
  "domainLayer": "Geology",
  "entityType": "TerrainFeature",
  "entityId": "terrain_mountain_001",
  "payload": {
    "type": "Mountain",
    "elevation": 4500,
    "primordialName": "Kâroth-ûr",
    "meaning": "Great Fire Mountain (volcano)",
    "position": { "x": 145.3, "y": 67.2 }
  }
}
```

Note: No culture exists at tick 500,000, but the mountain already has its "true name".

### 4.3 Culture Discovers Feature

```json
{
  "eventType": "FeatureNamed",
  "tick": 11000000,
  "domainLayer": "Culture",
  "entityType": "TerrainFeature",
  "entityId": "terrain_mountain_001",
  "payload": {
    "cultureId": "culture_elvish_highborn",
    "culturalName": "Orodruin",
    "derivedFrom": "Kâroth-ûr → Elvish phonology",
    "localMeaning": "Mountain of Fire"
  }
}
```

---

## 5. Schema Updates

### 5.1 WorldMetadata Schema (with CanonicalScale)

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://sim-world.local/schemas/world-metadata.schema.json",
  "title": "WorldMetadata",
  "type": "object",
  "required": ["id", "name", "seed", "canonicalScale"],
  "properties": {
    "id": { "type": "string" },
    "name": { "type": "string" },
    "seed": { "type": "integer" },
    "canonicalScale": { "$ref": "canonical-scale.schema.json" },
    "createdTick": { "type": "integer", "minimum": 0 },
    "currentTick": { "type": "integer", "minimum": 0 }
  }
}
```

### 5.2 WorldEvent Schema Addition

```json
{
  "properties": {
    "tick": {
      "type": "integer",
      "minimum": 0,
      "description": "Canonical simulation tick (not calendar time)"
    },
    "calendarReferences": {
      "type": ["object", "null"],
      "description": "Optional cultural calendar representations",
      "additionalProperties": {
        "type": "string"
      }
    }
  }
}
```

### 5.2 New Collection: `primordial_lexemes`

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://sim-world.local/schemas/primordial-lexeme.schema.json",
  "title": "PrimordialLexeme",
  "type": "object",
  "required": ["id", "trueForm", "meaning", "semanticField", "createdTick"],
  "properties": {
    "id": { "type": "string" },
    "trueForm": {
      "type": "string",
      "description": "The 'true name' in Primordial phonology"
    },
    "meaning": { "type": "string" },
    "semanticField": { "type": "string" },
    "createdTick": { "type": "integer" },
    "compoundOf": {
      "type": ["array", "null"],
      "items": { "type": "string" }
    }
  }
}
```

---

## 6. Implications

### 6.1 For World Building

- Every mountain, river, species has a name from tick 0
- Cultures "discover" these names, filtered through their phonology
- Different cultures may have wildly different names for the same feature
- Scholars/mages might seek "true names" for power
- Worlds can represent any scale from a single region to an entire planet
- Real-world data can be imported with explicit scale mapping

### 6.2 For Language Evolution

- All etymology traces to Primordial roots
- Sound changes are transformations from Primordial
- Loanwords can be traced through Primordial connections
- "Cognates" across language families share Primordial ancestors

### 6.3 For Magic/Lore Systems

- Knowing a thing's "true name" could grant power
- Ancient languages are "closer" to Primordial
- Lost knowledge = lost connection to true names
- Divine beings speak Primordial directly

---

## 7. Summary

| Concept                 | Description                                                     |
| ----------------------- | --------------------------------------------------------------- |
| **Canonical Tick**      | Absolute simulation time, drives all evolution                  |
| **Canonical Length**    | Absolute spatial unit for distances, heights, radii             |
| **Canonical Area**      | Derived from length (length²), for region sizes                 |
| **Canonical Scale**     | Per-world mapping of canonical units to real-world measurements |
| **Calendar**            | Cultural projection of ticks to named periods                   |
| **Map/Legend**          | Cultural projection of canonical space to local measurements    |
| **Primordial Language** | Meta-language existing from tick 0, source of all words         |
| **True Name**           | Primordial name of any entity, exists before cultural naming    |
| **Cultural Language**   | Derived from Primordial via sound changes + imperfect hearing   |

This design:

- Separates simulation substrate from cultural constructs
- Provides consistent naming before cultures exist
- Enables deep etymology tracking
- Opens magic/lore possibilities
- Keeps hash-chain as the primary traceability mechanism
- Enables consistent spatial reasoning across all domain layers
- Allows importing/exporting real-world data with explicit scale mapping
- Supports worlds of any scale (region to planet) with the same rules

---

_This RFC refines the philosophical foundation. Implementation details in RFC-001, RFC-002, RFC-003._
