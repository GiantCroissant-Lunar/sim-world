using SimWorld.Abstractions.Geology;
using SimWorld.Abstractions.Time;

namespace SimWorld.Abstractions.Geology;

/// <summary>
/// Geology-specific data for a region. Links to Region via RegionId.
/// The Region-to-Voronoi cell mapping is defined in RFC-008.
/// </summary>
/// <remarks>
/// This record connects geology domain data to spatial regions.
/// - VoronoiCellIds: The Voronoi cells that compose this region
/// - When a region splits, cells are reassigned
/// - VersionTick tracks when this mapping was last updated
/// </remarks>
public record GeologyRegionData
{
    /// <summary>
    /// References a Region entity (defined in RFC-008).
    /// </summary>
    public required string RegionId { get; init; }

    /// <summary>
    /// The Voronoi cell IDs that compose this region.
    /// When a region splits, cells are reassigned to child regions.
    /// </summary>
    public required List<int> VoronoiCellIds { get; init; }

    /// <summary>
    /// Version tick - when this mapping was last updated.
    /// Allows tracking region evolution over time.
    /// </summary>
    public required CanonicalTick VersionTick { get; init; }

    /// <summary>
    /// Optional terrain source override for this specific region.
    /// If set, takes precedence over world-level terrain configuration.
    /// Allows per-region control of heightfield sources (e.g., one region uses external DEM while others use procedural).
    /// </summary>
    public TerrainConfig? TerrainSourceOverride { get; init; }
}
