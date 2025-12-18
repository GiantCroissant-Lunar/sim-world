using System;
using System.Collections.Generic;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Ensures shared edges between adjacent regions have identical vertices.
/// When regions split or merge, vertex stitching ensures consistency.
/// See RFC-019 §5.3.
/// </summary>
public static class VertexStitcher
{
    /// <summary>
    /// Stitch vertices between adjacent regions to remove gaps.
    /// Snaps vertices that are within epsilon of each other to identical coordinates.
    /// </summary>
    /// <param name="regionA">First region's vertices (modified in place via returned list).</param>
    /// <param name="regionB">Second region's vertices (modified in place via returned list).</param>
    /// <param name="epsilon">Tolerance for considering points equal.</param>
    /// <returns>Tuple of stitched vertex lists for both regions.</returns>
    public static (IReadOnlyList<Point2> StitchedA, IReadOnlyList<Point2> StitchedB) StitchRegions(
        IReadOnlyList<Point2> regionA,
        IReadOnlyList<Point2> regionB,
        double epsilon = RegionPolygonValidator.Epsilon)
    {
        if (regionA is null) throw new ArgumentNullException(nameof(regionA));
        if (regionB is null) throw new ArgumentNullException(nameof(regionB));

        var aVerts = new List<Point2>(regionA);
        var bVerts = new List<Point2>(regionB);

        for (int i = 0; i < aVerts.Count; i++)
        {
            for (int j = 0; j < bVerts.Count; j++)
            {
                if (RegionPolygonValidator.ApproximatelyEqual(aVerts[i], bVerts[j]))
                {
                    // Snap B's vertex to A's (arbitrary but consistent choice)
                    bVerts[j] = aVerts[i];
                }
            }
        }

        return (aVerts, bVerts);
    }

    /// <summary>
    /// Finds shared vertices between two regions.
    /// </summary>
    /// <param name="regionA">First region's vertices.</param>
    /// <param name="regionB">Second region's vertices.</param>
    /// <param name="epsilon">Tolerance for considering points equal.</param>
    /// <returns>List of shared vertices (from region A's perspective).</returns>
    public static IReadOnlyList<Point2> FindSharedVertices(
        IReadOnlyList<Point2> regionA,
        IReadOnlyList<Point2> regionB,
        double epsilon = RegionPolygonValidator.Epsilon)
    {
        if (regionA is null) throw new ArgumentNullException(nameof(regionA));
        if (regionB is null) throw new ArgumentNullException(nameof(regionB));

        var shared = new List<Point2>();

        foreach (var a in regionA)
        {
            foreach (var b in regionB)
            {
                if (RegionPolygonValidator.ApproximatelyEqual(a, b))
                {
                    shared.Add(a);
                    break;
                }
            }
        }

        return shared;
    }

    /// <summary>
    /// Finds the shared edge between two adjacent regions.
    /// </summary>
    /// <param name="regionA">First region's vertices.</param>
    /// <param name="regionB">Second region's vertices.</param>
    /// <param name="epsilon">Tolerance for considering points equal.</param>
    /// <returns>List of edge vertex pairs that are shared, or empty if no shared edge.</returns>
    public static IReadOnlyList<(Point2 Start, Point2 End)> FindSharedEdges(
        IReadOnlyList<Point2> regionA,
        IReadOnlyList<Point2> regionB,
        double epsilon = RegionPolygonValidator.Epsilon)
    {
        if (regionA is null) throw new ArgumentNullException(nameof(regionA));
        if (regionB is null) throw new ArgumentNullException(nameof(regionB));

        var sharedEdges = new List<(Point2, Point2)>();

        for (int i = 0; i < regionA.Count; i++)
        {
            var a1 = regionA[i];
            var a2 = regionA[(i + 1) % regionA.Count];

            // Look for reverse edge in B (shared edges run opposite directions in CCW polygons)
            for (int j = 0; j < regionB.Count; j++)
            {
                var b1 = regionB[j];
                var b2 = regionB[(j + 1) % regionB.Count];

                // Check if A's edge (a1→a2) matches B's edge (b2→b1) reversed
                if (RegionPolygonValidator.ApproximatelyEqual(a1, b2) &&
                    RegionPolygonValidator.ApproximatelyEqual(a2, b1))
                {
                    sharedEdges.Add((a1, a2));
                }
            }
        }

        return sharedEdges;
    }
}
