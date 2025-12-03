namespace SimWorld.Abstractions;

/// <summary>
/// Represents a read-only view of world state used when evaluating event significance policies.
/// Implementations may expose domain-specific state via additional abstractions.
/// </summary>
public interface IWorldStateContext
{
    /// <summary>
    /// Gets the tick of the last event of the specified type within the given domain layer.
    /// </summary>
    /// <param name="eventType">The event type to query.</param>
    /// <param name="domainLayer">The domain layer to query.</param>
    /// <returns>
    /// The tick of the last event matching the criteria, or <c>null</c> if no such event exists.
    /// </returns>
    long? GetLastEventTick(string eventType, string domainLayer);

    /// <summary>
    /// Gets the tick of the last event of the specified type for a specific entity.
    /// </summary>
    /// <param name="eventType">The event type to query.</param>
    /// <param name="domainLayer">The domain layer to query.</param>
    /// <param name="entityId">The entity identifier to query.</param>
    /// <returns>
    /// The tick of the last event matching the criteria, or <c>null</c> if no such event exists.
    /// </returns>
    long? GetLastEventTickForEntity(string eventType, string domainLayer, string entityId);

    /// <summary>
    /// Gets the current simulation tick.
    /// </summary>
    long CurrentTick { get; }
}
