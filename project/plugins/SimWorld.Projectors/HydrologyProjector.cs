using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Events.Materialization;

namespace SimWorld.Projectors;

public sealed record MaterializedHydrologyRegionState
{
    public required string Id { get; init; }
    public required string WorldId { get; init; }
    public required string RegionId { get; init; }
    public required long Tick { get; init; }
    public double? LastMegaFloodPeakDischarge { get; init; }
    public string? LastMegaFloodSource { get; init; }
    public string? LastMegaFloodErosionImpact { get; init; }
    public long? LastMegaFloodTick { get; init; }
    public int SchemaVersion { get; init; } = 1;
}

public sealed class HydrologyProjector : IEventProjector
{
    public const string CollectionName = "hydrology_regions";

    private static readonly HashSet<string> EventTypes = new(StringComparer.Ordinal)
    {
        Rfc005EventTypes.HydrologyEvents.MegaFlood
    };

    public IReadOnlySet<string> HandledEventTypes => EventTypes;

    public string DomainLayer => "Hydrology";

    public async Task ApplyAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken = default)
    {
        if (evt is null) throw new ArgumentNullException(nameof(evt));
        if (context is null) throw new ArgumentNullException(nameof(context));

        cancellationToken.ThrowIfCancellationRequested();

        if (evt.EventType == Rfc005EventTypes.HydrologyEvents.MegaFlood)
        {
            await HandleMegaFloodAsync(evt, context, cancellationToken).ConfigureAwait(false);
        }
    }

    public Task RebuildAsync(
        IAsyncEnumerable<WorldEvent> events,
        CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    private static async Task HandleMegaFloodAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var payload = evt.Payload.RootElement;

        var worldId = evt.WorldId;
        var regionId = evt.EntityId;

        var peakDischarge = GetDoubleProperty(payload, "peakDischarge");
        var source = GetStringProperty(payload, "source");
        var erosionImpact = GetStringProperty(payload, "erosionImpact");

        var docId = $"{worldId}:{regionId}";

        var existing = await context.GetAsync<MaterializedHydrologyRegionState>(
            CollectionName,
            docId,
            cancellationToken).ConfigureAwait(false);

        var state = new MaterializedHydrologyRegionState
        {
            Id = docId,
            WorldId = worldId,
            RegionId = regionId,
            Tick = evt.Tick,
            LastMegaFloodPeakDischarge = peakDischarge ?? existing?.LastMegaFloodPeakDischarge,
            LastMegaFloodSource = source ?? existing?.LastMegaFloodSource,
            LastMegaFloodErosionImpact = erosionImpact ?? existing?.LastMegaFloodErosionImpact,
            LastMegaFloodTick = evt.Tick,
            SchemaVersion = existing?.SchemaVersion ?? 1
        };

        await context.UpsertAsync(CollectionName, state, cancellationToken).ConfigureAwait(false);
    }

    private static string? GetStringProperty(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String)
        {
            return prop.GetString();
        }

        return null;
    }

    private static double? GetDoubleProperty(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.Number)
        {
            return prop.GetDouble();
        }

        return null;
    }
}
