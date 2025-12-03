using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Ecs;

/// <summary>
/// Schedules and executes <see cref="BaseSystem"/> instances in a deterministic
/// order, with optional filtering by simulation phase.
/// </summary>
public sealed class SystemScheduler
{
    /// <summary>
    /// Internal registration record that associates a system with its phase.
    /// </summary>
    private sealed class Registration
    {
        public Registration(BaseSystem system, string phase)
        {
            System = system ?? throw new ArgumentNullException(nameof(system));
            Phase = phase ?? throw new ArgumentNullException(nameof(phase));
        }

        /// <summary>
        /// Gets the registered system instance.
        /// </summary>
        public BaseSystem System { get; }

        /// <summary>
        /// Gets the phase name associated with the system.
        /// </summary>
        public string Phase { get; }
    }

    private readonly List<Registration> _systems = new();

    /// <summary>
    /// Gets the current phase name used when filtering systems for execution,
    /// or <c>null</c> when no phase filter is active.
    /// </summary>
    public string? CurrentPhase { get; private set; }

    /// <summary>
    /// Sets the current phase used to filter systems when running
    /// <see cref="RunCurrentPhaseAsync"/>.
    /// </summary>
    /// <param name="phase">The phase name to activate.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="phase"/> is <c>null</c>.</exception>
    public void SetPhase(string phase)
    {
        if (phase is null)
        {
            throw new ArgumentNullException(nameof(phase));
        }

        CurrentPhase = phase;
    }

    /// <summary>
    /// Registers a system to be executed by the scheduler.
    /// </summary>
    /// <param name="system">The system to register.</param>
    /// <param name="phase">The phase name associated with the system.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="system"/> or <paramref name="phase"/> is <c>null</c>.
    /// </exception>
    public void AddSystem(BaseSystem system, string phase)
    {
        if (system is null)
        {
            throw new ArgumentNullException(nameof(system));
        }

        if (phase is null)
        {
            throw new ArgumentNullException(nameof(phase));
        }

        _systems.Add(new Registration(system, phase));
    }

    /// <summary>
    /// Gets the systems currently registered with the scheduler in their
    /// execution order.
    /// </summary>
    public IReadOnlyList<BaseSystem> Systems
    {
        get
        {
            var result = new BaseSystem[_systems.Count];
            for (var i = 0; i < _systems.Count; i++)
            {
                result[i] = _systems[i].System;
            }

            return result;
        }
    }

    /// <summary>
    /// Executes all registered systems in their registration order.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel execution.</param>
    public async Task RunAllAsync(CancellationToken cancellationToken = default)
    {
        foreach (var registration in _systems)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await registration.System.UpdateAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Executes only those systems whose phase matches the
    /// currently active <see cref="CurrentPhase"/>.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel execution.</param>
    public async Task RunCurrentPhaseAsync(CancellationToken cancellationToken = default)
    {
        if (CurrentPhase is null)
        {
            return;
        }

        foreach (var registration in _systems)
        {
            if (!string.Equals(registration.Phase, CurrentPhase, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            cancellationToken.ThrowIfCancellationRequested();
            await registration.System.UpdateAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
