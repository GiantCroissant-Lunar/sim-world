using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Biology;
using SimWorld.Abstractions.Time;
using SimWorld.Core.Events.Materialization;

namespace SimWorld.Projectors;

/// <summary>
/// Status of a species in the simulation.
/// </summary>
public enum SpeciesStatus
{
    /// <summary>
    /// Species is alive and has living populations.
    /// </summary>
    Extant,

    /// <summary>
    /// Species is endangered with declining populations.
    /// </summary>
    Endangered,

    /// <summary>
    /// Species is extinct with no living members.
    /// </summary>
    Extinct
}

/// <summary>
/// Materialized view of a species for projection.
/// </summary>
public sealed record MaterializedSpecies
{
    /// <summary>
    /// Unique identifier for the species.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Primordial "true name" for this species.
    /// </summary>
    public required string PrimordialName { get; init; }

    /// <summary>
    /// ID of the parent species this evolved from (null for genesis species).
    /// </summary>
    public string? ParentSpeciesId { get; init; }

    /// <summary>
    /// Tick when this species emerged through speciation.
    /// </summary>
    public required CanonicalTick EmergenceTick { get; init; }

    /// <summary>
    /// Current status of the species.
    /// </summary>
    public required SpeciesStatus Status { get; init; }

    /// <summary>
    /// Current estimated population of the species.
    /// </summary>
    public long Population { get; init; }

    /// <summary>
    /// IDs of child species that evolved from this one.
    /// </summary>
    public IReadOnlyList<string> ChildSpeciesIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Biomes where this species is adapted to live.
    /// </summary>
    public IReadOnlyList<string> BiomeAdaptations { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Whether this species is intelligent/capable of culture.
    /// </summary>
    public bool IsIntelligent { get; init; }

    /// <summary>
    /// Tick when the species went extinct (if applicable).
    /// </summary>
    public CanonicalTick? ExtinctionTick { get; init; }

    /// <summary>
    /// Cause of extinction (if applicable).
    /// </summary>
    public string? ExtinctionCause { get; init; }

    /// <summary>
    /// Mechanism of speciation that created this species.
    /// </summary>
    public string? SpeciationMechanism { get; init; }

    /// <summary>
    /// Summary of mutations from parent species.
    /// </summary>
    public string? MutationSummary { get; init; }

    /// <summary>
    /// Schema version for migration support.
    /// </summary>
    public int SchemaVersion { get; init; } = 1;
}

/// <summary>
/// Projects species-related events into materialized species state.
/// Handles Speciation, Mutation, Extinction, Migration, and Hybridization events.
/// </summary>
public sealed class SpeciesProjector : IEventProjector
{
    /// <summary>
    /// Collection name for species in the projection context.
    /// </summary>
    public const string CollectionName = "species";

    private static readonly HashSet<string> EventTypes = new(StringComparer.Ordinal)
    {
        "Speciation",
        "Mutation",
        "Extinction",
        "Migration",
        "Hybridization",
        "PopulationChange",
        "BiomeAdaptation"
    };

    /// <inheritdoc />
    public IReadOnlySet<string> HandledEventTypes => EventTypes;

    /// <inheritdoc />
    public string DomainLayer => "Species";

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
            case "Speciation":
                await HandleSpeciationAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "Mutation":
                await HandleMutationAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "Extinction":
                await HandleExtinctionAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "Migration":
                await HandleMigrationAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "Hybridization":
                await HandleHybridizationAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "PopulationChange":
                await HandlePopulationChangeAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "BiomeAdaptation":
                await HandleBiomeAdaptationAsync(evt, context, cancellationToken).ConfigureAwait(false);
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

    private async Task HandleSpeciationAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var payload = evt.Payload.RootElement;

        var parentSpeciesId = GetStringProperty(payload, "parentSpeciesId") ?? GetStringProperty(payload, "ParentSpeciesId");
        var childSpeciesId = GetStringProperty(payload, "childSpeciesId") ?? GetStringProperty(payload, "ChildSpeciesId") ?? evt.EntityId;
        var mechanism = GetStringProperty(payload, "mechanism") ?? GetStringProperty(payload, "Mechanism") ?? "Unknown";
        var mutationSummary = GetStringProperty(payload, "mutationSummary") ?? GetStringProperty(payload, "MutationSummary");
        var primordialName = GetStringProperty(payload, "primordialName") ?? GetStringProperty(payload, "PrimordialName") ?? $"Species_{childSpeciesId}";
        var isIntelligent = GetBoolProperty(payload, "isIntelligent") ?? GetBoolProperty(payload, "IsIntelligent") ?? false;

        // Create the new child species
        var childSpecies = new MaterializedSpecies
        {
            Id = childSpeciesId,
            PrimordialName = primordialName,
            ParentSpeciesId = parentSpeciesId,
            EmergenceTick = CanonicalTick.FromLong(evt.Tick),
            Status = SpeciesStatus.Extant,
            SpeciationMechanism = mechanism,
            MutationSummary = mutationSummary,
            IsIntelligent = isIntelligent,
            Population = GetLongProperty(payload, "initialPopulation") ?? 100
        };

        await context.UpsertAsync(CollectionName, childSpecies, cancellationToken).ConfigureAwait(false);

        // Update parent species to include child reference
        if (!string.IsNullOrEmpty(parentSpeciesId))
        {
            var parent = await context.GetAsync<MaterializedSpecies>(CollectionName, parentSpeciesId, cancellationToken)
                .ConfigureAwait(false);

            if (parent is not null)
            {
                var childIds = new List<string>(parent.ChildSpeciesIds) { childSpeciesId };
                var updatedParent = parent with { ChildSpeciesIds = childIds };
                await context.UpsertAsync(CollectionName, updatedParent, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task HandleMutationAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var species = await context.GetAsync<MaterializedSpecies>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (species is null)
        {
            return;
        }

        var payload = evt.Payload.RootElement;
        var mutationSummary = GetStringProperty(payload, "mutationSummary") ?? GetStringProperty(payload, "MutationSummary");

        if (!string.IsNullOrEmpty(mutationSummary))
        {
            var existingSummary = species.MutationSummary ?? string.Empty;
            var combined = string.IsNullOrEmpty(existingSummary)
                ? mutationSummary
                : $"{existingSummary}; {mutationSummary}";

            var updated = species with { MutationSummary = combined };
            await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task HandleExtinctionAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var species = await context.GetAsync<MaterializedSpecies>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (species is null)
        {
            return;
        }

        var payload = evt.Payload.RootElement;
        var cause = GetStringProperty(payload, "cause") ?? GetStringProperty(payload, "Cause")
            ?? GetStringProperty(payload, "reason") ?? GetStringProperty(payload, "Reason") ?? "Unknown";

        var updated = species with
        {
            Status = SpeciesStatus.Extinct,
            Population = 0,
            ExtinctionTick = CanonicalTick.FromLong(evt.Tick),
            ExtinctionCause = cause
        };

        await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleMigrationAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var species = await context.GetAsync<MaterializedSpecies>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (species is null)
        {
            return;
        }

        var payload = evt.Payload.RootElement;
        var newBiome = GetStringProperty(payload, "targetBiome") ?? GetStringProperty(payload, "TargetBiome");

        if (!string.IsNullOrEmpty(newBiome) && !species.BiomeAdaptations.Contains(newBiome))
        {
            var biomes = new List<string>(species.BiomeAdaptations) { newBiome };
            var updated = species with { BiomeAdaptations = biomes };
            await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task HandleHybridizationAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var payload = evt.Payload.RootElement;

        var parent1Id = GetStringProperty(payload, "parent1Id") ?? GetStringProperty(payload, "Parent1Id");
        var parent2Id = GetStringProperty(payload, "parent2Id") ?? GetStringProperty(payload, "Parent2Id");
        var hybridId = GetStringProperty(payload, "hybridId") ?? GetStringProperty(payload, "HybridId") ?? evt.EntityId;
        var primordialName = GetStringProperty(payload, "primordialName") ?? GetStringProperty(payload, "PrimordialName") ?? $"Hybrid_{hybridId}";

        var hybrid = new MaterializedSpecies
        {
            Id = hybridId,
            PrimordialName = primordialName,
            ParentSpeciesId = parent1Id, // Primary parent
            EmergenceTick = CanonicalTick.FromLong(evt.Tick),
            Status = SpeciesStatus.Extant,
            SpeciationMechanism = $"Hybridization ({parent1Id} x {parent2Id})",
            Population = GetLongProperty(payload, "initialPopulation") ?? 50
        };

        await context.UpsertAsync(CollectionName, hybrid, cancellationToken).ConfigureAwait(false);

        // Update both parents
        await UpdateParentWithChildAsync(context, parent1Id, hybridId, cancellationToken).ConfigureAwait(false);
        await UpdateParentWithChildAsync(context, parent2Id, hybridId, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandlePopulationChangeAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var species = await context.GetAsync<MaterializedSpecies>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (species is null)
        {
            return;
        }

        var payload = evt.Payload.RootElement;
        var newPopulation = GetLongProperty(payload, "newPopulation") ?? GetLongProperty(payload, "NewPopulation");

        if (newPopulation is null)
        {
            var delta = GetLongProperty(payload, "delta") ?? GetLongProperty(payload, "Delta") ?? 0;
            newPopulation = species.Population + delta;
        }

        var status = species.Status;
        if (newPopulation <= 0)
        {
            status = SpeciesStatus.Extinct;
        }
        else if (newPopulation < 1000 && species.Status == SpeciesStatus.Extant)
        {
            status = SpeciesStatus.Endangered;
        }
        else if (newPopulation >= 1000 && species.Status == SpeciesStatus.Endangered)
        {
            status = SpeciesStatus.Extant;
        }

        var updated = species with
        {
            Population = newPopulation.Value,
            Status = status
        };

        await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleBiomeAdaptationAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var species = await context.GetAsync<MaterializedSpecies>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (species is null)
        {
            return;
        }

        var payload = evt.Payload.RootElement;
        var biome = GetStringProperty(payload, "biome") ?? GetStringProperty(payload, "Biome");

        if (!string.IsNullOrEmpty(biome) && !species.BiomeAdaptations.Contains(biome))
        {
            var biomes = new List<string>(species.BiomeAdaptations) { biome };
            var updated = species with { BiomeAdaptations = biomes };
            await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task UpdateParentWithChildAsync(
        IProjectionContext context,
        string? parentId,
        string childId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(parentId))
        {
            return;
        }

        var parent = await context.GetAsync<MaterializedSpecies>(CollectionName, parentId, cancellationToken)
            .ConfigureAwait(false);

        if (parent is not null && !parent.ChildSpeciesIds.Contains(childId))
        {
            var childIds = new List<string>(parent.ChildSpeciesIds) { childId };
            var updatedParent = parent with { ChildSpeciesIds = childIds };
            await context.UpsertAsync(CollectionName, updatedParent, cancellationToken).ConfigureAwait(false);
        }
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

    private static bool? GetBoolProperty(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop))
        {
            if (prop.ValueKind == JsonValueKind.True)
            {
                return true;
            }
            if (prop.ValueKind == JsonValueKind.False)
            {
                return false;
            }
        }
        return null;
    }
}
