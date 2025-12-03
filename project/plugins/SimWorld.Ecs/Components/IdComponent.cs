namespace SimWorld.Ecs.Components;

/// <summary>
/// Component that provides a stable string identifier for an entity.
/// </summary>
public struct IdComponent : System.IEquatable<IdComponent>
{
    /// <summary>
    /// Identifier value for the entity (for example, "plate_001").
    /// </summary>
    public string? Value { get; set; }

    /// <summary>
    /// Determines whether this instance is equal to another <see cref="IdComponent"/>.
    /// </summary>
    /// <param name="other">The other <see cref="IdComponent"/> to compare with.</param>
    /// <returns><c>true</c> if the identifier values are equal; otherwise, <c>false</c>.</returns>
    public bool Equals(IdComponent other) => string.Equals(Value, other.Value, System.StringComparison.Ordinal);

    /// <summary>
    /// Determines whether this instance is equal to another object.
    /// </summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns><c>true</c> if <paramref name="obj"/> is an <see cref="IdComponent"/> with the same value; otherwise, <c>false</c>.</returns>
    public override bool Equals(object? obj) => obj is IdComponent other && Equals(other);

    /// <summary>
    /// Returns a hash code for this instance.
    /// </summary>
    /// <returns>A hash code representing this component.</returns>
    public override int GetHashCode() => Value is null ? 0 : System.StringComparer.Ordinal.GetHashCode(Value);

    /// <summary>
    /// Determines whether two <see cref="IdComponent"/> values are equal.
    /// </summary>
    /// <param name="left">The first value to compare.</param>
    /// <param name="right">The second value to compare.</param>
    /// <returns><c>true</c> if the values are equal; otherwise, <c>false</c>.</returns>
    public static bool operator ==(IdComponent left, IdComponent right) => left.Equals(right);

    /// <summary>
    /// Determines whether two <see cref="IdComponent"/> values are not equal.
    /// </summary>
    /// <param name="left">The first value to compare.</param>
    /// <param name="right">The second value to compare.</param>
    /// <returns><c>true</c> if the values are not equal; otherwise, <c>false</c>.</returns>
    public static bool operator !=(IdComponent left, IdComponent right) => !left.Equals(right);
}
