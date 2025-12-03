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
/// System for handling political succession events.
/// Manages SuccessionCrisis events when leadership transitions occur.
/// </summary>
public sealed class SuccessionSystem : BaseSystem
{
    private readonly IStateRepository _stateRepository;
    private readonly string _worldId;

    public SuccessionSystem(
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
    /// Triggers a succession crisis for a state.
    /// </summary>
    /// <param name="stateId">The state experiencing succession crisis.</param>
    /// <param name="cause">Reason for the crisis (e.g., "RulerDeath", "DynastyExtinction").</param>
    /// <param name="previousRulerId">ID of the previous ruler (if known).</param>
    /// <param name="claimants">Optional list of claimant IDs.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated state with reduced stability and legitimacy.</returns>
    public async Task<State> TriggerSuccessionCrisisAsync(
        string stateId,
        string cause,
        string? previousRulerId = null,
        IEnumerable<string>? claimants = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(stateId)) throw new ArgumentException("State ID required.", nameof(stateId));
        if (string.IsNullOrWhiteSpace(cause)) throw new ArgumentException("Cause required.", nameof(cause));

        var state = await _stateRepository.GetAsync(stateId, cancellationToken)
            .ConfigureAwait(false);

        if (state is null)
        {
            throw new InvalidOperationException($"State '{stateId}' not found.");
        }

        // Reduce stability and legitimacy during succession crisis
        var newStability = Math.Max(0.1, state.Stability * 0.6); // 40% reduction
        var newLegitimacy = Math.Max(0.1, state.Legitimacy * 0.7); // 30% reduction

        var updatedState = state with
        {
            Stability = newStability,
            Legitimacy = newLegitimacy,
            CurrentRulerId = null // Clear current ruler during crisis
        };

        await _stateRepository.UpdateAsync(updatedState, cancellationToken)
            .ConfigureAwait(false);

        await EmitSuccessionCrisisEventAsync(
            stateId,
            cause,
            previousRulerId,
            claimants,
            newStability,
            newLegitimacy,
            cancellationToken).ConfigureAwait(false);

        return updatedState;
    }

    /// <summary>
    /// Resolves a succession crisis by appointing a new ruler.
    /// </summary>
    /// <param name="stateId">The state resolving succession.</param>
    /// <param name="newRulerId">ID of the new ruler.</param>
    /// <param name="resolutionType">How the succession was resolved (e.g., "Hereditary", "Election").</param>
    /// <param name="stabilityImpact">Impact on stability (-1.0 to 1.0).</param>
    /// <param name="legitimacyImpact">Impact on legitimacy (-1.0 to 1.0).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated state with new ruler.</returns>
    public async Task<State> ResolveSuccessionCrisisAsync(
        string stateId,
        string newRulerId,
        string resolutionType,
        double stabilityImpact = 0.1,
        double legitimacyImpact = 0.2,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(stateId)) throw new ArgumentException("State ID required.", nameof(stateId));
        if (string.IsNullOrWhiteSpace(newRulerId)) throw new ArgumentException("New ruler ID required.", nameof(newRulerId));
        if (string.IsNullOrWhiteSpace(resolutionType)) throw new ArgumentException("Resolution type required.", nameof(resolutionType));

        var state = await _stateRepository.GetAsync(stateId, cancellationToken)
            .ConfigureAwait(false);

        if (state is null)
        {
            throw new InvalidOperationException($"State '{stateId}' not found.");
        }

        // Apply impacts to stability and legitimacy
        var newStability = Math.Max(0.0, Math.Min(1.0, state.Stability + stabilityImpact));
        var newLegitimacy = Math.Max(0.0, Math.Min(1.0, state.Legitimacy + legitimacyImpact));

        var updatedState = state with
        {
            CurrentRulerId = newRulerId,
            Stability = newStability,
            Legitimacy = newLegitimacy
        };

        await _stateRepository.UpdateAsync(updatedState, cancellationToken)
            .ConfigureAwait(false);

        return updatedState;
    }

    /// <summary>
    /// Calculates succession risk for a state based on current conditions.
    /// </summary>
    /// <param name="stateId">The state to analyze.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Succession risk score (0.0 to 1.0).</returns>
    public async Task<double> CalculateSuccessionRiskAsync(
        string stateId,
        CancellationToken cancellationToken = default)
    {
        var state = await _stateRepository.GetAsync(stateId, cancellationToken)
            .ConfigureAwait(false);

        if (state is null)
        {
            return 0.0;
        }

        var risk = 0.0;

        // Low stability increases succession risk
        risk += (1.0 - state.Stability) * 0.4;

        // Low legitimacy increases succession risk
        risk += (1.0 - state.Legitimacy) * 0.3;

        // Certain succession types are riskier
        var successionRisk = state.SuccessionType switch
        {
            SuccessionType.Hereditary => 0.1, // Generally stable
            SuccessionType.Elective => 0.2, // Moderate risk
            SuccessionType.Conquest => 0.4, // High risk
            SuccessionType.DivineRight => 0.3, // Moderate-high risk
            SuccessionType.Theocratic => 0.2,
            SuccessionType.Meritocratic => 0.15,
            SuccessionType.Rotating => 0.25,
            _ => 0.2
        };
        risk += successionRisk;

        // No current ruler increases risk
        if (string.IsNullOrEmpty(state.CurrentRulerId))
        {
            risk += 0.3;
        }

        // At war increases risk
        if (state.AtWarWithStateIds.Any())
        {
            risk += 0.2;
        }

        return Math.Min(1.0, risk);
    }

    /// <summary>
    /// Gets potential succession claimants for a state based on its succession type.
    /// </summary>
    /// <param name="stateId">The state to analyze.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Collection of potential claimant IDs.</returns>
    public async Task<IReadOnlyList<string>> GetPotentialClaimantsAsync(
        string stateId,
        CancellationToken cancellationToken = default)
    {
        var state = await _stateRepository.GetAsync(stateId, cancellationToken)
            .ConfigureAwait(false);

        if (state is null)
        {
            return Array.Empty<string>().AsReadOnly();
        }

        // In a real implementation, this would query genealogy, nobility, etc.
        // For now, return empty as we don't have character data
        return Array.Empty<string>().AsReadOnly();
    }

    private async Task EmitSuccessionCrisisEventAsync(
        string stateId,
        string cause,
        string? previousRulerId,
        IEnumerable<string>? claimants,
        double newStability,
        double newLegitimacy,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            cause = cause,
            previousRulerId = previousRulerId,
            claimants = claimants?.ToArray() ?? Array.Empty<string>(),
            newStability = newStability,
            newLegitimacy = newLegitimacy
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "SuccessionCrisis",
            DomainLayer = "Political",
            EntityType = "State",
            EntityId = stateId,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"State '{stateId}' succession crisis triggered by {cause}.",
            SignificanceScore = CalculateSuccessionCrisisSignificance(cause, newStability, newLegitimacy)
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }

    private static int CalculateSuccessionCrisisSignificance(string cause, double stability, double legitimacy)
    {
        var causeSignificance = cause.ToLowerInvariant() switch
        {
            "rulerdeath" => 6,
            "dynastyextinction" => 9,
            "assassination" => 8,
            "civilwar" => 10,
            "foreigninvasion" => 9,
            "rebellion" => 8,
            "abdication" => 4,
            "coupdetat" => 7,
            _ => 5
        };

        // Severity based on how much stability and legitimacy are affected
        var severityImpact = (1.0 - stability) + (1.0 - legitimacy);
        var severitySignificance = severityImpact > 1.5 ? 3 : severityImpact > 1.0 ? 2 : 1;

        return Math.Min(10, causeSignificance + severitySignificance);
    }
}
