# RFC-018: Canonical Constants & Earth-Scale Defaults

## Status: Draft

## Author: (Planning Document)

## Created: 2024-12-03

## Depends On: RFC-004

---

## 1. Overview

RFC-004 defines **canonical units** (`CanonicalTick`, `CanonicalLength`, `CanonicalArea`, `CanonicalScale`) but does **not** specify:

1. **Earth-scale default constants** - What values to use for Earth-like worlds
2. **Conversion functions** - Standardized mappings between canonical units and real-world units
3. **Domain-specific thresholds** - When do geological, biological, or cultural events trigger?
4. **Standard presets** - Ready-to-use configurations for common world types

This RFC fills that gap, providing the **concrete numbers** needed to implement simulation logic.

> **Important**: These are **recommended defaults**, not requirements. Non-Earth worlds (smaller planets, different physics, fantasy settings) should explicitly override them in `WorldMetadata`. The goal is sane defaults that work out of the box for Earth-like simulations.

---

## 2. Earth-Scale Defaults

### 2.1 Derived Scale Reference

For game designers who want intuitive "felt" scales without computing them:

| Measurement       | Earth Default       | Intuitive Reference                 |
| ----------------- | ------------------- | ----------------------------------- |
| Continent width   | ~3,000-5,000 CLU    | Australia ~4,000 km E-W             |
| Country (large)   | ~500-1,500 CLU      | France ~1,000 km N-S                |
| Country (small)   | ~50-200 CLU         | Switzerland ~200 km E-W             |
| City region       | ~10-50 CLU          | Greater London ~50 km diameter      |
| Walking distance  | 30 CLU/day          | ~30 km, historical infantry march   |
| Plate velocity    | 5 CLU/100k ticks    | ~5 cm/year, Atlantic spreading rate |
| Mountain building | 0.01 CLU/100k ticks | ~1 m/100ky, Himalayan uplift        |

### 2.2 Standard Earth Configuration

```csharp
/// <summary>
/// Standard Earth-like world configuration.
/// Use as default for most worlds.
/// These are RECOMMENDED DEFAULTS - override in WorldMetadata for non-Earth worlds.
/// </summary>
public static class EarthDefaults
{
    // ─────────────────────────────────────────────────────────
    // SPATIAL CONSTANTS (in Canonical Length Units)
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// 1 CLU = 1 kilometer for Earth-scale worlds.
    /// </summary>
    public const double MetersPerClu = 1000.0;

    /// <summary>
    /// Earth radius in CLU (~6,371 km).
    /// </summary>
    public const double WorldRadiusClu = 6371.0;

    /// <summary>
    /// Earth circumference in CLU (~40,075 km).
    /// </summary>
    public const double WorldCircumferenceClu = 40075.0;

    /// <summary>
    /// Earth surface area in CLU² (~510 million km²).
    /// </summary>
    public const double WorldSurfaceAreaClu2 = 510_100_000.0;

    /// <summary>
    /// Earth surface gravity in m/s².
    /// </summary>
    public const double GravityMps2 = 9.81;

    // ─────────────────────────────────────────────────────────
    // TEMPORAL CONSTANTS
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Standard tick rates by simulation phase.
    /// </summary>
    public static class TickRates
    {
        /// <summary>1 tick = 100,000 years (plate tectonics, mountain building).</summary>
        public const long GeologicalTickYears = 100_000;

        /// <summary>1 tick = 10,000 years (speciation, climate cycles).</summary>
        public const long BiologicalTickYears = 10_000;

        /// <summary>1 tick = 100 years (cultural drift, settlement growth).</summary>
        public const long CulturalTickYears = 100;

        /// <summary>1 tick = 10 years (political events, wars).</summary>
        public const long PoliticalTickYears = 10;

        /// <summary>1 tick = 1 year (detailed historical simulation).</summary>
        public const long HistoricalTickYears = 1;
    }

    // ─────────────────────────────────────────────────────────
    // GEOLOGY THRESHOLDS
    // ─────────────────────────────────────────────────────────

    public static class Geology
    {
        /// <summary>Sea level elevation (0 CLU = sea level).</summary>
        public const double SeaLevelClu = 0.0;

        /// <summary>Maximum mountain height in CLU (~9 km, Everest).</summary>
        public const double MaxMountainHeightClu = 9.0;

        /// <summary>Maximum ocean depth in CLU (~11 km, Mariana Trench).</summary>
        public const double MaxOceanDepthClu = -11.0;

        /// <summary>Average land elevation in CLU (~0.84 km).</summary>
        public const double AvgLandElevationClu = 0.84;

        /// <summary>Average ocean depth in CLU (~3.7 km).</summary>
        public const double AvgOceanDepthClu = -3.7;

        /// <summary>Plate velocity in CLU/tick for geological phase (~5 cm/year).</summary>
        public const double PlateVelocityCluPerTick = 0.005;

        /// <summary>Erosion cell size for GPU simulation (0.5 CLU = 500m).</summary>
        public const double ErosionCellSizeClu = 0.5;

        /// <summary>Minimum elevation change to trigger erosion event (5% of local relief).</summary>
        public const double ErosionEventThreshold = 0.05;

        /// <summary>Default erosion epoch summary interval in ticks.</summary>
        public const int ErosionEpochIntervalTicks = 100;
    }

    // ─────────────────────────────────────────────────────────
    // CLIMATE THRESHOLDS
    // ─────────────────────────────────────────────────────────

    public static class Climate
    {
        /// <summary>Global average temperature in °C.</summary>
        public const double GlobalAvgTempC = 14.0;

        /// <summary>Temperature change threshold for climate event (°C).</summary>
        public const double TempChangeEventThresholdC = 2.0;

        /// <summary>Rainfall change threshold for climate event (mm/year).</summary>
        public const double RainfallChangeEventThresholdMm = 100.0;

        /// <summary>Ice age global temperature anomaly (°C below average).</summary>
        public const double IceAgeTempAnomalyC = -5.0;

        /// <summary>Desert rainfall threshold (mm/year).</summary>
        public const double DesertRainfallThresholdMm = 250.0;

        /// <summary>Tropical temperature threshold (°C average).</summary>
        public const double TropicalTempThresholdC = 20.0;

        /// <summary>Climate zone recompute interval in ticks.</summary>
        public const int ClimateRecomputeIntervalTicks = 10;
    }

    // ─────────────────────────────────────────────────────────
    // SETTLEMENT & CULTURE THRESHOLDS
    // ─────────────────────────────────────────────────────────

    public static class Settlement
    {
        /// <summary>Minimum distance between major settlements (10 CLU = 10 km).</summary>
        public const double MinTownSpacingClu = 10.0;

        /// <summary>Default region radius for cultural zones (50 CLU = 50 km).</summary>
        public const double DefaultRegionRadiusClu = 50.0;

        /// <summary>Maximum walkable distance per day (30 CLU = 30 km).</summary>
        public const double DailyWalkDistanceClu = 30.0;

        /// <summary>Population density threshold for "urban" (per CLU²).</summary>
        public const double UrbanDensityPerClu2 = 1000.0;

        /// <summary>Village initial population.</summary>
        public const int VillageInitialPop = 100;

        /// <summary>Town population threshold.</summary>
        public const int TownPopThreshold = 5000;

        /// <summary>City population threshold.</summary>
        public const int CityPopThreshold = 50000;
    }

    // ─────────────────────────────────────────────────────────
    // LANGUAGE THRESHOLDS
    // ─────────────────────────────────────────────────────────

    public static class Language
    {
        /// <summary>Ticks before dialect becomes distinct language (cultural phase).</summary>
        public const int LanguageSplitTicksThreshold = 2000;

        /// <summary>Geographic distance (CLU) causing language divergence.</summary>
        public const double LanguageDivergenceDistanceClu = 500.0;

        /// <summary>Minimum lexemes for a viable language.</summary>
        public const int MinimumLexemeCount = 500;

        /// <summary>Sound change probability per tick (cultural phase).</summary>
        public const double SoundChangeProbabilityPerTick = 0.01;
    }

    // ─────────────────────────────────────────────────────────
    // SPECIES THRESHOLDS
    // ─────────────────────────────────────────────────────────

    public static class Species
    {
        /// <summary>Ticks for speciation event (biological phase).</summary>
        public const int SpeciationTicksThreshold = 100;

        /// <summary>Population threshold for extinction risk.</summary>
        public const int ExtinctionRiskPopulation = 1000;

        /// <summary>Critical population (below = extinction imminent).</summary>
        public const int CriticalPopulation = 100;

        /// <summary>Minimum viable population for recovery.</summary>
        public const int MinViablePopulation = 500;

        /// <summary>Migration rate per tick (fraction of population).</summary>
        public const double MigrationRatePerTick = 0.01;
    }
}
```

### 2.3 Alternative Scale Presets

```csharp
/// <summary>
/// Scale presets for different world types.
/// </summary>
public static class WorldScalePresets
{
    /// <summary>
    /// Earth-like planetary scale (1 CLU = 1 km).
    /// </summary>
    public static readonly CanonicalScale EarthLike = new()
    {
        LengthInMeters = 1000.0,
        WorldRadius = new CanonicalLength(6371.0),
        GravityInMetersPerSecondSquared = 9.81,
        WorldExtent = CanonicalExtent.Centered(6371.0)
    };

    /// <summary>
    /// Regional map scale (1 CLU = 100 m).
    /// Good for detailed terrain and tactical views.
    /// </summary>
    public static readonly CanonicalScale Regional = new()
    {
        LengthInMeters = 100.0,
        WorldRadius = new CanonicalLength(63710.0),
        GravityInMetersPerSecondSquared = 9.81,
        WorldExtent = CanonicalExtent.Centered(1000.0) // 100 km region
    };

    /// <summary>
    /// Continental map scale (1 CLU = 10 km).
    /// Good for high-level strategic views.
    /// </summary>
    public static readonly CanonicalScale Continental = new()
    {
        LengthInMeters = 10000.0,
        WorldRadius = new CanonicalLength(637.1),
        GravityInMetersPerSecondSquared = 9.81,
        WorldExtent = CanonicalExtent.Centered(637.1)
    };

    /// <summary>
    /// Small fantasy world (1 CLU = 1 km, but smaller radius).
    /// ~1000 km radius planet.
    /// </summary>
    public static readonly CanonicalScale SmallWorld = new()
    {
        LengthInMeters = 1000.0,
        WorldRadius = new CanonicalLength(1000.0),
        GravityInMetersPerSecondSquared = 4.0, // Lower gravity
        WorldExtent = CanonicalExtent.Centered(1000.0)
    };

    /// <summary>
    /// Large fantasy world (1 CLU = 1 km, larger radius).
    /// ~20,000 km radius planet.
    /// </summary>
    public static readonly CanonicalScale LargeWorld = new()
    {
        LengthInMeters = 1000.0,
        WorldRadius = new CanonicalLength(20000.0),
        GravityInMetersPerSecondSquared = 15.0, // Higher gravity
        WorldExtent = CanonicalExtent.Centered(20000.0)
    };
}
```

---

## 3. Conversion Utilities

### 3.1 Time Conversions

```csharp
/// <summary>
/// Converts between canonical ticks and real-world time units.
/// </summary>
public static class CanonicalTimeConversions
{
    /// <summary>
    /// Convert ticks to years based on current simulation phase.
    /// </summary>
    public static double TicksToYears(long ticks, SimulationPhase phase)
    {
        var yearsPerTick = phase switch
        {
            SimulationPhase.Geological => EarthDefaults.TickRates.GeologicalTickYears,
            SimulationPhase.Biological => EarthDefaults.TickRates.BiologicalTickYears,
            SimulationPhase.Cultural => EarthDefaults.TickRates.CulturalTickYears,
            SimulationPhase.Political => EarthDefaults.TickRates.PoliticalTickYears,
            SimulationPhase.Historical => EarthDefaults.TickRates.HistoricalTickYears,
            _ => 1
        };
        return ticks * yearsPerTick;
    }

    /// <summary>
    /// Convert years to ticks based on current simulation phase.
    /// </summary>
    public static long YearsToTicks(double years, SimulationPhase phase)
    {
        var yearsPerTick = phase switch
        {
            SimulationPhase.Geological => EarthDefaults.TickRates.GeologicalTickYears,
            SimulationPhase.Biological => EarthDefaults.TickRates.BiologicalTickYears,
            SimulationPhase.Cultural => EarthDefaults.TickRates.CulturalTickYears,
            SimulationPhase.Political => EarthDefaults.TickRates.PoliticalTickYears,
            SimulationPhase.Historical => EarthDefaults.TickRates.HistoricalTickYears,
            _ => 1
        };
        return (long)(years / yearsPerTick);
    }

    /// <summary>
    /// Format tick as human-readable geological time.
    /// </summary>
    public static string FormatGeologicalTime(long tick)
    {
        var years = tick * EarthDefaults.TickRates.GeologicalTickYears;
        return years switch
        {
            >= 1_000_000_000 => $"{years / 1_000_000_000.0:F1} billion years",
            >= 1_000_000 => $"{years / 1_000_000.0:F1} million years",
            >= 1_000 => $"{years / 1_000.0:F1} thousand years",
            _ => $"{years} years"
        };
    }
}
```

### 3.2 Spatial Conversions

```csharp
/// <summary>
/// Extension methods for converting between canonical units and real-world measurements.
/// </summary>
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
    /// Convert square kilometers to canonical area.
    /// </summary>
    public static CanonicalArea FromSquareKilometers(double squareKilometers, CanonicalScale scale)
    {
        var metersPerClu = scale.LengthInMeters;
        var km2PerClu2 = (metersPerClu * metersPerClu) / 1_000_000.0;
        return new CanonicalArea(squareKilometers / km2PerClu2);
    }

    /// <summary>
    /// Convert canonical length to kilometers for display.
    /// </summary>
    public static double ToKilometers(this CanonicalLength length, CanonicalScale scale)
        => length.ToMeters(scale) / 1000.0;

    /// <summary>
    /// Convert kilometers to canonical length.
    /// </summary>
    public static CanonicalLength FromKilometers(double kilometers, CanonicalScale scale)
        => FromMeters(kilometers * 1000.0, scale);

    /// <summary>
    /// Convert lat/lon to canonical coordinates (for Earth-like worlds).
    /// Assumes equirectangular projection centered at (0,0).
    /// </summary>
    public static (double x, double y) LatLonToClu(
        double lat, double lon, CanonicalScale scale)
    {
        var radiusClu = scale.WorldRadius.Value;
        var x = lon * Math.PI / 180.0 * radiusClu;
        var y = lat * Math.PI / 180.0 * radiusClu;
        return (x, y);
    }

    /// <summary>
    /// Convert canonical coordinates to lat/lon (for Earth-like worlds).
    /// </summary>
    public static (double lat, double lon) CluToLatLon(
        double x, double y, CanonicalScale scale)
    {
        var radiusClu = scale.WorldRadius.Value;
        var lon = x / radiusClu * 180.0 / Math.PI;
        var lat = y / radiusClu * 180.0 / Math.PI;
        return (lat, lon);
    }
}
```

---

## 4. Domain-Specific Constants

### 4.1 Biome Thresholds (Köppen Classification)

```csharp
/// <summary>
/// Köppen climate classification thresholds.
/// </summary>
public static class KoppenThresholds
{
    // Temperature thresholds (°C)
    public const double HotMonthThreshold = 10.0;
    public const double ColdMonthThreshold = -3.0;
    public const double TropicalMinTemp = 18.0;
    public const double PolarMaxTemp = 10.0;

    // Precipitation thresholds (mm/year)
    public const double AridThresholdMm = 250.0;
    public const double SemiAridThresholdMm = 500.0;

    /// <summary>
    /// Determine Köppen classification from temperature and rainfall.
    /// </summary>
    public static string Classify(double avgTempC, double annualRainfallMm, double tempRangeC)
    {
        // A: Tropical (coldest month ≥ 18°C)
        if (avgTempC >= TropicalMinTemp)
        {
            if (annualRainfallMm >= 2000) return "Af"; // Rainforest
            if (annualRainfallMm >= 1000) return "Am"; // Monsoon
            return "Aw"; // Savanna
        }

        // B: Arid
        if (annualRainfallMm < AridThresholdMm)
        {
            if (avgTempC >= 18) return "BWh"; // Hot desert
            return "BWk"; // Cold desert
        }
        if (annualRainfallMm < SemiAridThresholdMm)
        {
            if (avgTempC >= 18) return "BSh"; // Hot steppe
            return "BSk"; // Cold steppe
        }

        // E: Polar (warmest month < 10°C)
        if (avgTempC + tempRangeC / 2 < PolarMaxTemp)
        {
            if (avgTempC + tempRangeC / 2 < 0) return "EF"; // Ice cap
            return "ET"; // Tundra
        }

        // C: Temperate (coldest month > -3°C)
        if (avgTempC - tempRangeC / 2 > ColdMonthThreshold)
        {
            if (annualRainfallMm >= 1000) return "Cfa"; // Humid subtropical
            return "Cfb"; // Oceanic
        }

        // D: Continental (coldest month ≤ -3°C)
        if (avgTempC - tempRangeC / 2 <= ColdMonthThreshold)
        {
            if (annualRainfallMm >= 600) return "Dfa"; // Hot-summer humid
            return "Dfb"; // Warm-summer humid
        }

        return "Cfb"; // Default to temperate oceanic
    }
}
```

### 4.2 Plate Tectonics Constants

```csharp
/// <summary>
/// Plate tectonics simulation constants.
/// </summary>
public static class TectonicsConstants
{
    /// <summary>
    /// Oceanic crust density (kg/m³).
    /// </summary>
    public const double OceanicCrustDensity = 3000.0;

    /// <summary>
    /// Continental crust density (kg/m³).
    /// </summary>
    public const double ContinentalCrustDensity = 2700.0;

    /// <summary>
    /// Mantle density (kg/m³).
    /// </summary>
    public const double MantleDensity = 3300.0;

    /// <summary>
    /// Average plate velocity in mm/year (real-world reference).
    /// </summary>
    public const double AvgPlateVelocityMmYear = 50.0;

    /// <summary>
    /// Collision uplift rate in m/100ky.
    /// </summary>
    public const double CollisionUpliftRate = 100.0;

    /// <summary>
    /// Subduction rate in mm/year.
    /// </summary>
    public const double SubductionRate = 50.0;

    /// <summary>
    /// Rift spreading rate in mm/year.
    /// </summary>
    public const double RiftSpreadingRate = 25.0;

    /// <summary>
    /// Volcanic hotspot radius in CLU.
    /// </summary>
    public const double HotspotRadiusClu = 100.0;
}
```

---

## 5. JSON Schema Definitions

### 5.1 Canonical Scale Schema (Updated)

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
      "description": "Length of 1 canonical length unit in meters",
      "default": 1000.0
    },
    "worldRadius": {
      "type": "number",
      "exclusiveMinimum": 0,
      "description": "World radius in canonical length units",
      "default": 6371.0
    },
    "gravityInMetersPerSecondSquared": {
      "type": ["number", "null"],
      "exclusiveMinimum": 0,
      "description": "Surface gravity in m/s² (optional)",
      "default": 9.81
    },
    "worldExtent": {
      "$ref": "canonical-extent.schema.json",
      "description": "Bounding box for tile rendering"
    }
  }
}
```

### 5.2 Simulation Phase Configuration Schema

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://sim-world.local/schemas/simulation-phase-config.schema.json",
  "title": "SimulationPhaseConfig",
  "type": "object",
  "required": ["phase", "tickYears"],
  "properties": {
    "phase": {
      "type": "string",
      "enum": [
        "Geological",
        "Biological",
        "Cultural",
        "Political",
        "Historical"
      ]
    },
    "tickYears": {
      "type": "integer",
      "minimum": 1,
      "description": "Real-world years per tick in this phase"
    },
    "eventThresholds": {
      "type": "object",
      "additionalProperties": {
        "type": "number"
      },
      "description": "Domain-specific thresholds for event emission"
    }
  }
}
```

---

## 6. Integration Notes

### 6.1 Where Constants Are Used

| Constant Category     | Used By                                                          |
| --------------------- | ---------------------------------------------------------------- |
| Spatial scales        | RFC-008 (Regions), RFC-012 (ECS), RFC-013 (GPU), RFC-014 (Tiles) |
| Time scales           | RFC-002 (Events), RFC-004 (Ticks), RFC-009 (Snapshots)           |
| Geology thresholds    | RFC-005 (Geology), RFC-015 (Terrain Keyframes)                   |
| Climate thresholds    | RFC-005 (Climate), RFC-017 (Telemetry)                           |
| Settlement thresholds | RFC-006 (Culture/Politics)                                       |
| Language thresholds   | RFC-003 (Language), RFC-016 (Tracery)                            |
| Species thresholds    | RFC-007 (Species)                                                |

### 6.2 Relationship to RFC-014 (Avalonia Host)

The `IWorldStateReader` now exposes constants for UI display through the following implemented methods:

```csharp
public interface IWorldStateReader
{
    // ... existing methods ...

    /// <summary>
    /// Get the canonical scale for coordinate/distance display.
    /// </summary>
    /// <param name="worldId">The world identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The canonical scale for the specified world.</returns>
    Task<CanonicalScale> GetWorldScaleAsync(string worldId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get current simulation phase for tick interpretation.
    /// </summary>
    /// <param name="worldId">The world identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The current simulation phase for the specified world.</returns>
    Task<SimulationPhase> GetCurrentPhaseAsync(string worldId, CancellationToken cancellationToken = default);
}
```

**Implementation Notes:**

- These methods are now fully implemented in `SimWorld.Abstractions.Readers.IWorldStateReader`
- They provide UI-facing access to canonical scale and simulation phase information
- The methods support multi-world scenarios through the `worldId` parameter
- Proper async/cancellation support is included for responsive UI applications
- Return types use the canonical constants defined in this RFC (CanonicalScale, SimulationPhase)

**Usage Examples:**

```csharp
// Get current world scale for UI display
var scale = await worldStateReader.GetWorldScaleAsync(worldId);
var metersPerClu = scale.LengthInMeters;
var worldRadius = scale.WorldRadius.Value;

// Get current simulation phase for tick interpretation
var phase = await worldStateReader.GetCurrentPhaseAsync(worldId);
var yearsPerTick = phase switch
{
    SimulationPhase.Geological => EarthDefaults.TickRates.GeologicalTickYears,
    // ... other phases ...
};
```

---

## 7. Open Questions

1. **Variable tick rates**: Should tick rate change automatically during phase transitions, or require explicit configuration?

2. **Multi-scale worlds**: How to handle worlds that span multiple scales (e.g., detailed region within larger world)?

3. **Non-Earth physics**: How to parameterize constants for fundamentally different worlds (lower gravity, different chemistry)?

---

## Appendix A: Quick Reference Card

| Measurement     | Earth Default | Unit      |
| --------------- | ------------- | --------- |
| 1 CLU           | 1 km          | Length    |
| World radius    | 6,371 CLU     | Length    |
| Sea level       | 0 CLU         | Elevation |
| Max mountain    | 9 CLU         | Elevation |
| Max ocean depth | -11 CLU       | Elevation |
| Town spacing    | 10 CLU        | Distance  |
| Daily walk      | 30 CLU        | Distance  |
| Geological tick | 100,000 years | Time      |
| Cultural tick   | 100 years     | Time      |
| Historical tick | 1 year        | Time      |

---

## Related RFCs

| RFC     | Relationship                                            |
| ------- | ------------------------------------------------------- |
| RFC-004 | Defines canonical unit types (this RFC provides values) |
| RFC-005 | Uses geology/climate constants                          |
| RFC-008 | Uses spatial scale for region sizing                    |
| RFC-012 | Uses constants for ECS world configuration              |
| RFC-014 | Uses constants for UI display                           |
