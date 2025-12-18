using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Region with its hole children for rendering.
/// Holes are expressed topologically as child regions, not geometrically.
/// See RFC-019 §3.3.
/// </summary>
public sealed record RegionWithHoles
{
    /// <summary>
    /// The outer region polygon (CCW winding).
    /// </summary>
    public required Region Outer { get; init; }

    /// <summary>
    /// Child regions that represent holes (lakes, enclaves, etc.).
    /// These should be rendered with CW winding when composited.
    /// </summary>
    public required IReadOnlyList<Region> Holes { get; init; }
}

/// <summary>
/// Builds composite geometry for rendering regions with holes.
/// See RFC-019 §3.3.
/// </summary>
public static class RegionCompositor
{
    /// <summary>
    /// Region types that are considered holes when compositing.
    /// </summary>
    private static readonly HashSet<RegionType> HoleTypes = new()
    {
        RegionType.Watershed // Lakes within watersheds
        // Add RegionType.Lake, RegionType.Enclave when defined
    };

    /// <summary>
    /// Get a region with its hole children for rendering.
    /// </summary>
    /// <param name="regionId">The region to get with holes.</param>
    /// <param name="repository">Repository to query regions.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Region with its hole children.</returns>
    public static async Task<RegionWithHoles?> GetWithHolesAsync(
        RegionId regionId,
        IRegionRepository repository,
        CancellationToken ct = default)
    {
        if (repository is null) throw new ArgumentNullException(nameof(repository));

        var outer = await repository.GetByIdAsync(regionId.Value, ct);
        if (outer is null)
        {
            return null;
        }

        var holes = new List<Region>();

        foreach (var childId in outer.ChildIds)
        {
            var child = await repository.GetByIdAsync(childId.Value, ct);
            if (child is not null && IsHoleType(child.Type))
            {
                holes.Add(child);
            }
        }

        return new RegionWithHoles { Outer = outer, Holes = holes };
    }

    /// <summary>
    /// Checks if a region type represents a hole.
    /// </summary>
    /// <param name="type">The region type to check.</param>
    /// <returns>True if the type represents a hole.</returns>
    public static bool IsHoleType(RegionType type)
        => HoleTypes.Contains(type);

    /// <summary>
    /// Gets vertices for a hole region with clockwise winding (opposite of outer).
    /// </summary>
    /// <param name="holeRegion">The hole region.</param>
    /// <returns>Vertices in clockwise order for compositing.</returns>
    public static IReadOnlyList<Point2> GetHoleVerticesForRendering(Region holeRegion)
    {
        if (holeRegion is null) throw new ArgumentNullException(nameof(holeRegion));

        // Holes should be CW (opposite of CCW outer polygon)
        // If already CCW, reverse it
        if (RegionPolygonValidator.IsCounterClockwise(holeRegion.Vertices))
        {
            var reversed = new List<Point2>(holeRegion.Vertices);
            reversed.Reverse();
            return reversed;
        }

        return holeRegion.Vertices;
    }
}
