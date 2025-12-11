namespace SimWorld.Hydrology.Events;

/// <summary>
/// Hydrology domain event type constants.
/// Defines all domain-specific event types for the Hydrology domain per RFC-022 domain-sliced organization.
/// </summary>
public static class HydrologyEventTypes
{
    /// <summary>
    /// Major river avulsion event (course change).
    /// Domain: Hydrology, Entity: River
    /// </summary>
    public const string RiverCourseChange = "RiverCourseChange";

    /// <summary>
    /// Catastrophic dam failure flood.
    /// Domain: Hydrology, Entity: Region
    /// </summary>
    public const string MegaFlood = "MegaFlood";

    /// <summary>
    /// New river system formed.
    /// Domain: Hydrology, Entity: River
    /// </summary>
    public const string RiverFormed = "RiverFormed";

    /// <summary>
    /// River dried up or disappeared.
    /// Domain: Hydrology, Entity: River
    /// </summary>
    public const string RiverDried = "RiverDried";

    /// <summary>
    /// Lake formed.
    /// Domain: Hydrology, Entity: Lake
    /// </summary>
    public const string LakeFormed = "LakeFormed";

    /// <summary>
    /// Lake dried up.
    /// Domain: Hydrology, Entity: Lake
    /// </summary>
    public const string LakeDried = "LakeDried";

    /// <summary>
    /// Sea level changed.
    /// Domain: Hydrology, Entity: World
    /// </summary>
    public const string SeaLevelChange = "SeaLevelChange";

    /// <summary>
    /// Glacial lake outburst flood.
    /// Domain: Hydrology, Entity: Region
    /// </summary>
    public const string GlacialOutburstFlood = "GlacialOutburstFlood";

    /// <summary>
    /// Aquifer level changed significantly.
    /// Domain: Hydrology, Entity: Region
    /// </summary>
    public const string AquiferLevelChange = "AquiferLevelChange";
}

/// <summary>
/// Event payload for river course change event.
/// </summary>
public record RiverCourseChangePayload
{
    /// <summary>
    /// ID of the river.
    /// </summary>
    public required string RiverId { get; init; }

    /// <summary>
    /// Previous course region IDs.
    /// </summary>
    public required IReadOnlyList<string> PreviousCourseRegionIds { get; init; }

    /// <summary>
    /// New course region IDs.
    /// </summary>
    public required IReadOnlyList<string> NewCourseRegionIds { get; init; }

    /// <summary>
    /// Cause of the course change (e.g., "erosion", "earthquake", "uplift").
    /// </summary>
    public string? Cause { get; init; }
}

/// <summary>
/// Event payload for mega flood event.
/// </summary>
public record MegaFloodPayload
{
    /// <summary>
    /// ID of the primary affected region.
    /// </summary>
    public required string RegionId { get; init; }

    /// <summary>
    /// All regions affected by the flood.
    /// </summary>
    public required IReadOnlyList<string> AffectedRegionIds { get; init; }

    /// <summary>
    /// Cause of the flood (e.g., "dam_failure", "glacial_outburst", "tsunami").
    /// </summary>
    public required string Cause { get; init; }

    /// <summary>
    /// Volume of water released in canonical volume units.
    /// </summary>
    public double? WaterVolume { get; init; }

    /// <summary>
    /// Maximum flood depth in canonical length units.
    /// </summary>
    public double? MaxDepth { get; init; }
}

/// <summary>
/// Event payload for river formed event.
/// </summary>
public record RiverFormedPayload
{
    /// <summary>
    /// ID of the new river.
    /// </summary>
    public required string RiverId { get; init; }

    /// <summary>
    /// Primordial name assigned at formation.
    /// </summary>
    public required string PrimordialName { get; init; }

    /// <summary>
    /// Meaning of the primordial name.
    /// </summary>
    public required string Meaning { get; init; }

    /// <summary>
    /// Source region ID.
    /// </summary>
    public required string SourceRegionId { get; init; }

    /// <summary>
    /// Mouth region ID (where river terminates).
    /// </summary>
    public required string MouthRegionId { get; init; }

    /// <summary>
    /// Length of the river in canonical length units.
    /// </summary>
    public double? Length { get; init; }
}

/// <summary>
/// Event payload for lake formed event.
/// </summary>
public record LakeFormedPayload
{
    /// <summary>
    /// ID of the new lake.
    /// </summary>
    public required string LakeId { get; init; }

    /// <summary>
    /// Primordial name assigned at formation.
    /// </summary>
    public required string PrimordialName { get; init; }

    /// <summary>
    /// Meaning of the primordial name.
    /// </summary>
    public required string Meaning { get; init; }

    /// <summary>
    /// Region ID where the lake is located.
    /// </summary>
    public required string RegionId { get; init; }

    /// <summary>
    /// Surface area of the lake in canonical area units.
    /// </summary>
    public double? SurfaceArea { get; init; }

    /// <summary>
    /// Maximum depth in canonical length units.
    /// </summary>
    public double? MaxDepth { get; init; }

    /// <summary>
    /// Type of lake (e.g., "glacial", "volcanic", "tectonic", "oxbow").
    /// </summary>
    public string? LakeType { get; init; }
}

/// <summary>
/// Event payload for sea level change event.
/// </summary>
public record SeaLevelChangePayload
{
    /// <summary>
    /// Previous sea level in canonical length units.
    /// </summary>
    public required double PreviousLevel { get; init; }

    /// <summary>
    /// New sea level in canonical length units.
    /// </summary>
    public required double NewLevel { get; init; }

    /// <summary>
    /// Cause of the change (e.g., "glacial_melt", "glacial_advance", "tectonic").
    /// </summary>
    public required string Cause { get; init; }

    /// <summary>
    /// Regions newly submerged.
    /// </summary>
    public IReadOnlyList<string>? NewlySubmergedRegionIds { get; init; }

    /// <summary>
    /// Regions newly exposed.
    /// </summary>
    public IReadOnlyList<string>? NewlyExposedRegionIds { get; init; }
}
