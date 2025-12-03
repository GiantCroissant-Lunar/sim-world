using SimWorld.Abstractions.Causality;
using SimWorld.Abstractions.Readers;

namespace SimWorld.Abstractions.Ecs;

/// <summary>
/// Processes events and emits derived causal events between world phases.
/// </summary>
/// <remarks>
/// Per RFC-012 §6.3, the causality engine runs between world steps to:
/// - Evaluate events produced by each world
/// - Apply causality rules from RFC-010
/// - Emit derived events for other worlds to consume
///
/// The orchestrator passes only events from the current cycle;
/// the engine may query historical events if rules need additional context.
/// </remarks>
public interface IMultiWorldCausalityEngine
{
    /// <summary>
    /// Processes new events and returns any derived events.
    /// </summary>
    /// <param name="newEvents">Events produced in this cycle only.</param>
    /// <param name="worldState">Current world state for condition evaluation.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Derived events to be appended to the event store.</returns>
    Task<IReadOnlyList<WorldEvent>> ProcessAsync(
        IReadOnlyList<WorldEvent> newEvents,
        IWorldStateReader worldState,
        CancellationToken ct = default);

    /// <summary>
    /// Gets the underlying causality engine.
    /// </summary>
    ICausalityEngine CausalityEngine { get; }
}
