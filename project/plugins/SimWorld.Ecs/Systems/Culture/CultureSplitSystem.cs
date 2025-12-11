using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Culture.Abstractions;
using SimWorld.Language.Abstractions;
using CultureModel = SimWorld.Culture.Abstractions.Culture;
using SimWorld.Time;

namespace SimWorld.Ecs.Systems.Culture;

/// <summary>
/// System for handling cultural splits and divergences.
/// Manages CultureSplit events when sub-groups diverge from parent cultures.
/// </summary>
public sealed class CultureSplitSystem : BaseSystem
{
    private readonly ICultureRepository _cultureRepository;
    private readonly ILanguageRepository _languageRepository;
    private readonly string _worldId;

    public CultureSplitSystem(
        SimulationWorld world,
        IEventStore eventStore,
        ICanonicalClock clock,
        ICultureRepository cultureRepository,
        ILanguageRepository languageRepository,
        string worldId)
        : base(world, eventStore, clock)
    {
        _cultureRepository = cultureRepository ?? throw new ArgumentNullException(nameof(cultureRepository));
        _languageRepository = languageRepository ?? throw new ArgumentNullException(nameof(languageRepository));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
    }

    public override Task UpdateAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Splits a culture into a new daughter culture due to divergence.
    /// </summary>
    /// <param name="parentCultureId">The parent culture that is splitting.</param>
    /// <param name="daughterCultureName">Name for the new daughter culture.</param>
    /// <param name="reason">Reason for the split (e.g., "ReligiousSchism", "GeographicIsolation").</param>
    /// <param name="divergenceTraits">New traits specific to the daughter culture.</param>
    /// <param name="newLanguageId">Optional new language for the daughter culture.</param>
    /// <param name="primaryRegionId">Primary region for the daughter culture.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The newly created daughter culture.</returns>
    public async Task<CultureModel> SplitCultureAsync(
        string parentCultureId,
        string daughterCultureName,
        string reason,
        IEnumerable<string> divergenceTraits,
        string? newLanguageId = null,
        string? primaryRegionId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(parentCultureId)) throw new ArgumentException("Parent culture ID required.", nameof(parentCultureId));
        if (string.IsNullOrWhiteSpace(daughterCultureName)) throw new ArgumentException("Daughter culture name required.", nameof(daughterCultureName));
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Split reason required.", nameof(reason));
        if (divergenceTraits == null) throw new ArgumentNullException(nameof(divergenceTraits));

        var parentCulture = await _cultureRepository.GetAsync(parentCultureId, cancellationToken)
            .ConfigureAwait(false);

        if (parentCulture is null)
        {
            throw new InvalidOperationException($"Parent culture '{parentCultureId}' not found.");
        }

        // Generate daughter culture ID
        var daughterCultureId = $"culture_{Guid.NewGuid():N}";

        // Determine language for daughter culture
        var daughterLanguageId = newLanguageId ?? parentCulture.LanguageId;

        // If new language ID is provided, ensure it exists
        if (!string.IsNullOrEmpty(newLanguageId))
        {
            var newLanguage = await _languageRepository.GetAsync(newLanguageId, cancellationToken)
                .ConfigureAwait(false);
            if (newLanguage is null)
            {
                throw new InvalidOperationException($"Language '{newLanguageId}' not found for daughter culture.");
            }
        }

        // Inherit traits from parent and add divergence traits
        var inheritedTraits = new List<CulturalTrait>(parentCulture.Traits);

        // Add divergence traits
        foreach (var traitName in divergenceTraits)
        {
            if (!inheritedTraits.Any(t => t.Id == traitName))
            {
                inheritedTraits.Add(new CulturalTrait
                {
                    Id = traitName,
                    Name = traitName,
                    Category = "Divergence",
                    Strength = 0.7, // Default strength for new divergence traits
                    Description = $"Acquired during {reason} split"
                });
            }
        }

        // Inherit and potentially modify values from parent
        var inheritedValues = new Dictionary<string, double>(parentCulture.Values);

        // Apply value shifts based on split reason
        ApplyValueShiftsForSplitReason(inheritedValues, reason);

        // Create daughter culture
        var daughterCulture = new CultureModel
        {
            Id = daughterCultureId,
            Name = daughterCultureName,
            ParentCultureId = parentCultureId,
            LanguageId = daughterLanguageId,
            PrimaryRegionId = primaryRegionId ?? parentCulture.PrimaryRegionId,
            PresentRegionIds = primaryRegionId != null ? new[] { primaryRegionId } : Array.Empty<string>(),
            Traits = inheritedTraits,
            Values = inheritedValues,
            TechLevel = parentCulture.TechLevel,
            Stability = 0.8, // New cultures start with slightly lower stability
            Legitimacy = 0.7, // New cultures start with lower legitimacy
            FoundedTick = Clock.CurrentTick.Value,
            BranchTick = Clock.CurrentTick.Value
        };

        var createdDaughter = await _cultureRepository.CreateAsync(daughterCulture, cancellationToken)
            .ConfigureAwait(false);

        await EmitCultureSplitEventAsync(
            parentCulture,
            createdDaughter,
            divergenceTraits,
            reason,
            cancellationToken).ConfigureAwait(false);

        return createdDaughter;
    }

    /// <summary>
    /// Gets all descendant cultures of a parent culture.
    /// </summary>
    /// <param name="parentCultureId">The parent culture ID.</param>
    /// <param name="maxDepth">Maximum generations to traverse.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Collection of descendant cultures.</returns>
    public async Task<IReadOnlyList<CultureModel>> GetDescendantsAsync(
        string parentCultureId,
        int maxDepth = 10,
        CancellationToken cancellationToken = default)
    {
        return await _cultureRepository.GetAncestryAsync(parentCultureId, maxDepth, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Gets the ancestry chain for a culture back to its roots.
    /// </summary>
    /// <param name="cultureId">The culture to trace.</param>
    /// <param name="maxDepth">Maximum generations to traverse back.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Collection of ancestor cultures.</returns>
    public async Task<IReadOnlyList<CultureModel>> GetAncestryAsync(
        string cultureId,
        int maxDepth = 10,
        CancellationToken cancellationToken = default)
    {
        var ancestors = new List<CultureModel>();
        var currentCulture = await _cultureRepository.GetAsync(cultureId, cancellationToken)
            .ConfigureAwait(false);

        while (currentCulture != null && currentCulture.ParentCultureId != null && ancestors.Count < maxDepth)
        {
            var parentCulture = await _cultureRepository.GetAsync(currentCulture.ParentCultureId, cancellationToken)
                .ConfigureAwait(false);

            if (parentCulture != null)
            {
                ancestors.Add(parentCulture);
                currentCulture = parentCulture;
            }
            else
            {
                break;
            }
        }

        return ancestors.AsReadOnly();
    }

    private void ApplyValueShiftsForSplitReason(Dictionary<string, double> values, string reason)
    {
        // Apply different value shifts based on the reason for cultural split
        switch (reason.ToLowerInvariant())
        {
            case "religiousschism":
                values["Tradition"] = Math.Max(0, Math.Min(1, values.GetValueOrDefault("Tradition", 0.5) + 0.2));
                values["Authority"] = Math.Max(0, Math.Min(1, values.GetValueOrDefault("Authority", 0.5) - 0.1));
                break;

            case "geographicisolation":
                values["Tradition"] = Math.Max(0, Math.Min(1, values.GetValueOrDefault("Tradition", 0.5) + 0.3));
                values["Collectivism"] = Math.Max(0, Math.Min(1, values.GetValueOrDefault("Collectivism", 0.5) + 0.2));
                break;

            case "politicalsplit":
                values["Authority"] = Math.Max(0, Math.Min(1, values.GetValueOrDefault("Authority", 0.5) - 0.3));
                values["Individualism"] = Math.Max(0, Math.Min(1, values.GetValueOrDefault("Individualism", 0.5) + 0.2));
                break;

            case "economicdivergence":
                values["Tradition"] = Math.Max(0, Math.Min(1, values.GetValueOrDefault("Tradition", 0.5) - 0.1));
                values["Authority"] = Math.Max(0, Math.Min(1, values.GetValueOrDefault("Authority", 0.5) - 0.2));
                break;
        }
    }

    private async Task EmitCultureSplitEventAsync(
        CultureModel parentCulture,
        CultureModel daughterCulture,
        IEnumerable<string> divergenceTraits,
        string reason,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            parentCultureId = parentCulture.Id,
            daughterCultureId = daughterCulture.Id,
            reason = reason,
            divergenceTraits = divergenceTraits.ToArray(),
            newLanguageId = daughterCulture.LanguageId != parentCulture.LanguageId ? daughterCulture.LanguageId : null,
            branchTick = daughterCulture.BranchTick
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "CultureSplit",
            DomainLayer = "Culture",
            EntityType = "Culture",
            EntityId = daughterCulture.Id,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"Culture '{parentCulture.Name}' split into '{daughterCulture.Name}' due to {reason}.",
            SignificanceScore = CalculateCultureSplitSignificance(reason, divergenceTraits.Count())
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }

    private static int CalculateCultureSplitSignificance(string reason, int divergenceTraitCount)
    {
        // Base significance on reason and number of divergence traits
        var reasonSignificance = reason.ToLowerInvariant() switch
        {
            "religiousschism" => 8,
            "geographicisolation" => 6,
            "politicalsplit" => 7,
            "economicdivergence" => 5,
            "conquest" => 9,
            "migration" => 4,
            _ => 5
        };

        var traitSignificance = Math.Min(5, divergenceTraitCount);

        return Math.Min(10, reasonSignificance + traitSignificance);
    }
}
