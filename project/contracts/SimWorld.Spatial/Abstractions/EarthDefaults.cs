using System;

namespace SimWorld.Spatial.Abstractions;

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
#pragma warning disable CA1034 // Nested types should not be visible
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

    public static class GeologyDefaults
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

    public static class ClimateDefaults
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

    public static class SettlementDefaults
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

    public static class LanguageDefaults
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

    public static class SpeciesDefaults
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
