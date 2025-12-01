using System;

namespace SimWorld.Time;

/// <summary>
/// Represents the canonical simulation tick in Sim-World.
/// Ticks are absolute, monotonic, and non-negative.
/// </summary>
public readonly struct CanonicalTick : IComparable<CanonicalTick>, IComparable, IEquatable<CanonicalTick>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CanonicalTick"/> struct.
    /// </summary>
    /// <param name="value">The tick value. Must be greater than or equal to zero.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="value"/> is negative.</exception>
    public CanonicalTick(long value)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Tick value must be non-negative.");
        }

        Value = value;
    }

    /// <summary>
    /// Gets the underlying tick value.
    /// </summary>
    public long Value { get; }

    /// <summary>
    /// Creates a new <see cref="CanonicalTick"/> from the specified value.
    /// </summary>
    /// <param name="value">The tick value. Must be non-negative.</param>
    /// <returns>A new <see cref="CanonicalTick"/>.</returns>
    public static CanonicalTick FromLong(long value) => new(value);

    /// <inheritdoc />
    public int CompareTo(CanonicalTick other) => Value.CompareTo(other.Value);

    /// <inheritdoc />
    public int CompareTo(object? obj)
    {
        return obj is CanonicalTick other
            ? CompareTo(other)
            : throw new ArgumentException("Object must be of type CanonicalTick", nameof(obj));
    }

    /// <inheritdoc />
    public bool Equals(CanonicalTick other) => Value == other.Value;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is CanonicalTick other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => Value.GetHashCode();

    /// <summary>
    /// Adds a number of ticks to the current value.
    /// </summary>
    /// <param name="tick">The base tick.</param>
    /// <param name="delta">The number of ticks to add. Must be non-negative.</param>
    /// <returns>A new <see cref="CanonicalTick"/> representing the sum.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="delta"/> is negative.</exception>
    public static CanonicalTick operator +(CanonicalTick tick, long delta)
    {
        if (delta < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(delta), "Delta must be non-negative. Use subtraction for negative movement.");
        }

        return new CanonicalTick(tick.Value + delta);
    }

    /// <summary>
    /// Subtracts a number of ticks from the current value.
    /// </summary>
    /// <param name="tick">The base tick.</param>
    /// <param name="delta">The number of ticks to subtract. Must be non-negative.</param>
    /// <returns>A new <see cref="CanonicalTick"/> representing the difference.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the result would be negative.</exception>
    public static CanonicalTick operator -(CanonicalTick tick, long delta)
    {
        if (delta < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(delta), "Delta must be non-negative. Use addition for positive movement.");
        }

        var result = tick.Value - delta;
        if (result < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(delta), "Resulting tick value must be non-negative.");
        }

        return new CanonicalTick(result);
    }

    /// <summary>
    /// Computes the difference in ticks between two canonical ticks.
    /// </summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>The signed difference in ticks (<paramref name="left"/> - <paramref name="right"/>).</returns>
    public static long operator -(CanonicalTick left, CanonicalTick right) => left.Value - right.Value;

    /// <summary>
    /// Determines whether two <see cref="CanonicalTick"/> instances are equal.
    /// </summary>
    public static bool operator ==(CanonicalTick left, CanonicalTick right) => left.Equals(right);

    /// <summary>
    /// Determines whether two <see cref="CanonicalTick"/> instances are not equal.
    /// </summary>
    public static bool operator !=(CanonicalTick left, CanonicalTick right) => !left.Equals(right);

    /// <summary>
    /// Determines whether one <see cref="CanonicalTick"/> is less than another.
    /// </summary>
    public static bool operator <(CanonicalTick left, CanonicalTick right) => left.Value < right.Value;

    /// <summary>
    /// Determines whether one <see cref="CanonicalTick"/> is greater than another.
    /// </summary>
    public static bool operator >(CanonicalTick left, CanonicalTick right) => left.Value > right.Value;

    /// <summary>
    /// Determines whether one <see cref="CanonicalTick"/> is less than or equal to another.
    /// </summary>
    public static bool operator <=(CanonicalTick left, CanonicalTick right) => left.Value <= right.Value;

    /// <summary>
    /// Determines whether one <see cref="CanonicalTick"/> is greater than or equal to another.
    /// </summary>
    public static bool operator >=(CanonicalTick left, CanonicalTick right) => left.Value >= right.Value;

    /// <summary>
    /// Returns the string representation of the tick value.
    /// </summary>
    /// <returns>The string form of <see cref="Value"/>.</returns>
    public override string ToString() => Value.ToString();
}
