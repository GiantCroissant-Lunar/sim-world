using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Political;
using SimWorld.Time;

namespace SimWorld.Ecs.Systems.Political;

/// <summary>
/// System for handling treaties and diplomatic agreements between states.
/// Manages TreatySigned events for formal diplomatic arrangements.
/// </summary>
public sealed class TreatySystem : BaseSystem
{
    private readonly IStateRepository _stateRepository;
    private readonly string _worldId;

    public TreatySystem(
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
    /// Signs a treaty between multiple states.
    /// </summary>
    /// <param name="treatyName">Name of the treaty.</param>
    /// <param name="signatoryStateIds">IDs of states signing the treaty.</param>
    /// <param name="treatyType">Type of treaty (e.g., "Trade", "Defense", "NonAggression").</param>
    /// <param name="terms">Terms and conditions of the treaty.</param>
    /// <param name="durationTicks">Optional duration in ticks (null for permanent).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated signatory states.</returns>
    public async Task<IReadOnlyList<State>> SignTreatyAsync(
        string treatyName,
        IEnumerable<string> signatoryStateIds,
        string treatyType,
        IEnumerable<string> terms,
        long? durationTicks = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(treatyName)) throw new ArgumentException("Treaty name required.", nameof(treatyName));
        if (string.IsNullOrWhiteSpace(treatyType)) throw new ArgumentException("Treaty type required.", nameof(treatyType));
        if (signatoryStateIds == null) throw new ArgumentNullException(nameof(signatoryStateIds));
        if (terms == null) throw new ArgumentNullException(nameof(terms));

        var signatoryStates = new List<State>();
        foreach (var stateId in signatoryStateIds)
        {
            var state = await _stateRepository.GetAsync(stateId, cancellationToken)
                .ConfigureAwait(false);
            if (state != null && !state.EndTick.HasValue)
            {
                signatoryStates.Add(state);
            }
        }

        if (signatoryStates.Count < 2)
        {
            throw new InvalidOperationException("At least two valid signatory states are required for a treaty.");
        }

        // In a real implementation, we'd create a separate Treaty entity
        // For now, just emit the event and update state relationships if needed

        await EmitTreatySignedEventAsync(
            treatyName,
            signatoryStates,
            treatyType,
            terms,
            durationTicks,
            cancellationToken).ConfigureAwait(false);

        return signatoryStates.AsReadOnly();
    }

    /// <summary>
    /// Signs a bilateral trade agreement between two states.
    /// </summary>
    /// <param name="stateAId">First state.</param>
    /// <param name="stateBId">Second state.</param>
    /// <param name="tradeGoods">Types of goods to be traded.</param>
    /// <param name="tariffRates">Optional tariff rates.</param>
    /// <param name="durationTicks">Duration of agreement.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated states.</returns>
    public async Task<(State stateA, State stateB)> SignTradeAgreementAsync(
        string stateAId,
        string stateBId,
        IEnumerable<string> tradeGoods,
        Dictionary<string, double>? tariffRates = null,
        long? durationTicks = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(stateAId)) throw new ArgumentException("State A ID required.", nameof(stateAId));
        if (string.IsNullOrWhiteSpace(stateBId)) throw new ArgumentException("State B ID required.", nameof(stateBId));
        if (tradeGoods == null) throw new ArgumentNullException(nameof(tradeGoods));

        var stateA = await _stateRepository.GetAsync(stateAId, cancellationToken)
            .ConfigureAwait(false);
        var stateB = await _stateRepository.GetAsync(stateBId, cancellationToken)
            .ConfigureAwait(false);

        if (stateA is null)
        {
            throw new InvalidOperationException($"State '{stateAId}' not found.");
        }

        if (stateB is null)
        {
            throw new InvalidOperationException($"State '{stateBId}' not found.");
        }

        var terms = new List<string> { $"Trade goods: {string.Join(", ", tradeGoods)}" };

        if (tariffRates != null && tariffRates.Any())
        {
            terms.Add($"Tariff rates: {string.Join(", ", tariffRates.Select(kvp => $"{kvp.Key}: {kvp.Value:F2}"))}");
        }

        await SignTreatyAsync(
            $"{stateA.Name}-{stateB.Name} Trade Agreement",
            new[] { stateAId, stateBId },
            "Trade",
            terms,
            durationTicks,
            cancellationToken).ConfigureAwait(false);

        return (stateA, stateB);
    }

    /// <summary>
    /// Signs a defense pact between states.
    /// </summary>
    /// <param name="signatoryStateIds">IDs of states signing the defense pact.</param>
    /// <param name="mutualDefense">Whether defense is mutual.</param>
    /// <param name="aggressionClause">Whether pact includes aggression clause.</param>
    /// <param name="durationTicks">Duration of pact.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated signatory states.</returns>
    public async Task<IReadOnlyList<State>> SignDefensePactAsync(
        IEnumerable<string> signatoryStateIds,
        bool mutualDefense = true,
        bool aggressionClause = false,
        long? durationTicks = null,
        CancellationToken cancellationToken = default)
    {
        if (signatoryStateIds == null) throw new ArgumentNullException(nameof(signatoryStateIds));

        var terms = new List<string>();
        if (mutualDefense)
        {
            terms.Add("Mutual defense obligation");
        }

        if (aggressionClause)
        {
            terms.Add("Aggression clause - attack on one is attack on all");
        }
        else
        {
            terms.Add("Defense clause - defense against external aggression");
        }

        var signatoryStates = await SignTreatyAsync(
            "Defense Pact",
            signatoryStateIds,
            "Defense",
            terms,
            durationTicks,
            cancellationToken).ConfigureAwait(false);

        return signatoryStates;
    }

    /// <summary>
    /// Signs a non-aggression pact between states.
    /// </summary>
    /// <param name="signatoryStateIds">IDs of states signing the pact.</param>
    /// <param name="durationTicks">Duration of pact.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated signatory states.</returns>
    public async Task<IReadOnlyList<State>> SignNonAggressionPactAsync(
        IEnumerable<string> signatoryStateIds,
        long? durationTicks = null,
        CancellationToken cancellationToken = default)
    {
        if (signatoryStateIds == null) throw new ArgumentNullException(nameof(signatoryStateIds));

        var terms = new List<string>
        {
            "Non-aggression obligation",
            "No military hostilities between signatories",
            "Peaceful dispute resolution"
        };

        var signatoryStates = await SignTreatyAsync(
            "Non-Aggression Pact",
            signatoryStateIds,
            "NonAggression",
            terms,
            durationTicks,
            cancellationToken).ConfigureAwait(false);

        return signatoryStates;
    }

    /// <summary>
    /// Signs a cultural exchange agreement between states.
    /// </summary>
    /// <param name="stateAId">First state.</param>
    /// <param name="stateBId">Second state.</param>
    /// <param name="exchangeTypes">Types of cultural exchange.</param>
    /// <param name="durationTicks">Duration of agreement.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated states.</returns>
    public async Task<(State stateA, State stateB)> SignCulturalExchangeAgreementAsync(
        string stateAId,
        string stateBId,
        IEnumerable<string> exchangeTypes,
        long? durationTicks = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(stateAId)) throw new ArgumentException("State A ID required.", nameof(stateAId));
        if (string.IsNullOrWhiteSpace(stateBId)) throw new ArgumentException("State B ID required.", nameof(stateBId));
        if (exchangeTypes == null) throw new ArgumentNullException(nameof(exchangeTypes));

        var stateA = await _stateRepository.GetAsync(stateAId, cancellationToken)
            .ConfigureAwait(false);
        var stateB = await _stateRepository.GetAsync(stateBId, cancellationToken)
            .ConfigureAwait(false);

        if (stateA is null)
        {
            throw new InvalidOperationException($"State '{stateAId}' not found.");
        }

        if (stateB is null)
        {
            throw new InvalidOperationException($"State '{stateBId}' not found.");
        }

        var terms = new List<string> { $"Cultural exchange: {string.Join(", ", exchangeTypes)}" };

        await SignTreatyAsync(
            $"{stateA.Name}-{stateB.Name} Cultural Exchange",
            new[] { stateAId, stateBId },
            "CulturalExchange",
            terms,
            durationTicks,
            cancellationToken).ConfigureAwait(false);

        return (stateA, stateB);
    }

    /// <summary>
    /// Calculates treaty likelihood between states based on diplomatic factors.
    /// </summary>
    /// <param name="stateAId">First state.</param>
    /// <param name="stateBId">Second state.</param>
    /// <param name="treatyType">Type of treaty being considered.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Treaty formation probability (0.0 to 1.0).</returns>
    public async Task<double> CalculateTreatyProbabilityAsync(
        string stateAId,
        string stateBId,
        string treatyType,
        CancellationToken cancellationToken = default)
    {
        var stateA = await _stateRepository.GetAsync(stateAId, cancellationToken)
            .ConfigureAwait(false);
        var stateB = await _stateRepository.GetAsync(stateBId, cancellationToken)
            .ConfigureAwait(false);

        if (stateA is null || stateB is null)
        {
            return 0.0;
        }

        var probability = 0.0;

        // Base probability
        probability += 0.2;

        // Government compatibility
        var govCompatibility = CalculateGovernmentCompatibility(stateA.GovernmentType, stateB.GovernmentType);
        probability += govCompatibility * 0.3;

        // Military doctrine compatibility
        var doctrineCompatibility = CalculateDoctrineCompatibility(stateA.MilitaryDoctrine, stateB.MilitaryDoctrine);
        probability += doctrineCompatibility * 0.2;

        // Cultural factors (same dominant culture increases probability)
        if (stateA.DominantCultureId == stateB.DominantCultureId)
        {
            probability += 0.2;
        }

        // Treaty type factors
        var treatyModifier = treatyType.ToLowerInvariant() switch
        {
            "trade" => 0.1, // Trade agreements are common
            "defense" => -0.1, // Defense pacts are more serious
            "nonaggression" => 0.2, // Non-aggression pacts are relatively common
            "culturalexchange" => 0.15, // Cultural exchanges are moderately common
            "alliance" => -0.2, // Full alliances are serious commitments
            _ => 0.0
        };
        probability += treatyModifier;

        // War status (states at war less likely to sign treaties)
        if (stateA.AtWarWithStateIds.Contains(stateBId) || stateB.AtWarWithStateIds.Contains(stateAId))
        {
            probability -= 0.4;
        }

        // Alliance status (allied states more likely to sign treaties)
        if (stateA.AlliedStateIds.Contains(stateBId) || stateB.AlliedStateIds.Contains(stateAId))
        {
            probability += 0.3;
        }

        return Math.Max(0.0, Math.Min(1.0, probability));
    }

    private static double CalculateGovernmentCompatibility(GovernmentType govA, GovernmentType govB)
    {
        return (govA, govB) switch
        {
            (GovernmentType.Republic, GovernmentType.Republic) => 0.9,
            (GovernmentType.Monarchy, GovernmentType.Monarchy) => 0.8,
            (GovernmentType.Theocracy, GovernmentType.Theocracy) => 0.9,
            (GovernmentType.Republic, GovernmentType.Federation) => 0.7,
            (GovernmentType.Federation, GovernmentType.Republic) => 0.7,
            (GovernmentType.Tribal, GovernmentType.Tribal) => 0.8,
            (GovernmentType.Dictatorship, GovernmentType.Military) => 0.6,
            (GovernmentType.Military, GovernmentType.Dictatorship) => 0.6,
            (GovernmentType.Monarchy, GovernmentType.Theocracy) => 0.5,
            (GovernmentType.Theocracy, GovernmentType.Monarchy) => 0.5,
            (GovernmentType.Dictatorship, GovernmentType.Dictatorship) => 0.7,
            (GovernmentType.Colony, _) => 0.2, // Colonies have limited sovereignty
            (_, GovernmentType.Colony) => 0.2,
            _ => 0.4
        };
    }

    private static double CalculateDoctrineCompatibility(MilitaryDoctrine doctrineA, MilitaryDoctrine doctrineB)
    {
        return (doctrineA, doctrineB) switch
        {
            (MilitaryDoctrine.Defensive, MilitaryDoctrine.Defensive) => 0.9,
            (MilitaryDoctrine.Balanced, MilitaryDoctrine.Balanced) => 0.8,
            (MilitaryDoctrine.Offensive, MilitaryDoctrine.Offensive) => 0.7, // Offensive states may be rivals
            (MilitaryDoctrine.Defensive, MilitaryDoctrine.Balanced) => 0.7,
            (MilitaryDoctrine.Balanced, MilitaryDoctrine.Defensive) => 0.7,
            (MilitaryDoctrine.Naval, MilitaryDoctrine.Naval) => 0.8,
            (MilitaryDoctrine.Mercantile, MilitaryDoctrine.Mercantile) => 0.9,
            (MilitaryDoctrine.Siege, MilitaryDoctrine.Defensive) => 0.6,
            (MilitaryDoctrine.Mobile, MilitaryDoctrine.Offensive) => 0.6,
            (MilitaryDoctrine.Guerrilla, MilitaryDoctrine.Defensive) => 0.7,
            _ => 0.5
        };
    }

    private async Task EmitTreatySignedEventAsync(
        string treatyName,
        IReadOnlyList<State> signatoryStates,
        string treatyType,
        IEnumerable<string> terms,
        long? durationTicks,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var primarySignatoryId = signatoryStates.Count > 0
            ? signatoryStates[0].Id
            : throw new InvalidOperationException("Treaty must have at least one signatory.");

        var payload = new
        {
            treatyName = treatyName,
            signatoryStateIds = signatoryStates.Select(s => s.Id).ToArray(),
            signatoryNames = signatoryStates.Select(s => s.Name).ToArray(),
            treatyType = treatyType,
            terms = terms.ToArray(),
            durationTicks = durationTicks,
            expirationTick = durationTicks.HasValue ? Clock.CurrentTick.Value + durationTicks.Value : (long?)null,
            signatoryGovernmentTypes = signatoryStates.Select(s => s.GovernmentType.ToString()).ToArray(),
            signatoryMilitaryDoctrines = signatoryStates.Select(s => s.MilitaryDoctrine.ToString()).ToArray()
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "TreatySigned",
            DomainLayer = "Political",
            EntityType = "State",
            EntityId = primarySignatoryId, // Primary signatory
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"Treaty '{treatyName}' signed between {string.Join(", ", signatoryStates.Select(s => s.Name))}.",
            SignificanceScore = CalculateTreatySignificance(signatoryStates, treatyType, terms.Count())
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }

    private static int CalculateTreatySignificance(IReadOnlyList<State> signatoryStates, string treatyType, int termCount)
    {
        var typeSignificance = treatyType.ToLowerInvariant() switch
        {
            "defense" or "alliance" => 8,
            "trade" => 4,
            "nonaggression" => 5,
            "culturalexchange" => 3,
            "mutualaid" => 6,
            "vassalage" => 7,
            "union" => 9,
            "confederation" => 8,
            "marriage" => 6,
            "research" => 4,
            _ => 5
        };

        // Significance based on number of signatories
        var signatorySignificance = signatoryStates.Count switch
        {
            2 => 1,
            3 => 2,
            4 => 3,
            >= 5 => 4,
            _ => 1
        };

        // Significance based on state power (size)
        var powerSignificance = Math.Min(3, signatoryStates.Sum(s => s.ControlledRegionIds.Count));

        // Complexity based on number of terms
        var complexitySignificance = Math.Min(2, termCount / 3);

        return Math.Min(10, typeSignificance + signatorySignificance + powerSignificance + complexitySignificance);
    }
}
