using SimWorld.EventSourcing;

namespace SimWorld.Abstractions.EventSourcing;

/// <summary>
/// Defines a policy for determining whether a candidate event is significant enough to be emitted.
/// This helps reduce event noise by filtering out minor fluctuations (e.g., micro-tremors, negligible erosion).
/// </summary>
public interface ISignificancePolicy
{
    /// <summary>
    /// Determines whether the specified candidate event should be emitted based on the policy's thresholds.
    /// </summary>
    /// <param name="candidate">The candidate event to evaluate.</param>
    /// <param name="context">The current world state context, if needed for relative comparisons.</param>
    /// <returns><c>true</c> if the event is significant and should be emitted; otherwise, <c>false</c>.</returns>
    bool ShouldEmit(WorldEvent candidate, IWorldStateContext context);
}

/// <summary>
/// Represents the context of the world state needed for significance evaluation.
/// </summary>
#pragma warning disable CA1040 // Avoid empty interfaces
public interface IWorldStateContext
{
    // Marker interface for now, can be expanded as needed.
    // For example, might provide access to current average temperature to determine if a deviation is significant.
}
