namespace SimWorld.Abstractions.Events;

/// <summary>
/// Standard event type constants for RFC-005 Geology, Climate, and Hydrology events.
/// These complement the existing event types defined in the WorldEvent schema.
/// </summary>
#pragma warning disable CA1034 // Nested types should not be visible
public static class Rfc005EventTypes
{
    /// <summary>
    /// Geology domain event types.
    /// </summary>
    public static class GeologyEvents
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
    }

    /// <summary>
    /// Climate domain event types.
    /// </summary>
    public static class ClimateEvents
    {
        /// <summary>
        /// Ice age beginning triggered by temperature thresholds.
        /// Domain: Climate, Entity: World
        /// </summary>
        public const string IceAgeStart = "IceAgeStart";

        /// <summary>
        /// Ice age ending.
        /// Domain: Climate, Entity: World
        /// </summary>
        public const string IceAgeEnd = "IceAgeEnd";

        /// <summary>
        /// Region shifting from habitable to arid.
        /// Domain: Climate, Entity: Region
        /// </summary>
        public const string Desertification = "Desertification";
    }

    /// <summary>
    /// Hydrology domain event types.
    /// </summary>
    public static class HydrologyEvents
    {
        /// <summary>
        /// Major river avulsion event.
        /// Domain: Hydrology, Entity: River
        /// </summary>
        public const string RiverCourseChange = "RiverCourseChange";

        /// <summary>
        /// Catastrophic dam failure flood.
        /// Domain: Hydrology, Entity: Region
        /// </summary>
        public const string MegaFlood = "MegaFlood";
    }
}
