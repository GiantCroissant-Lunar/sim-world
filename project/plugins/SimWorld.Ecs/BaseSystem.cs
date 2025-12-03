using System;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Time;

namespace SimWorld.Ecs;

/// <summary>
/// Abstract base class for ECS systems operating on a <see cref="SimulationWorld"/>.
/// Provides access to the world, event store, and canonical clock.
/// </summary>
public abstract class BaseSystem
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BaseSystem"/> class.
    /// </summary>
    /// <param name="world">The simulation world that this system operates on.</param>
    /// <param name="eventStore">The event store used to emit world events.</param>
    /// <param name="clock">The canonical clock used for simulation time.</param>
    /// <exception cref="ArgumentNullException">Thrown when any dependency is <c>null</c>.</exception>
    protected BaseSystem(SimulationWorld world, IEventStore eventStore, ICanonicalClock clock)
    {
        World = world ?? throw new ArgumentNullException(nameof(world));
        EventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
        Clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Gets the simulation world that this system operates on.
    /// </summary>
    protected SimulationWorld World { get; }

    /// <summary>
    /// Gets the event store used to emit world events.
    /// </summary>
    protected IEventStore EventStore { get; }

    /// <summary>
    /// Gets the canonical clock used for simulation time.
    /// </summary>
    protected ICanonicalClock Clock { get; }

    /// <summary>
    /// Executes a single update step for this system.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the update.</param>
    /// <returns>A task that completes when the update has finished.</returns>
    public abstract Task UpdateAsync(CancellationToken cancellationToken = default);
}
