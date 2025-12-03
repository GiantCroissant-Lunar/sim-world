namespace SimWorld.Abstractions.Ecs;

/// <summary>
/// Orchestrates simulation phases across all ECS worlds.
/// Manages world stepping, event flow, and causality processing.
/// </summary>
/// <remarks>
/// Per RFC-012 §4, the orchestrator:
/// 1. Steps Physical World (high frequency)
/// 2. Steps Eco World (medium frequency)
/// 3. Runs causality engine on events
/// 4. Steps Socio-Cultural World (low frequency)
/// 5. Commits all events to the store
///
/// Cross-world communication is ALWAYS mediated by:
/// - WorldEvent log (RFC-002)
/// - Projected views / Arango collections (RFC-009)
/// - Causality rules (RFC-010)
/// </remarks>
public interface IMultiWorldOrchestrator
{
    /// <summary>
    /// Gets the current global simulation tick.
    /// </summary>
    long GlobalTick { get; }

    /// <summary>
    /// Gets the simulation configuration.
    /// </summary>
    MultiWorldSimulationConfig Config { get; }

    /// <summary>
    /// Gets the world registry.
    /// </summary>
    IWorldRegistry WorldRegistry { get; }

    /// <summary>
    /// Gets the tick mapper.
    /// </summary>
    ITickMapper TickMapper { get; }

    /// <summary>
    /// Runs one complete simulation cycle.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>All events produced during this cycle.</returns>
    Task<IReadOnlyList<WorldEvent>> RunCycleAsync(CancellationToken ct = default);

    /// <summary>
    /// Runs simulation until a condition is met or tick limit reached.
    /// </summary>
    /// <param name="stopCondition">Condition that returns true when simulation should stop.</param>
    /// <param name="maxTicks">Maximum number of global ticks to run.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Result containing all events and stop reason.</returns>
    Task<SimulationResult> RunUntilAsync(
        Func<long, bool> stopCondition,
        long maxTicks,
        CancellationToken ct = default);

    /// <summary>
    /// Enables or disables an individual world for debugging.
    /// </summary>
    /// <param name="domainName">The domain name of the world.</param>
    /// <param name="enabled">Whether the world should be enabled.</param>
    void SetWorldEnabled(string domainName, bool enabled);

    /// <summary>
    /// Initializes all worlds with heightfield and initial state.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Events from initialization.</returns>
    Task<IReadOnlyList<WorldEvent>> InitializeAsync(CancellationToken ct = default);
}

/// <summary>
/// Configuration for multi-world simulation.
/// </summary>
/// <param name="PhysicalTicksPerCycle">Number of physical world ticks per cycle.</param>
/// <param name="EcoTicksPerCycle">Number of eco world ticks per cycle.</param>
/// <param name="SocioCulturalTicksPerCycle">Number of socio-cultural world ticks per cycle.</param>
/// <param name="RunCausalityBetweenPhases">Whether to run causality engine between phases.</param>
public record MultiWorldSimulationConfig(
    int PhysicalTicksPerCycle = 10,
    int EcoTicksPerCycle = 1,
    int SocioCulturalTicksPerCycle = 1,
    bool RunCausalityBetweenPhases = true);

/// <summary>
/// Result of a simulation run.
/// </summary>
/// <param name="Events">All events produced during the run.</param>
/// <param name="FinalGlobalTick">The final global tick when simulation stopped.</param>
/// <param name="StopReason">Why the simulation stopped.</param>
public record SimulationResult(
    IReadOnlyList<WorldEvent> Events,
    long FinalGlobalTick,
    SimulationStopReason StopReason);

/// <summary>
/// Reasons why a simulation run stopped.
/// </summary>
public enum SimulationStopReason
{
    /// <summary>Stop condition was met.</summary>
    ConditionMet,

    /// <summary>Maximum tick limit was reached.</summary>
    MaxTicksReached,

    /// <summary>Simulation was cancelled.</summary>
    Cancelled,

    /// <summary>An error occurred.</summary>
    Error
}
