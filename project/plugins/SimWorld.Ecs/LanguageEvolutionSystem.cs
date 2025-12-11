using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Language.Abstractions.Models;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;
using SimWorld.Time;
using RulesEngine.Models;

namespace SimWorld.Ecs;

/// <summary>
/// Thin orchestration system for the LANGUAGE domain. It coordinates one or more
/// underlying <see cref="BaseSystem"/> instances (e.g., <c>SoundChangeSystem</c>,
/// future lexeme generation or script reform systems) and exposes them as a
/// single ECS system that can be scheduled for a given simulation phase.
/// </summary>
public sealed class LanguageEvolutionSystem : BaseSystem
{
    private readonly IReadOnlyList<BaseSystem> _systems;
    private readonly RulesEngine.RulesEngine? _rulesEngine;

    /// <summary>
    /// Initializes a new instance of the <see cref="LanguageEvolutionSystem"/> class.
    /// </summary>
    /// <param name="world">The simulation world shared by all language systems.</param>
    /// <param name="eventStore">Event store used for emitting world events.</param>
    /// <param name="clock">Canonical clock for simulation time.</param>
    /// <param name="systems">
    /// Ordered list of language-domain systems to execute as part of language
    /// evolution. These systems are expected to share the same world, event store,
    /// and clock as this orchestrator.
    /// </param>
    public LanguageEvolutionSystem(
        SimulationWorld world,
        IEventStore eventStore,
        ICanonicalClock clock,
        IReadOnlyList<BaseSystem> systems,
        RulesEngine.RulesEngine? rulesEngine = null)
        : base(world, eventStore, clock)
    {
        _systems = systems ?? throw new ArgumentNullException(nameof(systems));
        _rulesEngine = rulesEngine;
    }

    /// <inheritdoc />
    public override async Task UpdateAsync(CancellationToken cancellationToken = default)
    {
        foreach (var system in _systems)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await system.UpdateAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task EvolveLanguageAsync(
        LanguageModel language,
        WorldContext context,
        long tick,
        CancellationToken cancellationToken = default)
    {
        if (language is null) throw new ArgumentNullException(nameof(language));
        if (context is null) throw new ArgumentNullException(nameof(context));
        if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));

        cancellationToken.ThrowIfCancellationRequested();

        if (_rulesEngine is null)
        {
            await UpdateAsync(cancellationToken).ConfigureAwait(false);
            return;
        }

        var results = await _rulesEngine
            .ExecuteAllRulesAsync("LanguageEvolutionPolicies", language, context)
            .ConfigureAwait(false);

        var runSoundChange = false;
        var runScriptReform = false;
        var runLanguageSplit = false;

        foreach (var result in results)
        {
            if (!result.IsSuccess)
            {
                continue;
            }

            var successEvent = result.Rule?.SuccessEvent;
            if (string.IsNullOrWhiteSpace(successEvent))
            {
                continue;
            }

            if (string.Equals(successEvent, "TriggerSoundChange", StringComparison.OrdinalIgnoreCase))
            {
                runSoundChange = true;
            }
            else if (string.Equals(successEvent, "TriggerScriptReform", StringComparison.OrdinalIgnoreCase))
            {
                runScriptReform = true;
            }
            else if (string.Equals(successEvent, "TriggerLanguageSplit", StringComparison.OrdinalIgnoreCase))
            {
                runLanguageSplit = true;
            }
        }

        if (!runSoundChange && !runScriptReform && !runLanguageSplit)
        {
            return;
        }

        var soundChangeSystem = _systems.Count > 0 ? _systems[0] : null;
        var scriptReformSystem = _systems.Count > 1 ? _systems[1] : null;
        var languageSplitSystem = _systems.Count > 2 ? _systems[2] : null;

        if (runSoundChange && soundChangeSystem is not null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await soundChangeSystem.UpdateAsync(cancellationToken).ConfigureAwait(false);
        }

        if (runScriptReform && scriptReformSystem is not null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await scriptReformSystem.UpdateAsync(cancellationToken).ConfigureAwait(false);
        }

        if (runLanguageSplit && languageSplitSystem is not null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await languageSplitSystem.UpdateAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
