using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Time;
using SimWorld.Core.Events.Materialization;

namespace SimWorld.Projectors;

public enum CultureStatus
{
    Active,
    Declining,
    Absorbed,
    Extinct
}

public sealed record Culture
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public string? ParentCultureId { get; init; }

    public required string PrimaryLanguageId { get; init; }

    public IReadOnlyList<string> RegionIds { get; init; } = Array.Empty<string>();

    public required CanonicalTick EmergenceTick { get; init; }

    public required CultureStatus Status { get; init; }

    public IReadOnlyList<string> Traits { get; init; } = Array.Empty<string>();

    public long Population { get; init; }

    public CanonicalTick? ExtinctTick { get; init; }

    public string? AbsorbedIntoCultureId { get; init; }

    public IReadOnlyList<string> ChildCultureIds { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Projects culture-related events into materialized culture state.
/// Handles CultureSplit, TraitAdoption, and related events.
/// </summary>
public sealed class CultureProjector : IEventProjector
{
    /// <summary>
    /// Collection name for cultures in the projection context.
    /// </summary>
    public const string CollectionName = "cultures";

    private static readonly HashSet<string> EventTypes = new(StringComparer.Ordinal)
    {
        "CultureSplit",
        "TraitAdoption",
        "CultureExtinction",
        "CultureAbsorption",
        "CultureExpansion",
        "CulturePopulationChange"
    };

    /// <inheritdoc />
    public IReadOnlySet<string> HandledEventTypes => EventTypes;

    /// <inheritdoc />
    public string DomainLayer => "Culture";

    /// <inheritdoc />
    public async Task ApplyAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken = default)
    {
        if (evt is null) throw new ArgumentNullException(nameof(evt));
        if (context is null) throw new ArgumentNullException(nameof(context));

        cancellationToken.ThrowIfCancellationRequested();

        switch (evt.EventType)
        {
            case "CultureSplit":
                await HandleCultureSplitAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "TraitAdoption":
                await HandleTraitAdoptionAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "CultureExtinction":
                await HandleCultureExtinctionAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "CultureAbsorption":
                await HandleCultureAbsorptionAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "CultureExpansion":
                await HandleCultureExpansionAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "CulturePopulationChange":
                await HandlePopulationChangeAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
        }
    }

    /// <inheritdoc />
    public async Task RebuildAsync(
        IAsyncEnumerable<WorldEvent> events,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
    }

    private async Task HandleCultureSplitAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var payload = evt.Payload.RootElement;

        var parentCultureId = GetStringProperty(payload, "parentCultureId") ?? GetStringProperty(payload, "ParentCultureId");
        var childCultureId = GetStringProperty(payload, "childCultureId") ?? GetStringProperty(payload, "ChildCultureId") ?? evt.EntityId;
        var name = GetStringProperty(payload, "name") ?? GetStringProperty(payload, "Name") ?? $"Culture_{childCultureId}";
        var primaryLanguageId = GetStringProperty(payload, "primaryLanguageId") ?? GetStringProperty(payload, "PrimaryLanguageId") ?? string.Empty;

        // Inherit traits from parent
        var inheritedTraits = new List<string>();
        if (!string.IsNullOrEmpty(parentCultureId))
        {
            var parent = await context.GetAsync<Culture>(CollectionName, parentCultureId, cancellationToken)
                .ConfigureAwait(false);

            if (parent is not null)
            {
                inheritedTraits.AddRange(parent.Traits);

                // Default to parent's language if not specified
                if (string.IsNullOrEmpty(primaryLanguageId))
                {
                    primaryLanguageId = parent.PrimaryLanguageId;
                }

                // Update parent to include child
                var childIds = new List<string>(parent.ChildCultureIds) { childCultureId };
                var updatedParent = parent with { ChildCultureIds = childIds };
                await context.UpsertAsync(CollectionName, updatedParent, cancellationToken).ConfigureAwait(false);
            }
        }

        // Add any new traits from the payload
        var newTraits = GetStringArrayProperty(payload, "traits") ?? GetStringArrayProperty(payload, "Traits");
        if (newTraits is not null)
        {
            foreach (var trait in newTraits)
            {
                if (!inheritedTraits.Contains(trait))
                {
                    inheritedTraits.Add(trait);
                }
            }
        }

        var regionIds = GetStringArrayProperty(payload, "regionIds") ?? GetStringArrayProperty(payload, "RegionIds") ?? Array.Empty<string>();

        var childCulture = new Culture
        {
            Id = childCultureId,
            Name = name,
            ParentCultureId = parentCultureId,
            PrimaryLanguageId = primaryLanguageId,
            RegionIds = regionIds,
            EmergenceTick = CanonicalTick.FromLong(evt.Tick),
            Status = CultureStatus.Active,
            Traits = inheritedTraits,
            Population = GetLongProperty(payload, "initialPopulation") ?? 1000
        };

        await context.UpsertAsync(CollectionName, childCulture, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleTraitAdoptionAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var culture = await context.GetAsync<Culture>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (culture is null)
        {
            return;
        }

        var payload = evt.Payload.RootElement;
        var newTrait = GetStringProperty(payload, "trait") ?? GetStringProperty(payload, "Trait");

        if (string.IsNullOrEmpty(newTrait) || culture.Traits.Contains(newTrait))
        {
            return;
        }

        var traits = new List<string>(culture.Traits) { newTrait };
        var updated = culture with { Traits = traits };

        await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleCultureExtinctionAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var culture = await context.GetAsync<Culture>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (culture is null)
        {
            return;
        }

        var updated = culture with
        {
            Status = CultureStatus.Extinct,
            Population = 0,
            ExtinctTick = CanonicalTick.FromLong(evt.Tick)
        };

        await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleCultureAbsorptionAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var culture = await context.GetAsync<Culture>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (culture is null)
        {
            return;
        }

        var payload = evt.Payload.RootElement;
        var absorbedIntoCultureId = GetStringProperty(payload, "absorbedIntoCultureId")
            ?? GetStringProperty(payload, "AbsorbedIntoCultureId")
            ?? GetStringProperty(payload, "dominantCultureId")
            ?? GetStringProperty(payload, "DominantCultureId");

        var updated = culture with
        {
            Status = CultureStatus.Absorbed,
            Population = 0,
            ExtinctTick = CanonicalTick.FromLong(evt.Tick),
            AbsorbedIntoCultureId = absorbedIntoCultureId
        };

        await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);

        // Update the absorbing culture's population
        if (!string.IsNullOrEmpty(absorbedIntoCultureId))
        {
            var dominant = await context.GetAsync<Culture>(CollectionName, absorbedIntoCultureId, cancellationToken)
                .ConfigureAwait(false);

            if (dominant is not null)
            {
                var updatedDominant = dominant with { Population = dominant.Population + culture.Population };
                await context.UpsertAsync(CollectionName, updatedDominant, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task HandleCultureExpansionAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var culture = await context.GetAsync<Culture>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (culture is null)
        {
            return;
        }

        var payload = evt.Payload.RootElement;
        var newRegionId = GetStringProperty(payload, "regionId") ?? GetStringProperty(payload, "RegionId");

        if (!string.IsNullOrEmpty(newRegionId) && !culture.RegionIds.Contains(newRegionId))
        {
            var regions = new List<string>(culture.RegionIds) { newRegionId };
            var updated = culture with { RegionIds = regions };
            await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task HandlePopulationChangeAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var culture = await context.GetAsync<Culture>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (culture is null)
        {
            return;
        }

        var payload = evt.Payload.RootElement;
        var newPopulation = GetLongProperty(payload, "newPopulation") ?? GetLongProperty(payload, "NewPopulation");

        if (newPopulation is null)
        {
            var delta = GetLongProperty(payload, "delta") ?? GetLongProperty(payload, "Delta") ?? 0;
            newPopulation = culture.Population + delta;
        }

        var status = culture.Status;
        if (newPopulation <= 0 && status == CultureStatus.Active)
        {
            status = CultureStatus.Extinct;
        }
        else if (newPopulation > 0 && newPopulation < culture.Population / 2 && status == CultureStatus.Active)
        {
            status = CultureStatus.Declining;
        }

        var updated = culture with
        {
            Population = newPopulation.Value,
            Status = status
        };

        await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
    }

    private static string? GetStringProperty(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String)
        {
            return prop.GetString();
        }
        return null;
    }

    private static long? GetLongProperty(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.Number)
        {
            return prop.GetInt64();
        }
        return null;
    }

    private static string[]? GetStringArrayProperty(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.Array)
        {
            var result = new List<string>();
            foreach (var item in prop.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    var str = item.GetString();
                    if (!string.IsNullOrEmpty(str))
                    {
                        result.Add(str);
                    }
                }
            }
            return result.ToArray();
        }
        return null;
    }
}
