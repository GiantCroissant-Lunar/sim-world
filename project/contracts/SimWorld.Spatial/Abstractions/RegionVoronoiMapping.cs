using System.Collections.Generic;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Maps regions to underlying Voronoi cells.
/// A region may contain multiple Voronoi cells.
/// </summary>
public record RegionVoronoiMapping
{
    /// <summary>
    /// The region ID this mapping applies to.
    /// </summary>
    public required RegionId RegionId { get; init; }

    /// <summary>
    /// The Voronoi cell IDs that compose this region.
    /// When a region splits, cells are reassigned to child regions.
    /// </summary>
    public required IReadOnlyList<int> VoronoiCellIds { get; init; }

    /// <summary>
    /// Version tick - when this mapping was last updated.
    /// </summary>
    public required CanonicalTick VersionTick { get; init; }

    /// <summary>
    /// Optional metadata about the mapping.
    /// </summary>
    public string? Metadata { get; init; }
}
