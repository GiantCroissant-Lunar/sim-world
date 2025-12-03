using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Political;
using SimWorld.Time;

namespace SimWorld.Ecs.Systems.Political;

/// <summary>
/// System for handling state formation and dissolution events.
/// Manages StateFormed events when new political entities emerge.
/// </summary>
public sealed class StateFormationSystem : BaseSystem
{
    private readonly IStateRepository _stateRepository;
    private readonly string _worldId;

    public StateFormationSystem(
        SimulationWorld world,
        IEventStore eventStore,
        ICanonicalClock clock,
        IStateRepository stateRepository,
        string worldId)
        : base(world, eventStore, clock)
    {
        _stateRepository = stateRepository ?? throw new ArgumentNullException(nameof(stateRepository));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
    }

    public override Task UpdateAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Forms a new state from constituent regions and cultures.
    /// </summary>
    /// <param name="stateName">Name for the new state.</param>
    /// <param name="governmentType">Type of government.</param>
    /// <param name="successionType">Method of succession.</param>
    /// <param name="militaryDoctrine">Military strategic approach.</param>
    /// <param name="dominantCultureId">ID of the dominant culture.</param>
    /// <param name="capitalId">ID of the capital settlement.</param>
    /// <param name="controlledRegionIds">IDs of regions to control.</param>
    /// <param name="formationCause">Reason for state formation.</param>
    /// <param name="founderRulerId">Optional ID of the founding ruler.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The newly created state.</returns>
    public async Task<State> FormStateAsync(
        string stateName,
        GovernmentType governmentType,
        SuccessionType successionType,
        MilitaryDoctrine militaryDoctrine,
        string dominantCultureId,
        string capitalId,
        IEnumerable<string> controlledRegionIds,
        string formationCause,
        string? founderRulerId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(stateName)) throw new ArgumentException("State name required.", nameof(stateName));
        if (string.IsNullOrWhiteSpace(dominantCultureId)) throw new ArgumentException("Dominant culture ID required.", nameof(dominantCultureId));
        if (string.IsNullOrWhiteSpace(capitalId)) throw new ArgumentException("Capital ID required.", nameof(capitalId));
        if (string.IsNullOrWhiteSpace(formationCause)) throw new ArgumentException("Formation cause required.", nameof(formationCause));
        if (controlledRegionIds == null) throw new ArgumentNullException(nameof(controlledRegionIds));

        // Generate state ID
        var stateId = $"state_{Guid.NewGuid():N}";

        // Create the new state
        var newState = new State
        {
            Id = stateId,
            Name = stateName,
            GovernmentType = governmentType,
            SuccessionType = successionType,
            MilitaryDoctrine = militaryDoctrine,
            DominantCultureId = dominantCultureId,
            CapitalId = capitalId,
            ControlledRegionIds = controlledRegionIds.ToList().AsReadOnly(),
            Stability = CalculateInitialStability(governmentType, formationCause),
            Legitimacy = CalculateInitialLegitimacy(governmentType, formationCause),
            FoundedTick = Clock.CurrentTick.Value,
            CurrentRulerId = founderRulerId
        };

        var createdState = await _stateRepository.CreateAsync(newState, cancellationToken)
            .ConfigureAwait(false);

        await EmitStateFormedEventAsync(
            createdState,
            formationCause,
            founderRulerId,
            cancellationToken).ConfigureAwait(false);

        return createdState;
    }

    /// <summary>
    /// Dissolves an existing state, ending its political existence.
    /// </summary>
    /// <param name="stateId">The state to dissolve.</param>
    /// <param name="dissolutionCause">Reason for dissolution.</param>
    /// <param name="successorStateId">Optional ID of successor state.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The dissolved state with end tick set.</returns>
    public async Task<State> DissolveStateAsync(
        string stateId,
        string dissolutionCause,
        string? successorStateId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(stateId)) throw new ArgumentException("State ID required.", nameof(stateId));
        if (string.IsNullOrWhiteSpace(dissolutionCause)) throw new ArgumentException("Dissolution cause required.", nameof(dissolutionCause));

        var state = await _stateRepository.GetAsync(stateId, cancellationToken)
            .ConfigureAwait(false);

        if (state is null)
        {
            throw new InvalidOperationException($"State '{stateId}' not found.");
        }

        if (state.EndTick.HasValue)
        {
            throw new InvalidOperationException($"State '{stateId}' is already dissolved.");
        }

        var dissolvedState = state with
        {
            EndTick = Clock.CurrentTick.Value,
            Stability = 0.0,
            Legitimacy = 0.0,
            CurrentRulerId = null // Clear ruler on dissolution
        };

        await _stateRepository.UpdateAsync(dissolvedState, cancellationToken)
            .ConfigureAwait(false);

        await EmitStateDissolvedEventAsync(
            dissolvedState,
            dissolutionCause,
            successorStateId,
            cancellationToken).ConfigureAwait(false);

        return dissolvedState;
    }

    /// <summary>
    /// Merges multiple states into a single new state.
    /// </summary>
    /// <param name="mergedStateName">Name for the merged state.</param>
    /// <param name="constituentStateIds">IDs of states being merged.</param>
    /// <param name="governmentType">Government type for merged state.</param>
    /// <param name="dominantCultureId">ID of dominant culture.</param>
    /// <param name="capitalId">ID of capital settlement.</param>
    /// <param name="mergeType">Type of merge (e.g., "Conquest", "Union").</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The newly created merged state.</returns>
    public async Task<State> MergeStatesAsync(
        string mergedStateName,
        IEnumerable<string> constituentStateIds,
        GovernmentType governmentType,
        string dominantCultureId,
        string capitalId,
        string mergeType,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(mergedStateName)) throw new ArgumentException("Merged state name required.", nameof(mergedStateName));
        if (string.IsNullOrWhiteSpace(dominantCultureId)) throw new ArgumentException("Dominant culture ID required.", nameof(dominantCultureId));
        if (string.IsNullOrWhiteSpace(capitalId)) throw new ArgumentException("Capital ID required.", nameof(capitalId));
        if (string.IsNullOrWhiteSpace(mergeType)) throw new ArgumentException("Merge type required.", nameof(mergeType));
        if (constituentStateIds == null) throw new ArgumentNullException(nameof(constituentStateIds));

        var constituentStates = new List<State>();
        foreach (var stateId in constituentStateIds)
        {
            var state = await _stateRepository.GetAsync(stateId, cancellationToken)
                .ConfigureAwait(false);
            if (state != null && !state.EndTick.HasValue)
            {
                constituentStates.Add(state);
            }
        }

        if (constituentStates.Count == 0)
        {
            throw new InvalidOperationException("No valid constituent states found for merge.");
        }

        // Collect all controlled regions from constituent states
        var allControlledRegions = constituentStates
            .SelectMany(s => s.ControlledRegionIds)
            .Distinct()
            .ToList();

        // Create merged state
        var mergedState = await FormStateAsync(
            mergedStateName,
            governmentType,
            DetermineSuccessionType(governmentType, mergeType),
            DetermineMilitaryDoctrine(governmentType, mergeType),
            dominantCultureId,
            capitalId,
            allControlledRegions,
            $"State merge via {mergeType}",
            null,
            cancellationToken).ConfigureAwait(false);

        // Dissolve constituent states
        foreach (var constituentState in constituentStates)
        {
            await DissolveStateAsync(
                constituentState.Id,
                $"Merged into {mergedStateName}",
                mergedState.Id,
                cancellationToken).ConfigureAwait(false);
        }

        return mergedState;
    }

    /// <summary>
    /// Calculates the likelihood of state formation in a region based on conditions.
    /// </summary>
    /// <param name="regionId">The region to analyze.</param>
    /// <param name="dominantCultureId">The dominant culture in the region.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>State formation probability (0.0 to 1.0).</returns>
    public async Task<double> CalculateStateFormationProbabilityAsync(
        string regionId,
        string dominantCultureId,
        CancellationToken cancellationToken = default)
    {
        // Check if there's already a state controlling this region
        var existingStates = await _stateRepository.GetByRegionAsync(regionId, cancellationToken)
            .ConfigureAwait(false);

        if (existingStates.Any(s => !s.EndTick.HasValue))
        {
            return 0.0; // Region already controlled by active state
        }

        var probability = 0.0;

        // Base probability for unorganized regions
        probability += 0.1;

        // In a real implementation, this would consider:
        // - Population density
        // - Economic development
        // - Cultural cohesion
        // - External threats
        // - Resource availability

        return Math.Min(1.0, probability);
    }

    private static double CalculateInitialStability(GovernmentType governmentType, string formationCause)
    {
        var baseStability = governmentType switch
        {
            GovernmentType.Monarchy => 0.7,
            GovernmentType.Republic => 0.6,
            GovernmentType.Tribal => 0.5,
            GovernmentType.Federation => 0.4,
            GovernmentType.Theocracy => 0.8,
            GovernmentType.Military => 0.3,
            GovernmentType.Dictatorship => 0.6,
            _ => 0.5
        };

        // Adjust based on formation cause
        var causeModifier = formationCause.ToLowerInvariant() switch
        {
            "independence" or "revolution" => -0.2,
            "unification" or "union" => 0.1,
            "conquest" or "invasion" => -0.3,
            "colonization" => 0.2,
            "rebellion" => -0.1,
            _ => 0.0
        };

        return Math.Max(0.1, Math.Min(1.0, baseStability + causeModifier));
    }

    private static double CalculateInitialLegitimacy(GovernmentType governmentType, string formationCause)
    {
        var baseLegitimacy = governmentType switch
        {
            GovernmentType.Monarchy => 0.8,
            GovernmentType.Republic => 0.7,
            GovernmentType.Tribal => 0.6,
            GovernmentType.Federation => 0.5,
            GovernmentType.Theocracy => 0.9,
            GovernmentType.Military => 0.4,
            GovernmentType.Dictatorship => 0.3,
            _ => 0.5
        };

        // Adjust based on formation cause
        var causeModifier = formationCause.ToLowerInvariant() switch
        {
            "independence" or "revolution" => 0.1,
            "unification" or "union" => 0.2,
            "conquest" or "invasion" => -0.4,
            "colonization" => -0.2,
            "rebellion" => 0.0,
            _ => 0.0
        };

        return Math.Max(0.1, Math.Min(1.0, baseLegitimacy + causeModifier));
    }

    private static SuccessionType DetermineSuccessionType(GovernmentType governmentType, string mergeType)
    {
        return governmentType switch
        {
            GovernmentType.Monarchy => SuccessionType.Hereditary,
            GovernmentType.Republic => SuccessionType.Elective,
            GovernmentType.Theocracy => SuccessionType.Theocratic,
            GovernmentType.Military => SuccessionType.Conquest,
            GovernmentType.Tribal => SuccessionType.Meritocratic,
            _ => SuccessionType.Elective
        };
    }

    private static MilitaryDoctrine DetermineMilitaryDoctrine(GovernmentType governmentType, string mergeType)
    {
        if (mergeType.ToLowerInvariant() == "conquest")
        {
            return MilitaryDoctrine.Offensive;
        }

        return governmentType switch
        {
            GovernmentType.Military => MilitaryDoctrine.Offensive,
            GovernmentType.Theocracy => MilitaryDoctrine.Defensive,
            GovernmentType.Republic => MilitaryDoctrine.Balanced,
            GovernmentType.Federation => MilitaryDoctrine.Defensive,
            _ => MilitaryDoctrine.Balanced
        };
    }

    private async Task EmitStateFormedEventAsync(
        State state,
        string formationCause,
        string? founderRulerId,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            governmentType = state.GovernmentType.ToString(),
            successionType = state.SuccessionType.ToString(),
            militaryDoctrine = state.MilitaryDoctrine.ToString(),
            dominantCultureId = state.DominantCultureId,
            capitalId = state.CapitalId,
            controlledRegionIds = state.ControlledRegionIds.ToArray(),
            formationCause = formationCause,
            founderRulerId = founderRulerId,
            initialStability = state.Stability,
            initialLegitimacy = state.Legitimacy
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "StateFormed",
            DomainLayer = "Political",
            EntityType = "State",
            EntityId = state.Id,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"State '{state.Name}' formed via {formationCause}.",
            SignificanceScore = CalculateStateFormationSignificance(state, formationCause)
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }

    private async Task EmitStateDissolvedEventAsync(
        State state,
        string dissolutionCause,
        string? successorStateId,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            dissolutionCause = dissolutionCause,
            successorStateId = successorStateId,
            finalStability = state.Stability,
            finalLegitimacy = state.Legitimacy,
            durationTicks = Clock.CurrentTick.Value - state.FoundedTick
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "StateDissolved",
            DomainLayer = "Political",
            EntityType = "State",
            EntityId = state.Id,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"State '{state.Name}' dissolved due to {dissolutionCause}.",
            SignificanceScore = CalculateStateDissolutionSignificance(state, dissolutionCause)
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }

    private static int CalculateStateFormationSignificance(State state, string formationCause)
    {
        var causeSignificance = formationCause.ToLowerInvariant() switch
        {
            "independence" or "revolution" => 8,
            "unification" => 9,
            "conquest" => 7,
            "colonization" => 5,
            "rebellion" => 6,
            "union" => 7,
            "split" => 4,
            _ => 5
        };

        // Significance based on size (number of controlled regions)
        var sizeSignificance = Math.Min(3, state.ControlledRegionIds.Count);

        // Government type significance
        var govSignificance = state.GovernmentType switch
        {
            GovernmentType.Monarchy => 2,
            GovernmentType.Republic => 2,
            GovernmentType.Theocracy => 2,
            GovernmentType.Federation => 3,
            _ => 1
        };

        return Math.Min(10, causeSignificance + sizeSignificance + govSignificance);
    }

    private int CalculateStateDissolutionSignificance(State state, string dissolutionCause)
    {
        var causeSignificance = dissolutionCause.ToLowerInvariant() switch
        {
            "conquest" => 9,
            "collapse" => 8,
            "civilwar" => 10,
            "revolution" => 8,
            "merger" => 5,
            "fragmentation" => 7,
            _ => 6
        };

        // Significance based on state longevity
        var longevity = Clock.CurrentTick.Value - state.FoundedTick;
        var longevitySignificance = longevity > 1000 ? 3 : longevity > 500 ? 2 : longevity > 100 ? 1 : 0;

        // Significance based on size
        var sizeSignificance = Math.Min(2, state.ControlledRegionIds.Count);

        return Math.Min(10, causeSignificance + longevitySignificance + sizeSignificance);
    }
}
