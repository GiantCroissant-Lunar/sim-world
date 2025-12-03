using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Culture;
using CultureModel = SimWorld.Abstractions.Culture.Culture;
using SimWorld.Time;

namespace SimWorld.Ecs.Systems.Culture;

/// <summary>
/// System for handling cultural trait evolution events.
/// Manages TraitEvolution events that strengthen, weaken, or transform cultural traits.
/// </summary>
public sealed class CultureTraitSystem : BaseSystem
{
    private readonly ICultureRepository _cultureRepository;
    private readonly string _worldId;

    public CultureTraitSystem(
        SimulationWorld world,
        IEventStore eventStore,
        ICanonicalClock clock,
        ICultureRepository cultureRepository,
        string worldId)
        : base(world, eventStore, clock)
    {
        _cultureRepository = cultureRepository ?? throw new ArgumentNullException(nameof(cultureRepository));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
    }

    public override Task UpdateAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Evolves a cultural trait by strengthening, weakening, or transforming it.
    /// </summary>
    /// <param name="cultureId">The culture experiencing trait evolution.</param>
    /// <param name="traitId">The trait being evolved.</param>
    /// <param name="changeType">Type of change (Strengthened, Weakened, Transformed).</param>
    /// <param name="oldStrength">Previous strength value.</param>
    /// <param name="newStrength">New strength value.</param>
    /// <param name="cause">Reason for the evolution.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated culture.</returns>
    public async Task<CultureModel> EvolveTraitAsync(
        string cultureId,
        string traitId,
        string changeType,
        double oldStrength,
        double newStrength,
        string cause,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cultureId)) throw new ArgumentException("Culture ID required.", nameof(cultureId));
        if (string.IsNullOrWhiteSpace(traitId)) throw new ArgumentException("Trait ID required.", nameof(traitId));
        if (string.IsNullOrWhiteSpace(changeType)) throw new ArgumentException("Change type required.", nameof(changeType));
        if (string.IsNullOrWhiteSpace(cause)) throw new ArgumentException("Cause required.", nameof(cause));
        if (oldStrength < 0 || oldStrength > 1) throw new ArgumentOutOfRangeException(nameof(oldStrength), "Old strength must be between 0 and 1.");
        if (newStrength < 0 || newStrength > 1) throw new ArgumentOutOfRangeException(nameof(newStrength), "New strength must be between 0 and 1.");

        var culture = await _cultureRepository.GetAsync(cultureId, cancellationToken)
            .ConfigureAwait(false);

        if (culture is null)
        {
            throw new InvalidOperationException($"Culture '{cultureId}' not found.");
        }

        // Update the trait in the culture's traits collection
        var updatedTraits = new List<CulturalTrait>(culture.Traits);
        var existingTraitIndex = updatedTraits.FindIndex(t => t.Id == traitId);

        if (existingTraitIndex >= 0)
        {
            var existingTrait = updatedTraits[existingTraitIndex];
            updatedTraits[existingTraitIndex] = existingTrait with { Strength = newStrength };
        }
        else
        {
            // Create new trait if it doesn't exist
            var newTrait = new CulturalTrait
            {
                Id = traitId,
                Name = traitId, // Default name to ID for now
                Category = "Evolved",
                Strength = newStrength,
                Description = $"Evolved due to: {cause}"
            };
            updatedTraits.Add(newTrait);
        }

        var updatedCulture = culture with { Traits = updatedTraits };
        await _cultureRepository.UpdateAsync(updatedCulture, cancellationToken)
            .ConfigureAwait(false);

        await EmitTraitEvolutionEventAsync(
            cultureId,
            traitId,
            changeType,
            oldStrength,
            newStrength,
            cause,
            cancellationToken).ConfigureAwait(false);

        return updatedCulture;
    }

    private async Task EmitTraitEvolutionEventAsync(
        string cultureId,
        string traitId,
        string changeType,
        double oldStrength,
        double newStrength,
        string cause,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            traitId = traitId,
            changeType = changeType,
            oldStrength = oldStrength,
            newStrength = newStrength,
            cause = cause
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "TraitEvolution",
            DomainLayer = "Culture",
            EntityType = "Culture",
            EntityId = cultureId,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"Culture '{cultureId}' trait '{traitId}' {changeType.ToLowerInvariant()} from {oldStrength:F2} to {newStrength:F2} due to {cause}.",
            SignificanceScore = CalculateTraitEvolutionSignificance(oldStrength, newStrength, changeType)
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }

    private static int CalculateTraitEvolutionSignificance(double oldStrength, double newStrength, string changeType)
    {
        var strengthDelta = Math.Abs(newStrength - oldStrength);

        // Base significance on magnitude of change and type
        return changeType switch
        {
            "Transformed" => strengthDelta > 0.5 ? 8 : strengthDelta > 0.3 ? 6 : 4,
            "Strengthened" => strengthDelta > 0.3 ? 5 : strengthDelta > 0.1 ? 3 : 2,
            "Weakened" => strengthDelta > 0.3 ? 4 : strengthDelta > 0.1 ? 2 : 1,
            _ => 3
        };
    }
}
