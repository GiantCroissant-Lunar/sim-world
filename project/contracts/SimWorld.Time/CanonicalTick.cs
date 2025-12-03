using System;

namespace SimWorld.Time;

/// <summary>
/// Canonical time - absolute simulation clock.
/// All events, changes, and evolution are indexed by tick.
/// Storage format: long field named "tick" in JSON/ArangoDB.
/// </summary>
/// <remarks>
/// <b>Wire/Storage Format</b>: In storage (ArangoDB) and wire formats (JSON),
/// canonical time is represented as a <c>long</c> integer field named <c>tick</c>.
/// This is identical to <c>CanonicalTick.Value</c> in code.
/// See RFC-002 WorldEvent schema where <c>tick</c> is the serialized form.
/// </remarks>
public readonly record struct CanonicalTick : IComparable<CanonicalTick>
{
    /// <summary>
    /// Underlying tick value. Must be non-negative.
    /// </summary>
    public long Value { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="CanonicalTick"/>.
    /// Throws if <paramref name="value"/> is negative.
    /// </summary>
    /// <param name="value">Tick value (must be non-negative).</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when value is negative.</exception>
    public CanonicalTick(long value)
    {
        if (value < 0)
            throw new ArgumentOutOfRangeException(nameof(value), "Value must be non-negative.");
        Value = value;
    }

    /// <summary>
    /// Genesis tick - world creation at tick 0.
    /// </summary>
    public static readonly CanonicalTick Genesis = new(0);

    /// <summary>
    /// Creates a CanonicalTick from a long value.
    /// </summary>
    /// <param name="value">The tick value. Must be non-negative.</param>
    /// <returns>A new CanonicalTick.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when value is negative.</exception>
    public static CanonicalTick FromLong(long value) => new(value);

    /// <summary>
    /// Gets the next tick.
    /// </summary>
    /// <returns>A new CanonicalTick with value incremented by 1.</returns>
    public CanonicalTick Next() => FromLong(Value + 1);

    /// <summary>
    /// Adds a delta to the current tick.
    /// </summary>
    /// <param name="delta">The number of ticks to add. Must be non-negative.</param>
    /// <returns>A new CanonicalTick with the delta applied.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when delta is negative.</exception>
    public CanonicalTick Add(long delta)
    {
        if (delta < 0)
            throw new ArgumentOutOfRangeException(nameof(delta), "Delta must be non-negative.");
        return FromLong(Value + delta);
    }

    /// <summary>
    /// Subtracts a delta from the current tick.
    /// </summary>
    /// <param name="delta">The number of ticks to subtract. Must be non-negative.</param>
    /// <returns>A new CanonicalTick with the delta subtracted.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when delta is negative or result would be negative.</exception>
    public CanonicalTick Subtract(long delta)
    {
        if (delta < 0)
            throw new ArgumentOutOfRangeException(nameof(delta), "Delta must be non-negative.");

        var result = Value - delta;
        if (result < 0)
            throw new ArgumentOutOfRangeException(nameof(delta), "Resulting tick value must be non-negative.");

        return FromLong(result);
    }

    /// <summary>
    /// Compares this tick to another tick.
    /// </summary>
    /// <param name="other">The other tick to compare to.</param>
    /// <returns>A negative value if this tick is less, zero if equal, positive if greater.</returns>
    public int CompareTo(CanonicalTick other) => Value.CompareTo(other.Value);

    /// <summary>
    /// Determines if this tick is less than another tick.
    /// </summary>
    public static bool operator <(CanonicalTick a, CanonicalTick b) => a.Value < b.Value;

    /// <summary>
    /// Determines if this tick is greater than another tick.
    /// </summary>
    public static bool operator >(CanonicalTick a, CanonicalTick b) => a.Value > b.Value;

    /// <summary>
    /// Determines if this tick is less than or equal to another tick.
    /// </summary>
    public static bool operator <=(CanonicalTick a, CanonicalTick b) => a.Value <= b.Value;

    /// <summary>
    /// Determines if this tick is greater than or equal to another tick.
    /// </summary>
    public static bool operator >=(CanonicalTick a, CanonicalTick b) => a.Value >= b.Value;

    /// <summary>
    /// Adds two ticks together.
    /// </summary>
    public static CanonicalTick operator +(CanonicalTick a, long delta) => a.Add(delta);

    /// <summary>
    /// Subtracts a delta from a tick.
    /// </summary>
    public static CanonicalTick operator -(CanonicalTick a, long delta) => a.Subtract(delta);

    /// <summary>
    /// Computes the difference between two ticks.
    /// </summary>
    public static long operator -(CanonicalTick a, CanonicalTick b) => a.Value - b.Value;

    /// <summary>
    /// Returns the string representation of the tick.
    /// </summary>
    public override string ToString() => $"Tick {Value}";
}
