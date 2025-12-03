namespace SimWorld.Abstractions;

/// <summary>
/// Defines the contract for a projector that updates state in response to
/// <see cref="WorldEvent"/> instances. Projectors are typically used by
/// replay engines to rebuild read models or other derived views.
/// </summary>
public interface IProjector
{
    /// <summary>
    /// Applies the specified world event to the projector's internal state.
    /// </summary>
    /// <param name="event">The event to apply.</param>
    void Apply(WorldEvent @event);
}
