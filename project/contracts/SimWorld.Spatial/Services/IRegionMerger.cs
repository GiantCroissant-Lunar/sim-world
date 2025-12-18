using System.Collections.Generic;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Interface for merging regions.
/// </summary>
public interface IRegionMerger
{
    /// <summary>
    /// Merge multiple regions into a single region.
    /// </summary>
    /// <param name="sourceRegions">The regions to merge.</param>
    /// <param name="resultRegionId">The ID for the resulting merged region.</param>
    /// <param name="cause">The cause of the merge (e.g., political unification, flooding).</param>
    /// <returns>Result containing the merged region and updated boundaries.</returns>
    MergeResult Merge(
        IReadOnlyList<Region> sourceRegions,
        RegionId resultRegionId,
        string cause);
}

/// <summary>
/// Result of a region merge operation.
/// </summary>
public record MergeResult
{
    /// <summary>
    /// The resulting merged region.
    /// </summary>
    public required Region ResultRegion { get; init; }

    /// <summary>
    /// Regions that were dissolved in the merge.
    /// </summary>
    public required IReadOnlyList<RegionId> DissolvedRegions { get; init; }

    /// <summary>
    /// Updated boundaries after the merge.
    /// </summary>
    public required IReadOnlyList<RegionBoundary> UpdatedBoundaries { get; init; }

    /// <summary>
    /// Metadata about the merge operation.
    /// </summary>
    public string? Metadata { get; init; }
}
