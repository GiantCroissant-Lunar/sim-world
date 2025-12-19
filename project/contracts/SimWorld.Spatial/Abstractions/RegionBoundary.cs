using System.Collections.Generic;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// An edge between two adjacent regions.
/// Stored in ArangoDB edge collection: region_borders
/// All spatial values are in canonical units.
/// </summary>
public record RegionBoundary
{
    /// <summary>
    /// Edge document ID.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Source region ID.
    /// </summary>
    public required RegionId FromRegionId { get; init; }

    /// <summary>
    /// Target region ID.
    /// </summary>
    public required RegionId ToRegionId { get; init; }

    /// <summary>
    /// Geometry of the edge as a polyline in canonical length units (CLU).
    /// </summary>
    public required IReadOnlyList<Point2> EdgeVertices { get; init; }

    /// <summary>
    /// Length of the edge in canonical length units (CLU).
    /// </summary>
    public required CanonicalLength Length { get; init; }

    /// <summary>
    /// Classification of the boundary.
    /// </summary>
    public required BoundaryType Type { get; init; }

    /// <summary>
    /// Tick when this boundary was formed.
    /// </summary>
    public required CanonicalTick FormedTick { get; init; }

    /// <summary>
    /// Tick when this boundary was dissolved (null if still active).
    /// </summary>
    public CanonicalTick? DissolvedTick { get; init; }
}

/// <summary>
/// Types of boundaries between regions.
/// </summary>
public enum BoundaryType
{
    /// <summary>
    /// Internal boundary within same parent region.
    /// </summary>
    Internal,

    /// <summary>
    /// Tectonic divergent boundary.
    /// </summary>
    TectonicDivergent,

    /// <summary>
    /// Tectonic convergent boundary.
    /// </summary>
    TectonicConvergent,

    /// <summary>
    /// Tectonic transform boundary.
    /// </summary>
    TectonicTransform,

    /// <summary>
    /// Political/cultural border.
    /// </summary>
    Political,

    /// <summary>
    /// Natural boundary (river, mountain range).
    /// </summary>
    Natural,

    /// <summary>
    /// Coastline boundary.
    /// </summary>
    Coastline
}
