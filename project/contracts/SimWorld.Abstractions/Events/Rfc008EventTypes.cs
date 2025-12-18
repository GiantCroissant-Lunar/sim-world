namespace SimWorld.Abstractions.Events;

/// <summary>
/// Standard event type constants for RFC-008 Spatial Model and Region Topology events.
/// These define region mutation operations and spatial changes.
/// </summary>
#pragma warning disable CA1034 // Nested types should not be visible
public static class Rfc008EventTypes
{
    /// <summary>
    /// Spatial domain event types for region mutations.
    /// </summary>
    public static class SpatialDomain
    {
        /// <summary>
        /// A new region is formed (genesis or subdivision).
        /// Domain: Spatial, Entity: Region
        /// </summary>
        public const string RegionFormed = "RegionFormed";

        /// <summary>
        /// A region splits into child regions (rifting, schism).
        /// Domain: Spatial, Entity: Region
        /// </summary>
        public const string RegionSplit = "RegionSplit";

        /// <summary>
        /// Multiple regions merge into one (unification, flooding).
        /// Domain: Spatial, Entity: Region
        /// </summary>
        public const string RegionMerge = "RegionMerge";

        /// <summary>
        /// Boundary between regions changes without full split/merge.
        /// Domain: Spatial, Entity: RegionBoundary
        /// </summary>
        public const string BoundaryChange = "BoundaryChange";

        /// <summary>
        /// A region is dissolved or removed (submersion, annexation).
        /// Domain: Spatial, Entity: Region
        /// </summary>
        public const string RegionDissolved = "RegionDissolved";
    }
}
