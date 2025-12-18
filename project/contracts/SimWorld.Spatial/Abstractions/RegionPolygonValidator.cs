using System;
using System.Collections.Generic;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Validates that region polygons meet all invariants as defined in RFC-008.
/// </summary>
public static class RegionPolygonValidator
{
    /// <summary>
    /// Epsilon value for floating point comparisons.
    /// </summary>
    public const double Epsilon = 1e-9;

    public const double MinAreaClu2 = 100.0;

    /// <summary>
    /// Validates a region polygon meets all invariants.
    /// </summary>
    /// <param name="vertices">The polygon vertices to validate.</param>
    /// <param name="error">Output parameter containing validation error message if any.</param>
    /// <returns>True if the polygon is valid, false otherwise.</returns>
#pragma warning disable CA1021 // Avoid out parameters
    public static bool IsValid(IReadOnlyList<Point2> vertices, out string? error)
    {
        if (vertices is null)
        {
            throw new ArgumentNullException(nameof(vertices));
        }

        error = null;

        if (vertices.Count < 3)
        {
            error = "Polygon must have at least 3 vertices";
            return false;
        }

        if (!IsCounterClockwise(vertices))
        {
            error = "Polygon must be counter-clockwise";
            return false;
        }

        if (!IsSimple(vertices))
        {
            error = "Polygon must not self-intersect";
            return false;
        }

        var area = Math.Abs(SignedArea(vertices));
        if (area < MinAreaClu2)
        {
            error = $"Polygon area ({area:F2}) below minimum ({MinAreaClu2:F2})";
            return false;
        }

        if (IsSliver(vertices))
        {
            error = "Polygon is a sliver (too thin)";
            return false;
        }

        return true;
    }

    /// <summary>
    /// Calculates the signed area of a polygon.
    /// Positive = Counter-clockwise (CCW), Negative = Clockwise (CW).
    /// </summary>
    /// <param name="vertices">The polygon vertices.</param>
    /// <returns>Signed area of the polygon.</returns>
    public static double SignedArea(IReadOnlyList<Point2> vertices)
    {
        double sum = 0;
        for (int i = 0; i < vertices.Count; i++)
        {
            var j = (i + 1) % vertices.Count;
            sum += (vertices[j].X - vertices[i].X) * (vertices[j].Y + vertices[i].Y);
        }
        return -sum / 2.0;
    }

    /// <summary>
    /// Checks if a polygon is counter-clockwise (CCW).
    /// </summary>
    /// <param name="vertices">The polygon vertices.</param>
    /// <returns>True if the polygon is counter-clockwise, false otherwise.</returns>
    public static bool IsCounterClockwise(IReadOnlyList<Point2> vertices)
        => SignedArea(vertices) > 0;

    /// <summary>
    /// Ensures a polygon has counter-clockwise winding.
    /// Reverses vertices if necessary.
    /// </summary>
    /// <param name="vertices">The polygon vertices.</param>
    /// <returns>Vertices in counter-clockwise order.</returns>
    public static IReadOnlyList<Point2> EnsureCounterClockwise(IReadOnlyList<Point2> vertices)
    {
        if (IsCounterClockwise(vertices))
            return vertices;

        var reversed = new List<Point2>(vertices);
        reversed.Reverse();
        return reversed;
    }

    /// <summary>
    /// Checks if a polygon is simple (does not self-intersect).
    /// </summary>
    /// <param name="vertices">The polygon vertices.</param>
    /// <returns>True if the polygon is simple, false otherwise.</returns>
    public static bool IsSimple(IReadOnlyList<Point2> vertices)
    {
        // O(n²) check for non-adjacent edge intersections
        var n = vertices.Count;
        for (int i = 0; i < n; i++)
        {
            for (int j = i + 2; j < n; j++)
            {
                if (j == (i + n - 1) % n) continue; // Skip adjacent edges
                if (EdgesIntersect(vertices[i], vertices[(i+1)%n],
                                   vertices[j], vertices[(j+1)%n]))
                    return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Checks if two line segments intersect.
    /// </summary>
    /// <param name="p1">First point of first segment.</param>
    /// <param name="p2">Second point of first segment.</param>
    /// <param name="p3">First point of second segment.</param>
    /// <param name="p4">Second point of second segment.</param>
    /// <returns>True if the segments intersect, false otherwise.</returns>
    private static bool EdgesIntersect(Point2 p1, Point2 p2, Point2 p3, Point2 p4)
    {
        // Check if segments p1-p2 and p3-p4 intersect
        var ccw1 = CounterClockwise(p1, p2, p3);
        var ccw2 = CounterClockwise(p1, p2, p4);
        var ccw3 = CounterClockwise(p3, p4, p1);
        var ccw4 = CounterClockwise(p3, p4, p2);

        // Segments intersect if points are on opposite sides
        return (ccw1 != ccw2) && (ccw3 != ccw4);
    }

    /// <summary>
    /// Counter-clockwise test for three points.
    /// </summary>
    /// <param name="a">First point.</param>
    /// <param name="b">Second point.</param>
    /// <param name="c">Third point.</param>
    /// <returns>True if points are counter-clockwise, false otherwise.</returns>
    private static bool CounterClockwise(Point2 a, Point2 b, Point2 c)
    {
        return (b.X - a.X) * (c.Y - a.Y) > (b.Y - a.Y) * (c.X - a.X);
    }

    /// <summary>
    /// Calculates the area of a polygon using the shoelace formula.
    /// </summary>
    /// <param name="vertices">The polygon vertices.</param>
    /// <returns>The area of the polygon.</returns>
    public static double CalculatePolygonArea(IReadOnlyList<Point2> vertices)
    {
        double area = 0;
        for (int i = 0; i < vertices.Count; i++)
        {
            var j = (i + 1) % vertices.Count;
            area += vertices[i].X * vertices[j].Y;
            area -= vertices[j].X * vertices[i].Y;
        }
        return Math.Abs(area) / 2.0;
    }

    /// <summary>
    /// Validates that shared edges between regions are consistent.
    /// When region A and B share edge P1→P2:
    /// - A's vertices include [P1, P2] in CCW order
    /// - B's vertices include [P2, P1] in CCW order (reversed from B's perspective)
    /// </summary>
    /// <param name="regionA">First region.</param>
    /// <param name="regionB">Second region.</param>
    /// <param name="sharedEdge">The shared edge vertices.</param>
    /// <returns>True if the shared edge is consistent, false otherwise.</returns>
    public static bool ValidateSharedEdge(Region regionA, Region regionB, IReadOnlyList<Point2> sharedEdge)
    {
        if (sharedEdge.Count != 2)
        {
            return false;
        }

        var p1 = sharedEdge[0];
        var p2 = sharedEdge[1];

        // Check if region A contains the edge in CCW order
        bool aHasEdge = ContainsEdgeInOrder(regionA.Vertices, p1, p2);

        // Check if region B contains the edge in reverse order (CCW from B's perspective)
        bool bHasEdge = ContainsEdgeInOrder(regionB.Vertices, p2, p1);

        return aHasEdge && bHasEdge;
    }

    /// <summary>
    /// Checks if a polygon contains a specific edge in the given order.
    /// </summary>
    /// <param name="vertices">Polygon vertices.</param>
    /// <param name="p1">First point of the edge.</param>
    /// <param name="p2">Second point of the edge.</param>
    /// <returns>True if the polygon contains the edge in the specified order.</returns>
    private static bool ContainsEdgeInOrder(IReadOnlyList<Point2> vertices, Point2 p1, Point2 p2)
    {
        for (int i = 0; i < vertices.Count; i++)
        {
            var j = (i + 1) % vertices.Count;
            if (PointsEqual(vertices[i], p1) && PointsEqual(vertices[j], p2))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Checks if two points are equal within epsilon tolerance.
    /// </summary>
    /// <param name="a">First point.</param>
    /// <param name="b">Second point.</param>
    /// <returns>True if points are equal within tolerance.</returns>
    private static bool PointsEqual(Point2 a, Point2 b)
    {
        return Math.Abs(a.X - b.X) < Epsilon && Math.Abs(a.Y - b.Y) < Epsilon;
    }

    public static bool IsSliver(IReadOnlyList<Point2> vertices, double threshold = 0.001)
    {
        var area = Math.Abs(SignedArea(vertices));
        var perimeter = 0.0;

        for (int i = 0; i < vertices.Count; i++)
        {
            var j = (i + 1) % vertices.Count;
            var dx = vertices[j].X - vertices[i].X;
            var dy = vertices[j].Y - vertices[i].Y;
            perimeter += Math.Sqrt(dx * dx + dy * dy);
        }

        if (perimeter < Epsilon)
        {
            return true;
        }

        var quotient = 4 * Math.PI * area / (perimeter * perimeter);
        return quotient < threshold;
    }

    public static bool IsWithinExtent(IReadOnlyList<Point2> vertices, CanonicalExtent extent)
    {
        if (vertices is null)
        {
            throw new ArgumentNullException(nameof(vertices));
        }

        for (int i = 0; i < vertices.Count; i++)
        {
            var v = vertices[i];
            if (v.X < extent.MinX || v.X > extent.MaxX ||
                v.Y < extent.MinY || v.Y > extent.MaxY)
            {
                return false;
            }
        }

        return true;
    }

    public static IReadOnlyList<Point2> RemoveCollinearPoints(IReadOnlyList<Point2> vertices, double epsilon = Epsilon)
    {
        if (vertices is null)
        {
            throw new ArgumentNullException(nameof(vertices));
        }

        if (vertices.Count < 4)
        {
            return vertices;
        }

        var result = new List<Point2>();

        for (int i = 0; i < vertices.Count; i++)
        {
            var prev = vertices[(i + vertices.Count - 1) % vertices.Count];
            var curr = vertices[i];
            var next = vertices[(i + 1) % vertices.Count];

            var cross = (curr.X - prev.X) * (next.Y - prev.Y) -
                        (curr.Y - prev.Y) * (next.X - prev.X);

            if (Math.Abs(cross) > epsilon)
            {
                result.Add(curr);
            }
        }

        if (result.Count < 3)
        {
            return vertices;
        }

        return result;
    }

    /// <summary>
    /// Validates a region polygon and returns a structured result.
    /// </summary>
    /// <param name="vertices">The polygon vertices to validate.</param>
    /// <returns>Validation result with all errors.</returns>
    public static PolygonValidationResult Validate(IReadOnlyList<Point2> vertices)
    {
        var errors = new List<string>();

        if (vertices.Count < 3)
            errors.Add("Polygon must have at least 3 vertices");

        if (vertices.Count >= 3 && !IsCounterClockwise(vertices))
            errors.Add("Polygon must be counter-clockwise");

        if (vertices.Count >= 3 && !IsSimple(vertices))
            errors.Add("Polygon must be simple (no self-intersection)");

        var area = vertices.Count >= 3 ? Math.Abs(SignedArea(vertices)) : 0;
        if (area < MinAreaClu2)
            errors.Add($"Polygon area ({area:F2} CLU²) below minimum ({MinAreaClu2} CLU²)");

        if (vertices.Count >= 3 && IsSliver(vertices))
            errors.Add("Polygon is a sliver (too thin)");

        return new PolygonValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors
        };
    }

    /// <summary>
    /// Checks if two points are approximately equal within epsilon.
    /// </summary>
    public static bool ApproximatelyEqual(Point2 a, Point2 b)
        => Math.Abs(a.X - b.X) < Epsilon && Math.Abs(a.Y - b.Y) < Epsilon;
}

/// <summary>
/// Result of polygon validation containing all errors found.
/// </summary>
public sealed record PolygonValidationResult
{
    /// <summary>
    /// Whether the polygon is valid.
    /// </summary>
    public required bool IsValid { get; init; }

    /// <summary>
    /// List of validation errors.
    /// </summary>
    public required IReadOnlyList<string> Errors { get; init; }
}
