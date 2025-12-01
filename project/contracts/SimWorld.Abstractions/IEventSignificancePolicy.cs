namespace SimWorld.Abstractions;

/// <summary>
/// Defines a policy for deciding whether candidate events should be emitted
/// based on the current world state.
/// </summary>
public interface IEventSignificancePolicy
{
    /// <summary>
    /// Determines whether the specified candidate event should be emitted.
    /// </summary>
    /// <param name="candidate">The candidate world event to consider.</param>
    /// <param name="stateContext">A read-only view of the relevant world state.</param>
    /// <returns><c>true</c> if the event should be emitted; otherwise, <c>false</c>.</returns>
    bool ShouldEmit(WorldEvent candidate, IWorldStateContext stateContext);

    /// <summary>
    /// Returns the minimum interval, in canonical ticks, that should elapse
    /// between events of the specified type within the given domain layer.
    /// </summary>
    /// <param name="eventType">The event type identifier.</param>
    /// <param name="domainLayer">The domain layer name (for example, "Geology", "Language").</param>
    /// <returns>The minimum allowed tick interval between such events.</returns>
    long GetMinimumInterval(string eventType, string domainLayer);
}
