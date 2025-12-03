using SimWorld.Abstractions.Causality;
using SimWorld.Abstractions.Readers;

namespace SimWorld.Abstractions;

/// <summary>
/// Evaluates causality rule conditions against world state.
/// </summary>
public interface IConditionEvaluator
{
    /// <summary>
    /// Evaluates whether a rule's condition is satisfied for the given trigger event.
    /// </summary>
    /// <param name="rule">The causality rule containing the condition.</param>
    /// <param name="trigger">The triggering world event.</param>
    /// <param name="worldState">Access to current world state for context.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True if the condition is satisfied or if there is no condition.</returns>
    Task<bool> EvaluateAsync(
        CausalityRule rule,
        WorldEvent trigger,
        IWorldStateReader worldState,
        CancellationToken ct = default);
}
