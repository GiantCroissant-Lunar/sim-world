namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Service for locating regions containing specific points.
/// Provides point-in-polygon queries and spatial lookups.
/// See RFC-008 §10.5 for spatial query delegation.
/// </summary>
public interface IRegionLocator
{
    /// <summary>
    /// Finds the region containing a point at a specific hierarchy level.
    /// </summary>
    /// <param name="point">Point in CLU.</param>
    /// <param name="level">Hierarchy level to search (0-2 for Voronoi, 3+ for grid).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The containing region, or null if outside all regions.</returns>
    Task<Region?> FindRegionContainingPointAsync(
        Point2 point,
        int level,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds all regions containing a point across all hierarchy levels.
    /// </summary>
    /// <param name="point">Point in CLU.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Regions at each level containing the point, ordered by level.</returns>
    Task<IReadOnlyList<Region>> FindAllRegionsContainingPointAsync(
        Point2 point,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds regions that intersect with a bounding box.
    /// </summary>
    /// <param name="extent">Bounding box in CLU.</param>
    /// <param name="level">Optional hierarchy level filter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>All regions intersecting the extent.</returns>
    Task<IReadOnlyList<Region>> FindRegionsInExtentAsync(
        CanonicalExtent extent,
        int? level = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the nearest region to a point.
    /// </summary>
    /// <param name="point">Point in CLU.</param>
    /// <param name="level">Hierarchy level to search.</param>
    /// <param name="maxDistance">Maximum search distance in CLU.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The nearest region and distance, or null if none within max distance.</returns>
    Task<(Region Region, double Distance)?> FindNearestRegionAsync(
        Point2 point,
        int level,
        double maxDistance,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tests if a point is inside a specific region.
    /// </summary>
    /// <param name="point">Point in CLU.</param>
    /// <param name="regionId">Region to test.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if point is inside the region.</returns>
    Task<bool> IsPointInRegionAsync(
        Point2 point,
        RegionId regionId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Static utility methods for point-in-polygon tests.
/// </summary>
public static class PointInPolygon
{
    /// <summary>
    /// Tests if a point is inside a polygon using ray casting algorithm.
    /// </summary>
    /// <param name="point">Point to test.</param>
    /// <param name="polygon">Polygon vertices (assumed CCW).</param>
    /// <returns>True if point is inside the polygon.</returns>
    public static bool IsInside(Point2 point, IReadOnlyList<Point2> polygon)
    {
        if (polygon is null || polygon.Count < 3)
            return false;

        var inside = false;
        var n = polygon.Count;

        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            var pi = polygon[i];
            var pj = polygon[j];

            if (((pi.Y > point.Y) != (pj.Y > point.Y)) &&
                (point.X < (pj.X - pi.X) * (point.Y - pi.Y) / (pj.Y - pi.Y) + pi.X))
            {
                inside = !inside;
            }
        }

        return inside;
    }

    /// <summary>
    /// Tests if a point is on the boundary of a polygon within epsilon tolerance.
    /// </summary>
    /// <param name="point">Point to test.</param>
    /// <param name="polygon">Polygon vertices.</param>
    /// <param name="epsilon">Tolerance for boundary detection.</param>
    /// <returns>True if point is on the polygon boundary.</returns>
    public static bool IsOnBoundary(Point2 point, IReadOnlyList<Point2> polygon, double epsilon = 1e-9)
    {
        if (polygon is null || polygon.Count < 3)
            return false;

        var n = polygon.Count;
        for (int i = 0; i < n; i++)
        {
            var p1 = polygon[i];
            var p2 = polygon[(i + 1) % n];

            if (IsPointOnSegment(point, p1, p2, epsilon))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Tests if a point lies on a line segment.
    /// </summary>
    private static bool IsPointOnSegment(Point2 point, Point2 segStart, Point2 segEnd, double epsilon)
    {
        var crossProduct = (point.Y - segStart.Y) * (segEnd.X - segStart.X) -
                          (point.X - segStart.X) * (segEnd.Y - segStart.Y);

        if (Math.Abs(crossProduct) > epsilon)
            return false;

        var dotProduct = (point.X - segStart.X) * (segEnd.X - segStart.X) +
                        (point.Y - segStart.Y) * (segEnd.Y - segStart.Y);

        if (dotProduct < 0)
            return false;

        var squaredLength = (segEnd.X - segStart.X) * (segEnd.X - segStart.X) +
                           (segEnd.Y - segStart.Y) * (segEnd.Y - segStart.Y);

        return dotProduct <= squaredLength;
    }

    /// <summary>
    /// Calculates the distance from a point to the nearest edge of a polygon.
    /// </summary>
    /// <param name="point">Point to test.</param>
    /// <param name="polygon">Polygon vertices.</param>
    /// <returns>Distance to nearest edge (negative if inside, positive if outside).</returns>
    public static double SignedDistanceToPolygon(Point2 point, IReadOnlyList<Point2> polygon)
    {
        if (polygon is null || polygon.Count < 3)
            return double.PositiveInfinity;

        var minDistance = double.MaxValue;
        var n = polygon.Count;

        for (int i = 0; i < n; i++)
        {
            var p1 = polygon[i];
            var p2 = polygon[(i + 1) % n];
            var distance = DistanceToSegment(point, p1, p2);
            minDistance = Math.Min(minDistance, distance);
        }

        return IsInside(point, polygon) ? -minDistance : minDistance;
    }

    /// <summary>
    /// Calculates distance from a point to a line segment.
    /// </summary>
    private static double DistanceToSegment(Point2 point, Point2 segStart, Point2 segEnd)
    {
        var dx = segEnd.X - segStart.X;
        var dy = segEnd.Y - segStart.Y;
        var lengthSquared = dx * dx + dy * dy;

        if (lengthSquared < 1e-18)
            return Math.Sqrt((point.X - segStart.X) * (point.X - segStart.X) +
                           (point.Y - segStart.Y) * (point.Y - segStart.Y));

        var t = Math.Max(0, Math.Min(1,
            ((point.X - segStart.X) * dx + (point.Y - segStart.Y) * dy) / lengthSquared));

        var projX = segStart.X + t * dx;
        var projY = segStart.Y + t * dy;

        return Math.Sqrt((point.X - projX) * (point.X - projX) +
                        (point.Y - projY) * (point.Y - projY));
    }
}
