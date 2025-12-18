using System;
using System.Collections.Generic;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Interface for splitting regions into child regions.
/// </summary>
public interface IRegionSplitter
{
    /// <summary>
    /// Split a region into N child regions.
    /// Child sites are generated inside parent polygon.
    /// Children never cross parent boundaries.
    /// </summary>
    /// <param name="parent">The parent region to split.</param>
    /// <param name="childCount">Number of child regions to create.</param>
    /// <param name="strategy">The splitting strategy to use.</param>
    /// <param name="rng">Random number generator for reproducibility.</param>
    /// <returns>Result containing the child regions and split information.</returns>
    SplitResult Split(
        Region parent,
        int childCount,
        SplitStrategy strategy,
        Random rng);
}

/// <summary>
/// Result of a region split operation.
/// </summary>
public record SplitResult
{
    /// <summary>
    /// The child regions created by the split.
    /// </summary>
    public required IReadOnlyList<Region> ChildRegions { get; init; }

    /// <summary>
    /// The new boundaries created by the split.
    /// </summary>
    public required IReadOnlyList<RegionBoundary> NewBoundaries { get; init; }

    /// <summary>
    /// The updated parent region (with child references).
    /// </summary>
    public required Region UpdatedParent { get; init; }

    /// <summary>
    /// Metadata about the split operation.
    /// </summary>
    public string? Metadata { get; init; }
}

/// <summary>
/// Strategies for splitting regions.
/// </summary>
public enum SplitStrategy
{
    /// <summary>
    /// Generate child sites, compute clipped Voronoi subdivision.
    /// </summary>
    VoronoiSubdivision,

    /// <summary>
    /// Split along major/minor axis.
    /// </summary>
    AxisAligned,

    /// <summary>
    /// Split along existing river boundaries.
    /// </summary>
    RiverBased,

    /// <summary>
    /// Split around settlement locations.
    /// </summary>
    CulturalCenters
}
