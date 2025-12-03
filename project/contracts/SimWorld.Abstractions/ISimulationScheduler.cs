using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Abstractions;

/// <summary>
/// Manages simulation phase transitions and time scaling across world evolution.
/// Controls which domain layers are active and the temporal resolution of simulation ticks.
/// </summary>
public interface ISimulationScheduler
{
    /// <summary>
    /// Gets the current simulation phase.
    /// </summary>
    SimulationPhase CurrentPhase { get; }

    /// <summary>
    /// Gets the number of "real-world" time units represented by each canonical tick
    /// in the current phase. Higher values mean coarser time resolution.
    /// For example:
    /// - Geological phase: 1 tick = 1 million years
    /// - Biological phase: 1 tick = 10,000 years
    /// - Cultural phase: 1 tick = 100 years
    /// - Political phase: 1 tick = 10 years
    /// - Historical phase: 1 tick = 1 year
    /// </summary>
    long TicksPerCanonicalUnit { get; }

    /// <summary>
    /// Gets the domain layers that are active in the current phase.
    /// Only active layers emit events during simulation.
    /// </summary>
    IReadOnlySet<string> ActiveDomainLayers { get; }

    /// <summary>
    /// Transitions to the specified simulation phase.
    /// This changes the time scale and activates different domain layers.
    /// </summary>
    /// <param name="phase">The phase to transition to.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task TransitionToAsync(SimulationPhase phase, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs the current simulation phase for the specified number of ticks.
    /// Events are emitted according to the current phase's time scale and active layers.
    /// </summary>
    /// <param name="ticks">Number of ticks to simulate.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task RunTicksAsync(long ticks, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs the specified phase for the given number of ticks, temporarily switching
    /// to that phase and then returning to the previous phase.
    /// </summary>
    /// <param name="phase">The phase to run.</param>
    /// <param name="ticks">Number of ticks to simulate in that phase.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task RunPhaseAsync(SimulationPhase phase, long ticks, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a phase transition is allowed from the current phase to the target phase.
    /// Generally, transitions are only allowed forward (Geological → Biological → Cultural → etc.)
    /// unless explicitly overridden.
    /// </summary>
    /// <param name="targetPhase">The target phase to transition to.</param>
    /// <returns><c>true</c> if the transition is allowed; otherwise, <c>false</c>.</returns>
    bool CanTransitionTo(SimulationPhase targetPhase);
}
