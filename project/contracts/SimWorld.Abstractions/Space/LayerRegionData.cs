using SimWorld.Time.Primitives;
using SimWorld.Geology.Abstractions;

namespace SimWorld.Abstractions.Space;

/// <summary>
/// Geology layer attributes for a region (elevation, rock type, etc.).
/// See RFC-008 §5.2 for cross-layer alignment.
/// Note: This differs from SimWorld.Geology.Abstractions.GeologyRegionData which handles Voronoi cell mapping.
/// </summary>
public sealed record GeologyLayerData
{
    /// <summary>
    /// Region identifier this data belongs to.
    /// </summary>
    public required RegionId RegionId { get; init; }

    /// <summary>
    /// Average elevation in canonical length units (CLU).
    /// </summary>
    public required float Elevation { get; init; }

    /// <summary>
    /// Dominant rock type (e.g., "granite", "basalt", "sedimentary").
    /// </summary>
    public required string RockType { get; init; }

    /// <summary>
    /// Sediment depth in canonical length units (CLU).
    /// </summary>
    public float SedimentDepth { get; init; }

    /// <summary>
    /// Geological age of the region formation.
    /// </summary>
    public required CanonicalTick GeologicalAge { get; init; }

    /// <summary>
    /// Tectonic plate ID this region belongs to.
    /// </summary>
    public string? PlateId { get; init; }

    /// <summary>
    /// Whether this region is on a plate boundary.
    /// </summary>
    public bool IsOnPlateBoundary { get; init; }

    /// <summary>
    /// Volcanic activity level (0.0 = none, 1.0 = very active).
    /// </summary>
    public float VolcanicActivity { get; init; }

    /// <summary>
    /// Seismic activity level (0.0 = stable, 1.0 = highly active).
    /// </summary>
    public float SeismicActivity { get; init; }
}

/// <summary>
/// Climate layer attributes for a region.
/// See RFC-008 §5.2 for cross-layer alignment.
/// </summary>
public sealed record ClimateLayerData
{
    /// <summary>
    /// Region identifier this data belongs to.
    /// </summary>
    public required RegionId RegionId { get; init; }

    /// <summary>
    /// Average annual temperature in Celsius.
    /// </summary>
    public required float AverageTemperature { get; init; }

    /// <summary>
    /// Average annual rainfall in millimeters.
    /// </summary>
    public required float AnnualRainfall { get; init; }

    /// <summary>
    /// Köppen climate classification (e.g., "Cfb", "Dfc", "BWh").
    /// </summary>
    public required string KoppenClassification { get; init; }

    /// <summary>
    /// Average humidity percentage (0-100).
    /// </summary>
    public float Humidity { get; init; }

    /// <summary>
    /// Prevailing wind direction in degrees (0-360).
    /// </summary>
    public float PrevailingWindDirection { get; init; }

    /// <summary>
    /// Average wind speed in m/s.
    /// </summary>
    public float AverageWindSpeed { get; init; }

    /// <summary>
    /// Seasonal temperature variation (difference between hottest and coldest month).
    /// </summary>
    public float SeasonalVariation { get; init; }

    /// <summary>
    /// Growing season length in days.
    /// </summary>
    public int GrowingSeasonDays { get; init; }
}

/// <summary>
/// Political layer attributes for a region.
/// See RFC-008 §5.2 for cross-layer alignment.
/// </summary>
public sealed record PoliticalLayerData
{
    /// <summary>
    /// Region identifier this data belongs to.
    /// </summary>
    public required RegionId RegionId { get; init; }

    /// <summary>
    /// State/polity ID that controls this region (null if unclaimed).
    /// </summary>
    public string? StateId { get; init; }

    /// <summary>
    /// Primary culture ID in this region.
    /// </summary>
    public string? CultureId { get; init; }

    /// <summary>
    /// Whether this region contains a capital settlement.
    /// </summary>
    public bool IsCapitalRegion { get; init; }

    /// <summary>
    /// Total population in the region.
    /// </summary>
    public int Population { get; init; }

    /// <summary>
    /// Population density (population per CLU²).
    /// </summary>
    public float PopulationDensity { get; init; }

    /// <summary>
    /// Primary economic activity (e.g., "agriculture", "mining", "trade").
    /// </summary>
    public string? PrimaryEconomy { get; init; }

    /// <summary>
    /// Administrative level (e.g., "province", "district", "territory").
    /// </summary>
    public string? AdministrativeLevel { get; init; }

    /// <summary>
    /// Tick when political control was established.
    /// </summary>
    public CanonicalTick? ControlEstablishedTick { get; init; }
}

/// <summary>
/// Biome/species layer attributes for a region.
/// See RFC-008 §5.2 for cross-layer alignment.
/// </summary>
public sealed record BiomeLayerData
{
    /// <summary>
    /// Region identifier this data belongs to.
    /// </summary>
    public required RegionId RegionId { get; init; }

    /// <summary>
    /// Biome type (e.g., "TemperateForest", "Desert", "Tundra").
    /// </summary>
    public required string BiomeType { get; init; }

    /// <summary>
    /// Biodiversity index (0.0 = barren, 1.0 = highly diverse).
    /// </summary>
    public float Biodiversity { get; init; }

    /// <summary>
    /// Vegetation coverage percentage (0-100).
    /// </summary>
    public float VegetationCoverage { get; init; }

    /// <summary>
    /// Primary vegetation type (e.g., "deciduous", "coniferous", "grassland").
    /// </summary>
    public string? PrimaryVegetation { get; init; }

    /// <summary>
    /// Wildlife density index (0.0 = none, 1.0 = abundant).
    /// </summary>
    public float WildlifeDensity { get; init; }

    /// <summary>
    /// List of notable species IDs present in this region.
    /// </summary>
    public IReadOnlyList<string> NotableSpecies { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Hydrology layer attributes for a region.
/// See RFC-008 §5.2 for cross-layer alignment.
/// </summary>
public sealed record HydrologyLayerData
{
    /// <summary>
    /// Region identifier this data belongs to.
    /// </summary>
    public required RegionId RegionId { get; init; }

    /// <summary>
    /// Watershed ID this region drains to.
    /// </summary>
    public string? WatershedId { get; init; }

    /// <summary>
    /// Major river IDs flowing through this region.
    /// </summary>
    public IReadOnlyList<string> RiverIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Lake IDs within this region.
    /// </summary>
    public IReadOnlyList<string> LakeIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Water table depth in canonical length units (CLU).
    /// </summary>
    public float WaterTableDepth { get; init; }

    /// <summary>
    /// Annual water runoff in cubic CLU.
    /// </summary>
    public float AnnualRunoff { get; init; }

    /// <summary>
    /// Whether this region is coastal.
    /// </summary>
    public bool IsCoastal { get; init; }

    /// <summary>
    /// Whether this region contains wetlands.
    /// </summary>
    public bool HasWetlands { get; init; }
}
