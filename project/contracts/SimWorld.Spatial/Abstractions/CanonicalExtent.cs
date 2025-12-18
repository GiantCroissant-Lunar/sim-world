using System;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Bounding box in canonical coordinates.
/// Used for BruTile tile schema mapping.
/// </summary>
public readonly record struct CanonicalExtent(
    double MinX,
    double MinY,
    double MaxX,
    double MaxY)
{
    /// <summary>
    /// Gets the width of the extent.
    /// </summary>
    public double Width => MaxX - MinX;

    /// <summary>
    /// Gets the height of the extent.
    /// </summary>
    public double Height => MaxY - MinY;

    /// <summary>
    /// Gets the area of the extent.
    /// </summary>
    public CanonicalArea Area => new((MaxX - MinX) * (MaxY - MinY));

    /// <summary>
    /// Standard unit square extent (0,0) to (1,1).
    /// </summary>
    public static readonly CanonicalExtent UnitSquare = new(0, 0, 1, 1);

    /// <summary>
    /// Creates a centered extent from (-radius,-radius) to (radius,radius).
    /// </summary>
    /// <param name="radius">The radius for the centered extent.</param>
    /// <returns>A new CanonicalExtent centered at origin.</returns>
    public static CanonicalExtent Centered(double radius) =>
        new(-radius, -radius, radius, radius);

    /// <summary>
    /// Determines if a point is contained within this extent.
    /// </summary>
    /// <param name="x">The X coordinate.</param>
    /// <param name="y">The Y coordinate.</param>
    /// <returns>True if the point is within bounds, false otherwise.</returns>
    public bool Contains(double x, double y) =>
        x >= MinX && x <= MaxX && y >= MinY && y <= MaxY;

    /// <summary>
    /// Determines if a canonical point is contained within this extent.
    /// </summary>
    /// <param name="point">The point to test.</param>
    /// <returns>True if the point is within bounds, false otherwise.</returns>
    public bool Contains(CanonicalPoint point) =>
        Contains(point.X, point.Y);

    /// <summary>
    /// Returns a string representation of the extent.
    /// </summary>
    public override string ToString() =>
        $"[({MinX}, {MinY}) to ({MaxX}, {MaxY})]";
}

/// <summary>
/// Represents a point in canonical coordinates.
/// </summary>
public readonly record struct CanonicalPoint(double X, double Y)
{
    /// <summary>
    /// Returns a string representation of the point.
    /// </summary>
    public override string ToString() => $"({X}, {Y})";
}
