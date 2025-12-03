using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Settlement;
using SimWorld.Abstractions.Time;
using SimWorld.Core.Events.Materialization;

namespace SimWorld.Projectors;

public enum SettlementStatus
{
    Active,
    Abandoned,
    Destroyed
}

public sealed record MaterializedSettlement
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public required SettlementType Type { get; init; }

    public required string RegionId { get; init; }

    public required string CultureId { get; init; }

    public string? StateId { get; init; }

    public required long Population { get; init; }

    public required CanonicalTick FoundedTick { get; init; }

    public CanonicalTick? AbandonedTick { get; init; }

    public required bool IsCapital { get; init; }

    public required SettlementStatus Status { get; init; }
}

/// <summary>
/// Projects settlement-related events into materialized settlement state.
/// Handles SettlementFounded, SettlementAbandoned, and population changes.
/// </summary>
public sealed class SettlementProjector : IEventProjector
{
    /// <summary>
    /// Collection name for settlements in the projection context.
    /// </summary>
    public const string CollectionName = "settlements";

    private static readonly HashSet<string> EventTypes = new(StringComparer.Ordinal)
    {
        "SettlementFounded",
        "SettlementAbandoned",
        "PopulationGrowth",
        "PopulationDecline",
        "SettlementRebuilt",
        "SettlementDestroyed",
        "SettlementRenamed",
        "SettlementCapitalChanged"
    };

    /// <inheritdoc />
    public IReadOnlySet<string> HandledEventTypes => EventTypes;

    /// <inheritdoc />
    public string DomainLayer => "Settlement";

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
            case "SettlementFounded":
                await HandleSettlementFoundedAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "SettlementAbandoned":
                await HandleSettlementAbandonedAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "PopulationGrowth":
            case "PopulationDecline":
                await HandlePopulationChangeAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "SettlementRebuilt":
                await HandleSettlementRebuiltAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "SettlementDestroyed":
                await HandleSettlementDestroyedAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "SettlementRenamed":
                await HandleSettlementRenamedAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "SettlementCapitalChanged":
                await HandleCapitalChangedAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
        }
    }

    /// <inheritdoc />
    public async Task RebuildAsync(
        IAsyncEnumerable<WorldEvent> events,
        CancellationToken cancellationToken = default)
    {
        // RebuildAsync is typically called with a temporary context
        // For now, this is a no-op as ApplyBatchAsync handles batching
        await Task.CompletedTask;
    }

    private async Task HandleSettlementFoundedAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var payload = evt.Payload.RootElement;

        var name = GetStringProperty(payload, "name") ?? GetStringProperty(payload, "Name") ?? "Unknown";
        var regionId = GetStringProperty(payload, "regionId") ?? GetStringProperty(payload, "RegionId") ?? string.Empty;
        var cultureId = GetStringProperty(payload, "founderCultureId") ?? GetStringProperty(payload, "FounderCultureId") ?? GetStringProperty(payload, "cultureId") ?? string.Empty;
        var initialPopulation = GetLongProperty(payload, "initialPopulation") ?? GetLongProperty(payload, "InitialPopulation") ?? 100;

        var settlement = new MaterializedSettlement
        {
            Id = evt.EntityId,
            Name = name,
            RegionId = regionId,
            CultureId = cultureId,
            Population = initialPopulation,
            FoundedTick = CanonicalTick.FromLong(evt.Tick),
            IsCapital = false,
            Status = SettlementStatus.Active,
            Type = ClassifySettlementType(initialPopulation)
        };

        await context.UpsertAsync(CollectionName, settlement, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleSettlementAbandonedAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var settlement = await context.GetAsync<MaterializedSettlement>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (settlement is null)
        {
            return;
        }

        var updated = settlement with
        {
            Status = SettlementStatus.Abandoned,
            Population = 0,
            AbandonedTick = CanonicalTick.FromLong(evt.Tick)
        };

        await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandlePopulationChangeAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var settlement = await context.GetAsync<MaterializedSettlement>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (settlement is null)
        {
            return;
        }

        var payload = evt.Payload.RootElement;
        var newPopulation = GetLongProperty(payload, "newPopulation") ?? GetLongProperty(payload, "NewPopulation");

        if (newPopulation is null)
        {
            // Try to get delta instead
            var delta = GetLongProperty(payload, "delta") ?? GetLongProperty(payload, "Delta") ?? 0;
            newPopulation = settlement.Population + delta;
        }

        var updated = settlement with
        {
            Population = newPopulation.Value,
            Type = ClassifySettlementType(newPopulation.Value)
        };

        await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleSettlementRebuiltAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var settlement = await context.GetAsync<MaterializedSettlement>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (settlement is null)
        {
            return;
        }

        var payload = evt.Payload.RootElement;
        var newPopulation = GetLongProperty(payload, "initialPopulation") ?? GetLongProperty(payload, "InitialPopulation") ?? 100;

        var updated = settlement with
        {
            Status = SettlementStatus.Active,
            Population = newPopulation,
            Type = ClassifySettlementType(newPopulation),
            AbandonedTick = null
        };

        await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleSettlementDestroyedAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var settlement = await context.GetAsync<MaterializedSettlement>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (settlement is null)
        {
            return;
        }

        var updated = settlement with
        {
            Status = SettlementStatus.Destroyed,
            Population = 0
        };

        await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleSettlementRenamedAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var settlement = await context.GetAsync<MaterializedSettlement>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (settlement is null)
        {
            return;
        }

        var payload = evt.Payload.RootElement;
        var newName = GetStringProperty(payload, "newName") ?? GetStringProperty(payload, "NewName");

        if (string.IsNullOrEmpty(newName))
        {
            return;
        }

        var updated = settlement with { Name = newName };

        await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleCapitalChangedAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var payload = evt.Payload.RootElement;
        var oldCapitalId = GetStringProperty(payload, "oldCapitalId") ?? GetStringProperty(payload, "OldCapitalId");
        var newCapitalId = GetStringProperty(payload, "newCapitalId") ?? GetStringProperty(payload, "NewCapitalId") ?? evt.EntityId;
        var stateId = GetStringProperty(payload, "stateId") ?? GetStringProperty(payload, "StateId");

        // Remove capital status from old capital
        if (!string.IsNullOrEmpty(oldCapitalId))
        {
            var oldCapital = await context.GetAsync<MaterializedSettlement>(CollectionName, oldCapitalId, cancellationToken)
                .ConfigureAwait(false);

            if (oldCapital is not null)
            {
                var updatedOld = oldCapital with { IsCapital = false };
                await context.UpsertAsync(CollectionName, updatedOld, cancellationToken).ConfigureAwait(false);
            }
        }

        // Set capital status on new capital
        var newCapital = await context.GetAsync<MaterializedSettlement>(CollectionName, newCapitalId, cancellationToken)
            .ConfigureAwait(false);

        if (newCapital is not null)
        {
            var updatedNew = newCapital with
            {
                IsCapital = true,
                StateId = stateId ?? newCapital.StateId
            };
            await context.UpsertAsync(CollectionName, updatedNew, cancellationToken).ConfigureAwait(false);
        }
    }

    private static SettlementType ClassifySettlementType(long population)
    {
        return population switch
        {
            >= 100_000 => SettlementType.Metropolis,
            >= 10_000 => SettlementType.City,
            >= 1_000 => SettlementType.Town,
            _ => SettlementType.Village
        };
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
        if (element.TryGetProperty(propertyName, out var prop))
        {
            if (prop.ValueKind == JsonValueKind.Number)
            {
                return prop.GetInt64();
            }
        }
        return null;
    }
}
