using System.Collections.Generic;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Interface for changing region boundaries without full split/merge.
/// </summary>
public interface IRegionBoundaryChanger
{
    /// <summary>
    /// Change the boundary between two regions.
    /// </summary>
    /// <param name="boundaryId">The boundary ID to change.</param>
    /// <param name="newEdgeVertices">The new edge vertices for the boundary.</param>
    /// <param name="cause">The cause of the boundary change (e.g., erosion, sea level rise).</param>
    /// <returns>Result containing the updated boundary and affected regions.</returns>
    BoundaryChangeResult ChangeBoundary(
        string boundaryId,
        IReadOnlyList<Point2> newEdgeVertices,
        string cause);
}

/// <summary>
/// Result of a boundary change operation.
/// </summary>
public record BoundaryChangeResult
{
    /// <summary>
    /// The updated boundary.
    /// </summary>
    public required RegionBoundary UpdatedBoundary { get; init; }

    /// <summary>
    /// Regions affected by the boundary change.
    /// </summary>
    public required IReadOnlyList<RegionId> AffectedRegions { get; init; }

    /// <summary>
    /// Area transferred between regions (can be negative).
    /// </summary>
    public required double AreaTransferred { get; init; }

    /// <summary>
    /// Metadata about the boundary change.
    /// </summary>
    public string? Metadata { get; init; }
}
