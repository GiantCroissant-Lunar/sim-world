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
/// System for handling warfare and conflicts between states.
/// Manages WarDeclared and PeaceTreaty events for state conflicts.
/// </summary>
public sealed class WarSystem : BaseSystem
{
    private readonly IStateRepository _stateRepository;
    private readonly string _worldId;

    public WarSystem(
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
    /// Declares war between two states.
    /// </summary>
    /// <param name="attackerStateId">The state declaring war.</param>
    /// <param name="defenderStateId">The state being attacked.</param>
    /// <param name="casusBelli">Reason for war declaration.</param>
    /// <param name="warGoals">Optional war objectives.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated attacker and defender states.</returns>
    public async Task<(State attacker, State defender)> DeclareWarAsync(
        string attackerStateId,
        string defenderStateId,
        string casusBelli,
        IEnumerable<string>? warGoals = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(attackerStateId)) throw new ArgumentException("Attacker state ID required.", nameof(attackerStateId));
        if (string.IsNullOrWhiteSpace(defenderStateId)) throw new ArgumentException("Defender state ID required.", nameof(defenderStateId));
        if (string.IsNullOrWhiteSpace(casusBelli)) throw new ArgumentException("Casus belli required.", nameof(casusBelli));

        var attacker = await _stateRepository.GetAsync(attackerStateId, cancellationToken)
            .ConfigureAwait(false);
        var defender = await _stateRepository.GetAsync(defenderStateId, cancellationToken)
            .ConfigureAwait(false);

        if (attacker is null)
        {
            throw new InvalidOperationException($"Attacker state '{attackerStateId}' not found.");
        }

        if (defender is null)
        {
            throw new InvalidOperationException($"Defender state '{defenderStateId}' not found.");
        }

        if (attacker.EndTick.HasValue)
        {
            throw new InvalidOperationException($"Attacker state '{attackerStateId}' is no longer active.");
        }

        if (defender.EndTick.HasValue)
        {
            throw new InvalidOperationException($"Defender state '{defenderStateId}' is no longer active.");
        }

        // Check if already at war
        if (attacker.AtWarWithStateIds.Contains(defenderStateId))
        {
            throw new InvalidOperationException($"States '{attackerStateId}' and '{defenderStateId}' are already at war.");
        }

        // Update war relationships
        var updatedAttacker = attacker with
        {
            AtWarWithStateIds = attacker.AtWarWithStateIds.Append(defenderStateId).ToList().AsReadOnly()
        };

        var updatedDefender = defender with
        {
            AtWarWithStateIds = defender.AtWarWithStateIds.Append(attackerStateId).ToList().AsReadOnly()
        };

        await _stateRepository.UpdateAsync(updatedAttacker, cancellationToken)
            .ConfigureAwait(false);
        await _stateRepository.UpdateAsync(updatedDefender, cancellationToken)
            .ConfigureAwait(false);

        await EmitWarDeclaredEventAsync(
            updatedAttacker,
            updatedDefender,
            casusBelli,
            warGoals,
            cancellationToken).ConfigureAwait(false);

        return (updatedAttacker, updatedDefender);
    }

    /// <summary>
    /// Ends war between two states with a peace treaty.
    /// </summary>
    /// <param name="stateAId">First state in the war.</param>
    /// <param name="stateBId">Second state in the war.</param>
    /// <param name="treatyType">Type of peace treaty.</param>
    /// <param name="terms">Terms of the peace treaty.</param>
    /// <param name="victorStateId">Optional ID of victor state.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated states with peace established.</returns>
    public async Task<(State stateA, State stateB)> SignPeaceTreatyAsync(
        string stateAId,
        string stateBId,
        string treatyType,
        IEnumerable<string> terms,
        string? victorStateId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(stateAId)) throw new ArgumentException("State A ID required.", nameof(stateAId));
        if (string.IsNullOrWhiteSpace(stateBId)) throw new ArgumentException("State B ID required.", nameof(stateBId));
        if (string.IsNullOrWhiteSpace(treatyType)) throw new ArgumentException("Treaty type required.", nameof(treatyType));
        if (terms == null) throw new ArgumentNullException(nameof(terms));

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

        // Remove from each other's war lists
        var updatedStateA = stateA with
        {
            AtWarWithStateIds = stateA.AtWarWithStateIds
                .Where(id => id != stateBId)
                .ToList().AsReadOnly()
        };

        var updatedStateB = stateB with
        {
            AtWarWithStateIds = stateB.AtWarWithStateIds
                .Where(id => id != stateAId)
                .ToList().AsReadOnly()
        };

        await _stateRepository.UpdateAsync(updatedStateA, cancellationToken)
            .ConfigureAwait(false);
        await _stateRepository.UpdateAsync(updatedStateB, cancellationToken)
            .ConfigureAwait(false);

        await EmitPeaceTreatyEventAsync(
            updatedStateA,
            updatedStateB,
            treatyType,
            terms,
            victorStateId,
            cancellationToken).ConfigureAwait(false);

        return (updatedStateA, updatedStateB);
    }

    /// <summary>
    /// Forms a military alliance between states.
    /// </summary>
    /// <param name="stateAId">First state in alliance.</param>
    /// <param name="stateBId">Second state in alliance.</param>
    /// <param name="allianceType">Type of alliance (e.g., "Defense", "Offense").</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated allied states.</returns>
    public async Task<(State stateA, State stateB)> FormAllianceAsync(
        string stateAId,
        string stateBId,
        string allianceType,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(stateAId)) throw new ArgumentException("State A ID required.", nameof(stateAId));
        if (string.IsNullOrWhiteSpace(stateBId)) throw new ArgumentException("State B ID required.", nameof(stateBId));
        if (string.IsNullOrWhiteSpace(allianceType)) throw new ArgumentException("Alliance type required.", nameof(allianceType));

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

        // Add to each other's ally lists
        var updatedStateA = stateA with
        {
            AlliedStateIds = stateA.AlliedStateIds.Append(stateBId).ToList().AsReadOnly()
        };

        var updatedStateB = stateB with
        {
            AlliedStateIds = stateB.AlliedStateIds.Append(stateAId).ToList().AsReadOnly()
        };

        await _stateRepository.UpdateAsync(updatedStateA, cancellationToken)
            .ConfigureAwait(false);
        await _stateRepository.UpdateAsync(updatedStateB, cancellationToken)
            .ConfigureAwait(false);

        return (updatedStateA, updatedStateB);
    }

    /// <summary>
    /// Breaks an alliance between states.
    /// </summary>
    /// <param name="stateAId">First state in alliance.</param>
    /// <param name="stateBId">Second state in alliance.</param>
    /// <param name="breakReason">Reason for breaking alliance.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated states with alliance broken.</returns>
    public async Task<(State stateA, State stateB)> BreakAllianceAsync(
        string stateAId,
        string stateBId,
        string breakReason,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(stateAId)) throw new ArgumentException("State A ID required.", nameof(stateAId));
        if (string.IsNullOrWhiteSpace(stateBId)) throw new ArgumentException("State B ID required.", nameof(stateBId));
        if (string.IsNullOrWhiteSpace(breakReason)) throw new ArgumentException("Break reason required.", nameof(breakReason));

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

        // Remove from each other's ally lists
        var updatedStateA = stateA with
        {
            AlliedStateIds = stateA.AlliedStateIds
                .Where(id => id != stateBId)
                .ToList().AsReadOnly()
        };

        var updatedStateB = stateB with
        {
            AlliedStateIds = stateB.AlliedStateIds
                .Where(id => id != stateAId)
                .ToList().AsReadOnly()
        };

        await _stateRepository.UpdateAsync(updatedStateA, cancellationToken)
            .ConfigureAwait(false);
        await _stateRepository.UpdateAsync(updatedStateB, cancellationToken)
            .ConfigureAwait(false);

        return (updatedStateA, updatedStateB);
    }

    /// <summary>
    /// Calculates war likelihood between two states based on various factors.
    /// </summary>
    /// <param name="stateAId">First state.</param>
    /// <param name="stateBId">Second state.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>War probability (0.0 to 1.0).</returns>
    public async Task<double> CalculateWarProbabilityAsync(
        string stateAId,
        string stateBId,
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
        probability += 0.1;

        // Military doctrine factors
        var doctrineConflict = (stateA.MilitaryDoctrine, stateB.MilitaryDoctrine) switch
        {
            (MilitaryDoctrine.Offensive, _) => 0.2,
            (_, MilitaryDoctrine.Offensive) => 0.2,
            (MilitaryDoctrine.Mercantile, MilitaryDoctrine.Defensive) => 0.1,
            (MilitaryDoctrine.Siege, MilitaryDoctrine.Mobile) => 0.15,
            _ => 0.0
        };
        probability += doctrineConflict;

        // Government type conflicts
        var govConflict = (stateA.GovernmentType, stateB.GovernmentType) switch
        {
            (GovernmentType.Theocracy, GovernmentType.Dictatorship) => 0.2,
            (GovernmentType.Dictatorship, GovernmentType.Republic) => 0.15,
            (GovernmentType.Military, _) => 0.2,
            (_, GovernmentType.Military) => 0.2,
            _ => 0.0
        };
        probability += govConflict;

        // Border conflicts (shared regions)
        var sharedRegions = stateA.ControlledRegionIds
            .Intersect(stateB.ControlledRegionIds)
            .Count();
        if (sharedRegions > 0)
        {
            probability += 0.3;
        }

        // Alliance effects (reduce probability)
        if (stateA.AlliedStateIds.Contains(stateBId))
        {
            probability -= 0.4;
        }

        // Stability factors (low stability increases war likelihood)
        probability += (1.0 - stateA.Stability) * 0.2;
        probability += (1.0 - stateB.Stability) * 0.2;

        return Math.Max(0.0, Math.Min(1.0, probability));
    }

    private async Task EmitWarDeclaredEventAsync(
        State attacker,
        State defender,
        string casusBelli,
        IEnumerable<string>? warGoals,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            attackerStateId = attacker.Id,
            defenderStateId = defender.Id,
            attackerGovernmentType = attacker.GovernmentType.ToString(),
            defenderGovernmentType = defender.GovernmentType.ToString(),
            attackerMilitaryDoctrine = attacker.MilitaryDoctrine.ToString(),
            defenderMilitaryDoctrine = defender.MilitaryDoctrine.ToString(),
            casusBelli = casusBelli,
            warGoals = warGoals?.ToArray() ?? Array.Empty<string>(),
            attackerStability = attacker.Stability,
            defenderStability = defender.Stability
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "WarDeclared",
            DomainLayer = "Political",
            EntityType = "State",
            EntityId = attacker.Id,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"State '{attacker.Name}' declared war on '{defender.Name}' due to {casusBelli}.",
            SignificanceScore = CalculateWarDeclaredSignificance(attacker, defender, casusBelli)
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }

    private async Task EmitPeaceTreatyEventAsync(
        State stateA,
        State stateB,
        string treatyType,
        IEnumerable<string> terms,
        string? victorStateId,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            stateAId = stateA.Id,
            stateBId = stateB.Id,
            treatyType = treatyType,
            terms = terms.ToArray(),
            victorStateId = victorStateId,
            stateAStability = stateA.Stability,
            stateBStability = stateB.Stability
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "PeaceTreaty",
            DomainLayer = "Political",
            EntityType = "State",
            EntityId = stateA.Id,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"Peace treaty signed between '{stateA.Name}' and '{stateB.Name}': {treatyType}.",
            SignificanceScore = CalculatePeaceTreatySignificance(stateA, stateB, treatyType)
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }

    private static int CalculateWarDeclaredSignificance(State attacker, State defender, string casusBelli)
    {
        var casusBelliSignificance = casusBelli.ToLowerInvariant() switch
        {
            "territorialdispute" => 6,
            "religiousconflict" => 7,
            "economicrivalry" => 5,
            "dynasticclaim" => 4,
            "preemptivestrike" => 8,
            "allianceobligation" => 6,
            "resourceconflict" => 7,
            "ideologicalconflict" => 6,
            "revenge" => 5,
            "conquest" => 8,
            _ => 5
        };

        // Size-based significance
        var attackerSize = Math.Min(3, attacker.ControlledRegionIds.Count);
        var defenderSize = Math.Min(3, defender.ControlledRegionIds.Count);
        var sizeSignificance = attackerSize + defenderSize;

        // Military doctrine significance
        var doctrineSignificance = (attacker.MilitaryDoctrine, defender.MilitaryDoctrine) switch
        {
            (MilitaryDoctrine.Offensive, _) => 2,
            (_, MilitaryDoctrine.Offensive) => 2,
            (MilitaryDoctrine.Naval, MilitaryDoctrine.Guerrilla) => 1,
            (MilitaryDoctrine.Siege, MilitaryDoctrine.Mobile) => 1,
            _ => 0
        };

        return Math.Min(10, casusBelliSignificance + sizeSignificance + doctrineSignificance);
    }

    private static int CalculatePeaceTreatySignificance(State stateA, State stateB, string treatyType)
    {
        var treatySignificance = treatyType.ToLowerInvariant() switch
        {
            "whitesurrender" => 9,
            "conditionalssurrender" => 8,
            "mutualpeace" => 6,
            "truce" => 4,
            "armistice" => 5,
            "statusquo" => 3,
            "territorialexchange" => 7,
            "reparations" => 6,
            "union" => 8,
            "partition" => 9,
            _ => 5
        };

        // Size-based significance
        var stateASize = Math.Min(2, stateA.ControlledRegionIds.Count);
        var stateBSize = Math.Min(2, stateB.ControlledRegionIds.Count);
        var sizeSignificance = stateASize + stateBSize;

        return Math.Min(10, treatySignificance + sizeSignificance);
    }
}
