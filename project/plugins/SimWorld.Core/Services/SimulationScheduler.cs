using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Spatial.Abstractions;

namespace SimWorld.Core.Services;

/// <summary>
/// Default implementation of <see cref="ISimulationScheduler"/> that manages
/// simulation phase transitions and time scaling.
/// </summary>
public sealed class SimulationScheduler : ISimulationScheduler
{
    private static readonly IReadOnlyDictionary<SimulationPhase, long> DefaultTicksPerUnit =
        new Dictionary<SimulationPhase, long>
        {
            [SimulationPhase.Geological] = EarthDefaults.TickRates.GeologicalTickYears,
            [SimulationPhase.Biological] = EarthDefaults.TickRates.BiologicalTickYears,
            [SimulationPhase.Cultural] = EarthDefaults.TickRates.CulturalTickYears,
            [SimulationPhase.Political] = EarthDefaults.TickRates.PoliticalTickYears,
            [SimulationPhase.Historical] = EarthDefaults.TickRates.HistoricalTickYears
        };

    private static readonly IReadOnlyDictionary<SimulationPhase, HashSet<string>> DefaultActiveLayers =
        new Dictionary<SimulationPhase, HashSet<string>>
        {
            [SimulationPhase.Geological] = new HashSet<string>(StringComparer.Ordinal)
            {
                "World", "Spatial", "Geology", "Climate", "Hydrology"
            },
            [SimulationPhase.Biological] = new HashSet<string>(StringComparer.Ordinal)
            {
                "World", "Spatial", "Geology", "Climate", "Hydrology", "Species"
            },
            [SimulationPhase.Cultural] = new HashSet<string>(StringComparer.Ordinal)
            {
                "World", "Spatial", "Climate", "Species", "Culture", "Settlement", "Language"
            },
            [SimulationPhase.Political] = new HashSet<string>(StringComparer.Ordinal)
            {
                "World", "Spatial", "Climate", "Species", "Culture", "Settlement", "Political", "Language"
            },
            [SimulationPhase.Historical] = new HashSet<string>(StringComparer.Ordinal)
            {
                "World", "Spatial", "Geology", "Climate", "Hydrology", "Species",
                "Culture", "Settlement", "Political", "Language"
            }
        };

    private readonly Func<SimulationPhase, long, CancellationToken, Task>? _tickExecutor;
    private readonly Func<SimulationPhase, SimulationPhase, CancellationToken, Task>? _transitionHandler;
    private SimulationPhase _currentPhase;

    /// <summary>
    /// Initializes a new instance of the <see cref="SimulationScheduler"/> class.
    /// </summary>
    /// <param name="initialPhase">The initial simulation phase.</param>
    /// <param name="tickExecutor">Optional callback invoked when running ticks.</param>
    /// <param name="transitionHandler">Optional callback invoked on phase transitions.</param>
    public SimulationScheduler(
        SimulationPhase initialPhase = SimulationPhase.Geological,
        Func<SimulationPhase, long, CancellationToken, Task>? tickExecutor = null,
        Func<SimulationPhase, SimulationPhase, CancellationToken, Task>? transitionHandler = null)
    {
        _currentPhase = initialPhase;
        _tickExecutor = tickExecutor;
        _transitionHandler = transitionHandler;
    }

    /// <inheritdoc />
    public SimulationPhase CurrentPhase => _currentPhase;

    /// <inheritdoc />
    public long TicksPerCanonicalUnit => DefaultTicksPerUnit[_currentPhase];

    /// <inheritdoc />
    public IReadOnlySet<string> ActiveDomainLayers => DefaultActiveLayers[_currentPhase];

    /// <inheritdoc />
    public async Task TransitionToAsync(SimulationPhase phase, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!CanTransitionTo(phase))
        {
            throw new InvalidOperationException(
                $"Cannot transition from {_currentPhase} to {phase}. " +
                "Phase transitions must generally proceed forward.");
        }

        var previousPhase = _currentPhase;
        _currentPhase = phase;

        if (_transitionHandler is not null)
        {
            await _transitionHandler(previousPhase, phase, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public async Task RunTicksAsync(long ticks, CancellationToken cancellationToken = default)
    {
        if (ticks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ticks), "Ticks must be positive.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (_tickExecutor is not null)
        {
            await _tickExecutor(_currentPhase, ticks, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public async Task RunPhaseAsync(SimulationPhase phase, long ticks, CancellationToken cancellationToken = default)
    {
        if (ticks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ticks), "Ticks must be positive.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var previousPhase = _currentPhase;

        try
        {
            _currentPhase = phase;

            if (_tickExecutor is not null)
            {
                await _tickExecutor(phase, ticks, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            _currentPhase = previousPhase;
        }
    }

    /// <inheritdoc />
    public bool CanTransitionTo(SimulationPhase targetPhase)
    {
        // Allow same-phase (no-op)
        if (targetPhase == _currentPhase)
        {
            return true;
        }

        // Generally allow forward transitions only
        // Geological(0) → Biological(1) → Cultural(2) → Political(3) → Historical(4)
        return targetPhase > _currentPhase;
    }

    /// <summary>
    /// Gets the time scale description for display purposes.
    /// </summary>
    /// <param name="phase">The phase to describe.</param>
    /// <returns>Human-readable time scale description.</returns>
    public static string GetTimeScaleDescription(SimulationPhase phase)
    {
        return phase switch
        {
            SimulationPhase.Geological => $"1 tick = {EarthDefaults.TickRates.GeologicalTickYears:N0} years",
            SimulationPhase.Biological => $"1 tick = {EarthDefaults.TickRates.BiologicalTickYears:N0} years",
            SimulationPhase.Cultural => $"1 tick = {EarthDefaults.TickRates.CulturalTickYears:N0} years",
            SimulationPhase.Political => $"1 tick = {EarthDefaults.TickRates.PoliticalTickYears:N0} years",
            SimulationPhase.Historical => $"1 tick = {EarthDefaults.TickRates.HistoricalTickYears:N0} year",
            _ => "Unknown time scale"
        };
    }
}
