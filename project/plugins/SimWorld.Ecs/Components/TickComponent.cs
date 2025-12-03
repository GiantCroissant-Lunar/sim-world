namespace SimWorld.Ecs.Components;

/// <summary>
/// Component that tracks canonical ticks for entity creation and updates.
/// </summary>
public struct TickComponent : System.IEquatable<TickComponent>
{
    /// <summary>
    /// Canonical tick when the entity was created.
    /// </summary>
    public long CreatedAt { get; set; }

    /// <summary>
    /// Canonical tick when the entity was last updated.
    /// </summary>
    public long UpdatedAt { get; set; }

    /// <summary>
    /// Determines whether this instance is equal to another <see cref="TickComponent"/>.
    /// </summary>
    /// <param name="other">The other <see cref="TickComponent"/> to compare with.</param>
    /// <returns><c>true</c> if the components represent the same ticks; otherwise, <c>false</c>.</returns>
    public bool Equals(TickComponent other) => CreatedAt == other.CreatedAt && UpdatedAt == other.UpdatedAt;

    /// <summary>
    /// Determines whether this instance is equal to another object.
    /// </summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns><c>true</c> if <paramref name="obj"/> is a <see cref="TickComponent"/> with the same values; otherwise, <c>false</c>.</returns>
    public override bool Equals(object? obj) => obj is TickComponent other && Equals(other);

    /// <summary>
    /// Returns a hash code for this instance.
    /// </summary>
    /// <returns>A hash code representing this component.</returns>
    public override int GetHashCode() => System.HashCode.Combine(CreatedAt, UpdatedAt);

    /// <summary>
    /// Determines whether two <see cref="TickComponent"/> values are equal.
    /// </summary>
    /// <param name="left">The first value to compare.</param>
    /// <param name="right">The second value to compare.</param>
    /// <returns><c>true</c> if the values are equal; otherwise, <c>false</c>.</returns>
    public static bool operator ==(TickComponent left, TickComponent right) => left.Equals(right);

    /// <summary>
    /// Determines whether two <see cref="TickComponent"/> values are not equal.
    /// </summary>
    /// <param name="left">The first value to compare.</param>
    /// <param name="right">The second value to compare.</param>
    /// <returns><c>true</c> if the values are not equal; otherwise, <c>false</c>.</returns>
    public static bool operator !=(TickComponent left, TickComponent right) => !left.Equals(right);
}
