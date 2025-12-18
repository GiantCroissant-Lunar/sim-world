using System;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Canonical spatial unit for distances, heights, radii.
/// Storage format: double field named "length", "distance", "radius", "elevation" in JSON/ArangoDB.
/// Real-world interpretation defined by per-world CanonicalScale.
/// </summary>
/// <remarks>
/// <b>Wire/Storage Format</b>: In storage (ArangoDB) and wire formats (JSON),
/// canonical length is represented as a <c>double</c> field named <c>length</c>,
/// <c>radius</c>, <c>elevation</c>, <c>distance</c>, etc.
/// This is identical to <c>CanonicalLength.Value</c> in code.
/// </remarks>
public readonly record struct CanonicalLength(double Value) : IComparable<CanonicalLength>
{
    /// <summary>
    /// Zero length constant.
    /// </summary>
    public static readonly CanonicalLength Zero = new(0);

    /// <summary>
    /// Adds another length to this length.
    /// </summary>
    /// <param name="other">The other length to add.</param>
    /// <returns>A new CanonicalLength representing the sum.</returns>
    public CanonicalLength Add(CanonicalLength other) => new(Value + other.Value);

    /// <summary>
    /// Subtracts another length from this length.
    /// </summary>
    /// <param name="other">The other length to subtract.</param>
    /// <returns>A new CanonicalLength representing the difference.</returns>
    public CanonicalLength Subtract(CanonicalLength other) => new(Value - other.Value);

    /// <summary>
    /// Scales this length by a factor.
    /// </summary>
    /// <param name="factor">The scaling factor.</param>
    /// <returns>A new CanonicalLength representing the scaled length.</returns>
    public CanonicalLength Scale(double factor) => new(Value * factor);

    /// <summary>
    /// Gets the absolute value of this length.
    /// </summary>
    /// <returns>A new CanonicalLength with absolute value.</returns>
    public CanonicalLength Abs() => new(Math.Abs(Value));

    /// <summary>
    /// Compares this length to another length.
    /// </summary>
    /// <param name="other">The other length to compare to.</param>
    /// <returns>A negative value if this length is less, zero if equal, positive if greater.</returns>
    public int CompareTo(CanonicalLength other) => Value.CompareTo(other.Value);

    /// <summary>
    /// Determines if this length is less than another length.
    /// </summary>
    public static bool operator <(CanonicalLength a, CanonicalLength b) => a.Value < b.Value;

    /// <summary>
    /// Determines if this length is greater than another length.
    /// </summary>
    public static bool operator >(CanonicalLength a, CanonicalLength b) => a.Value > b.Value;

    /// <summary>
    /// Determines if this length is less than or equal to another length.
    /// </summary>
    public static bool operator <=(CanonicalLength a, CanonicalLength b) => a.Value <= b.Value;

    /// <summary>
    /// Determines if this length is greater than or equal to another length.
    /// </summary>
    public static bool operator >=(CanonicalLength a, CanonicalLength b) => a.Value >= b.Value;

    /// <summary>
    /// Adds two lengths together.
    /// </summary>
    public static CanonicalLength operator +(CanonicalLength a, CanonicalLength b) => a.Add(b);

    /// <summary>
    /// Subtracts one length from another.
    /// </summary>
    public static CanonicalLength operator -(CanonicalLength a, CanonicalLength b) => a.Subtract(b);

    /// <summary>
    /// Multiplies a length by a factor.
    /// </summary>
    public static CanonicalLength operator *(CanonicalLength a, double factor) => a.Scale(factor);

    /// <summary>
    /// Multiplies a length by a factor (commutative).
    /// </summary>
    public static CanonicalLength operator *(double factor, CanonicalLength a) => a.Scale(factor);

    /// <summary>
    /// Multiplies a length by a factor.
    /// </summary>
    public static CanonicalLength Multiply(CanonicalLength a, double factor) => a.Scale(factor);

    /// <summary>
    /// Multiplies a length by a factor.
    /// </summary>
    public static CanonicalLength Multiply(double factor, CanonicalLength a) => a.Scale(factor);

    /// <summary>
    /// Divides a length by a factor.
    /// </summary>
    public static CanonicalLength operator /(CanonicalLength a, double divisor) => a.Scale(1.0 / divisor);

    /// <summary>
    /// Divides a length by a factor.
    /// </summary>
    public static CanonicalLength Divide(CanonicalLength a, double divisor) => a.Scale(1.0 / divisor);

    /// <summary>
    /// Returns the string representation of the length.
    /// </summary>
    public override string ToString() => $"{Value} CLU";
}
