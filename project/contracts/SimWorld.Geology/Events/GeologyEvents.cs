namespace SimWorld.Geology.Events;

/// <summary>
/// Geology domain event type constants.
/// Defines all domain-specific event types for the Geology domain per RFC-022 domain-sliced organization.
/// </summary>
public static class GeologyEventTypes
{
    /// <summary>
    /// Plate collision creating mountain ranges.
    /// Domain: Geology, Entity: Region
    /// </summary>
    public const string PlateUplift = "PlateUplift";

    /// <summary>
    /// Volcanic eruption at hotspots or divergent boundaries.
    /// Domain: Geology, Entity: TerrainFeature
    /// </summary>
    public const string VolcanicEruption = "VolcanicEruption";

    /// <summary>
    /// Summary of erosion activity over an epoch.
    /// Domain: Geology, Entity: World or Region
    /// </summary>
    public const string ErosionEpochSummary = "ErosionEpochSummary";

    /// <summary>
    /// Heightfield imported from external dataset.
    /// Domain: Geology, Entity: Region
    /// </summary>
    public const string ExternalHeightfieldImported = "ExternalHeightfieldImported";

    /// <summary>
    /// Terrain source configuration changed.
    /// Domain: Geology, Entity: World or Region
    /// </summary>
    public const string TerrainSourceChanged = "TerrainSourceChanged";

    /// <summary>
    /// Terrain source has been set and initialized.
    /// Domain: Geology, Entity: World
    /// </summary>
    public const string TerrainSourceSet = "TerrainSourceSet";

    /// <summary>
    /// Terrain keyframe has been registered for temporal terrain.
    /// Domain: Geology, Entity: TerrainKeyframe
    /// </summary>
    public const string TerrainKeyframeRegistered = "TerrainKeyframeRegistered";

    /// <summary>
    /// Terrain keyframe has been applied during simulation.
    /// Domain: Geology, Entity: TerrainKeyframe
    /// </summary>
    public const string TerrainKeyframeApplied = "TerrainKeyframeApplied";

    /// <summary>
    /// A terrain feature has been formed.
    /// Domain: Geology, Entity: TerrainFeature
    /// </summary>
    public const string TerrainFormed = "TerrainFormed";

    /// <summary>
    /// Earthquake event.
    /// Domain: Geology, Entity: Region
    /// </summary>
    public const string Earthquake = "Earthquake";

    /// <summary>
    /// Tectonic plate movement summary.
    /// Domain: Geology, Entity: Plate
    /// </summary>
    public const string PlateMovementSummary = "PlateMovementSummary";
}

/// <summary>
/// Event payload for plate uplift event.
/// </summary>
public record PlateUpliftPayload
{
    /// <summary>
    /// ID of the affected region.
    /// </summary>
    public required string RegionId { get; init; }

    /// <summary>
    /// Amount of uplift in canonical length units.
    /// </summary>
    public required double UpliftAmount { get; init; }

    /// <summary>
    /// Type of uplift (e.g., "collision", "subduction", "hotspot").
    /// </summary>
    public required string UpliftType { get; init; }

    /// <summary>
    /// IDs of plates involved in the uplift.
    /// </summary>
    public IReadOnlyList<string>? InvolvedPlateIds { get; init; }
}

/// <summary>
/// Event payload for volcanic eruption event.
/// </summary>
public record VolcanicEruptionPayload
{
    /// <summary>
    /// ID of the terrain feature (volcano).
    /// </summary>
    public required string TerrainFeatureId { get; init; }

    /// <summary>
    /// ID of the region containing the volcano.
    /// </summary>
    public required string RegionId { get; init; }

    /// <summary>
    /// Volcanic Explosivity Index (0-8).
    /// </summary>
    public required int VEI { get; init; }

    /// <summary>
    /// Volume of ejected material in cubic kilometers.
    /// </summary>
    public double? EjectaVolume { get; init; }

    /// <summary>
    /// Whether the eruption caused a caldera collapse.
    /// </summary>
    public bool CalderaCollapse { get; init; }
}

/// <summary>
/// Event payload for erosion epoch summary.
/// </summary>
public record ErosionEpochSummaryPayload
{
    /// <summary>
    /// Start tick of the erosion epoch.
    /// </summary>
    public required long StartTick { get; init; }

    /// <summary>
    /// End tick of the erosion epoch.
    /// </summary>
    public required long EndTick { get; init; }

    /// <summary>
    /// Total sediment moved in canonical volume units.
    /// </summary>
    public required double TotalSedimentMoved { get; init; }

    /// <summary>
    /// Average erosion rate across the world.
    /// </summary>
    public required double AverageErosionRate { get; init; }

    /// <summary>
    /// Regions with significant erosion changes.
    /// </summary>
    public IReadOnlyList<string>? SignificantRegionIds { get; init; }
}

/// <summary>
/// Event payload for terrain formed event.
/// </summary>
public record TerrainFormedPayload
{
    /// <summary>
    /// Type of terrain feature formed (e.g., "Mountain", "Valley", "Plateau").
    /// </summary>
    public required string TerrainType { get; init; }

    /// <summary>
    /// Elevation of the terrain feature in canonical units.
    /// </summary>
    public required double Elevation { get; init; }

    /// <summary>
    /// Primordial "true name" assigned at formation.
    /// </summary>
    public required string PrimordialName { get; init; }

    /// <summary>
    /// Semantic meaning of the primordial name.
    /// </summary>
    public required string Meaning { get; init; }

    /// <summary>
    /// Position X coordinate in canonical units.
    /// </summary>
    public required double PositionX { get; init; }

    /// <summary>
    /// Position Y coordinate in canonical units.
    /// </summary>
    public required double PositionY { get; init; }

    /// <summary>
    /// Optional area of the terrain feature in canonical area units.
    /// </summary>
    public double? Area { get; init; }
}

/// <summary>
/// Event payload for terrain source set event.
/// </summary>
public record TerrainSourceSetPayload
{
    /// <summary>
    /// Type of terrain source (e.g., "Procedural", "External", "Keyframed").
    /// </summary>
    public required string SourceKind { get; init; }

    /// <summary>
    /// Resolution of the heightfield grid.
    /// </summary>
    public int? GridResolution { get; init; }

    /// <summary>
    /// Path to external data source if applicable.
    /// </summary>
    public string? ExternalSourcePath { get; init; }
}

/// <summary>
/// Event payload for terrain keyframe registered event.
/// </summary>
public record TerrainKeyframeRegisteredPayload
{
    /// <summary>
    /// ID of the registered keyframe.
    /// </summary>
    public required string KeyframeId { get; init; }

    /// <summary>
    /// Tick at which this keyframe is active.
    /// </summary>
    public required long TargetTick { get; init; }

    /// <summary>
    /// Source kind for this keyframe.
    /// </summary>
    public required string SourceKind { get; init; }

    /// <summary>
    /// Whether this is a fixed anchor keyframe.
    /// </summary>
    public bool IsAnchor { get; init; }
}

/// <summary>
/// Event payload for earthquake event.
/// </summary>
public record EarthquakePayload
{
    /// <summary>
    /// Epicenter region ID.
    /// </summary>
    public required string EpicenterRegionId { get; init; }

    /// <summary>
    /// Magnitude on the Richter scale.
    /// </summary>
    public required double Magnitude { get; init; }

    /// <summary>
    /// Depth of the earthquake in canonical length units.
    /// </summary>
    public double? Depth { get; init; }

    /// <summary>
    /// Regions affected by the earthquake.
    /// </summary>
    public IReadOnlyList<string>? AffectedRegionIds { get; init; }

    /// <summary>
    /// Whether a tsunami was generated.
    /// </summary>
    public bool TsunamiGenerated { get; init; }
}
