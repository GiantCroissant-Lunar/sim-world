using System;
using System.Collections.Generic;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Interface for hierarchical Voronoi subdivision of regions.
/// </summary>
public interface IHierarchicalVoronoiSubdivider
{
    /// <summary>
    /// Subdivide a parent region into child regions using constrained Voronoi.
    /// Child sites are generated inside parent polygon.
    /// Resulting cells are clipped to parent boundary.
    /// </summary>
    /// <param name="parent">The parent region to subdivide.</param>
    /// <param name="targetChildCount">Target number of child regions.</param>
    /// <param name="parameters">Subdivision parameters.</param>
    /// <param name="rng">Random number generator for reproducibility.</param>
    /// <returns>Subdivision result containing child regions and mapping.</returns>
    SubdivisionResult Subdivide(
        Region parent,
        int targetChildCount,
        SubdivisionParams parameters,
        Random rng);
}

/// <summary>
/// Parameters for hierarchical Voronoi subdivision.
/// </summary>
public record SubdivisionParams
{
    /// <summary>
    /// Minimum area for a child region (prevents tiny slivers).
    /// Value is in canonical area units (CLU²).
    /// Default: 100 CLU² (at Earth scale with 1 CLU = 1 km, this is 100 km²).
    /// </summary>
    public double MinChildArea { get; init; } = 100.0;

    /// <summary>
    /// Site placement strategy for child region centers.
    /// </summary>
    public SitePlacementStrategy SitePlacement { get; init; } = SitePlacementStrategy.PoissonDisk;

    /// <summary>
    /// Whether to use Lloyd relaxation for more even cells.
    /// </summary>
    public bool UseLloydRelaxation { get; init; } = true;

    /// <summary>
    /// Number of Lloyd iterations to perform.
    /// </summary>
    public int LloydIterations { get; init; } = 3;
}

/// <summary>
/// Strategies for placing child region sites.
/// </summary>
public enum SitePlacementStrategy
{
    /// <summary>
    /// Uniform random placement inside polygon.
    /// </summary>
    Random,

    /// <summary>
    /// Even spacing via Poisson disk sampling.
    /// </summary>
    PoissonDisk,

    /// <summary>
    /// Bias toward geographic features (rivers, mountains).
    /// </summary>
    FeatureBased,

    /// <summary>
    /// Center on existing settlements.
    /// </summary>
    SettlementBased
}

/// <summary>
/// Result of a hierarchical Voronoi subdivision operation.
/// </summary>
public record SubdivisionResult
{
    /// <summary>
    /// Child regions created by subdivision.
    /// </summary>
    public required IReadOnlyList<Region> ChildRegions { get; init; }

    /// <summary>
    /// Voronoi cell mappings for the child regions.
    /// </summary>
    public required IReadOnlyList<RegionVoronoiMapping> VoronoiMappings { get; init; }

    /// <summary>
    /// Updated parent region with child references.
    /// </summary>
    public required Region UpdatedParent { get; init; }

    /// <summary>
    /// Metadata about the subdivision.
    /// </summary>
    public string? Metadata { get; init; }
}
