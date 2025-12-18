using System;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Canonical area unit (derived from CanonicalLength²).
/// Storage format: double field named "area" in JSON/ArangoDB.
/// </summary>
public readonly record struct CanonicalArea(double Value) : IComparable<CanonicalArea>
{
    /// <summary>
    /// Zero area constant.
    /// </summary>
    public static readonly CanonicalArea Zero = new(0);

    /// <summary>
    /// Creates a square area from side length.
    /// </summary>
    /// <param name="side">The length of the square side.</param>
    /// <returns>A new CanonicalArea representing the square area.</returns>
    public static CanonicalArea FromSquare(CanonicalLength side)
        => new(side.Value * side.Value);

    /// <summary>
    /// Creates a rectangular area from width and height.
    /// </summary>
    /// <param name="width">The width of the rectangle.</param>
    /// <param name="height">The height of the rectangle.</param>
    /// <returns>A new CanonicalArea representing the rectangle area.</returns>
    public static CanonicalArea FromRectangle(CanonicalLength width, CanonicalLength height)
        => new(width.Value * height.Value);

    /// <summary>
    /// Converts area to equivalent square side length.
    /// </summary>
    /// <returns>A CanonicalLength representing the side of a square with this area.</returns>
    public CanonicalLength ToEquivalentSquareSide()
        => new(Math.Sqrt(Value));

    /// <summary>
    /// Adds another area to this area.
    /// </summary>
    /// <param name="other">The other area to add.</param>
    /// <returns>A new CanonicalArea representing the sum.</returns>
    public CanonicalArea Add(CanonicalArea other) => new(Value + other.Value);

    /// <summary>
    /// Subtracts another area from this area.
    /// </summary>
    /// <param name="other">The other area to subtract.</param>
    /// <returns>A new CanonicalArea representing the difference.</returns>
    public CanonicalArea Subtract(CanonicalArea other) => new(Value - other.Value);

    /// <summary>
    /// Scales this area by a factor.
    /// </summary>
    /// <param name="factor">The scaling factor.</param>
    /// <returns>A new CanonicalArea representing the scaled area.</returns>
    public CanonicalArea Scale(double factor) => new(Value * factor);

    /// <summary>
    /// Compares this area to another area.
    /// </summary>
    /// <param name="other">The other area to compare to.</param>
    /// <returns>A negative value if this area is less, zero if equal, positive if greater.</returns>
    public int CompareTo(CanonicalArea other) => Value.CompareTo(other.Value);

    /// <summary>
    /// Determines if this area is less than another area.
    /// </summary>
    public static bool operator <(CanonicalArea a, CanonicalArea b) => a.Value < b.Value;

    /// <summary>
    /// Determines if this area is greater than another area.
    /// </summary>
    public static bool operator >(CanonicalArea a, CanonicalArea b) => a.Value > b.Value;

    /// <summary>
    /// Determines if this area is less than or equal to another area.
    /// </summary>
    public static bool operator <=(CanonicalArea a, CanonicalArea b) => a.Value <= b.Value;

    /// <summary>
    /// Determines if this area is greater than or equal to another area.
    /// </summary>
    public static bool operator >=(CanonicalArea a, CanonicalArea b) => a.Value >= b.Value;

    /// <summary>
    /// Adds two areas together.
    /// </summary>
    public static CanonicalArea operator +(CanonicalArea a, CanonicalArea b) => a.Add(b);

    /// <summary>
    /// Subtracts one area from another.
    /// </summary>
    public static CanonicalArea operator -(CanonicalArea a, CanonicalArea b) => a.Subtract(b);

    /// <summary>
    /// Multiplies an area by a factor.
    /// </summary>
    public static CanonicalArea operator *(CanonicalArea a, double factor) => a.Scale(factor);

    /// <summary>
    /// Multiplies an area by a factor (commutative).
    /// </summary>
    public static CanonicalArea operator *(double factor, CanonicalArea a) => a.Scale(factor);

    /// <summary>
    /// Multiplies an area by a factor.
    /// </summary>
    public static CanonicalArea Multiply(CanonicalArea a, double factor) => a.Scale(factor);

    /// <summary>
    /// Multiplies an area by a factor.
    /// </summary>
    public static CanonicalArea Multiply(double factor, CanonicalArea a) => a.Scale(factor);

    /// <summary>
    /// Returns the string representation of area.
    /// </summary>
    public override string ToString() => $"{Value} CLU²";
}
