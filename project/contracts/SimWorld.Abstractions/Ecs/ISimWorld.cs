namespace SimWorld.Abstractions.Ecs;

/// <summary>
/// Base interface for all simulation worlds in the multi-world ECS architecture.
/// Each world encapsulates an Arch ECS world and operates at its own tick rate.
/// </summary>
/// <remarks>
/// Per RFC-012, simulation is split into domain-aligned worlds:
/// - Physical World: Terrain, climate, hydrology (high frequency)
/// - Eco World: Species populations, migration, food webs (medium frequency)
/// - Socio-Cultural World: Cultures, politics, settlements, language (low frequency)
/// </remarks>
public interface ISimWorld : IDisposable
{
    /// <summary>
    /// Gets the domain name for logging and events.
    /// </summary>
    string DomainName { get; }

    /// <summary>
    /// Gets the current tick within this world's time scale.
    /// </summary>
    /// <remarks>
    /// This is the world-local tick, not the global canonical tick.
    /// Use <see cref="ITickMapper"/> to convert between local and global ticks.
    /// </remarks>
    long CurrentTick { get; }

    /// <summary>
    /// Gets whether this world is enabled for simulation.
    /// </summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Sets whether this world is enabled for simulation.
    /// </summary>
    /// <param name="enabled">True to enable, false to disable.</param>
    void SetEnabled(bool enabled);

    /// <summary>
    /// Steps the world forward by one tick.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// A list of events produced during this step.
    /// Events should not be directly written to the event store; the orchestrator handles persistence.
    /// </returns>
    /// <remarks>
    /// StepAsync must not directly write to the event store or external IO.
    /// All externalization must go through the orchestrator. This ensures
    /// ECS worlds remain pure and testable without database dependencies.
    /// </remarks>
    Task<IReadOnlyList<WorldEvent>> StepAsync(CancellationToken ct = default);

    /// <summary>
    /// Resets the world to its initial state.
    /// </summary>
    void Reset();
}
