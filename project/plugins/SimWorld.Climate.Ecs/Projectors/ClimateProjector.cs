using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Ecs;
using SimWorld.Abstractions.Events;
using SimWorld.Events.Materialization;

namespace SimWorld.Climate.Projectors;

public sealed record MaterializedClimateState
{
    public required string Id { get; init; }

    public required string WorldId { get; init; }

    public required ClimateData Data { get; init; }
}

public sealed class ClimateProjector : IEventProjector
{
    public const string CollectionName = "climate_regions";

    private static readonly HashSet<string> EventTypes = new(StringComparer.Ordinal)
    {
        Rfc005EventTypes.ClimateEvents.Desertification
    };

    public IReadOnlySet<string> HandledEventTypes => EventTypes;

    public string DomainLayer => "Climate";

    public async Task ApplyAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken = default)
    {
        if (evt is null) throw new ArgumentNullException(nameof(evt));
        if (context is null) throw new ArgumentNullException(nameof(context));

        cancellationToken.ThrowIfCancellationRequested();

        if (evt.EventType == Rfc005EventTypes.ClimateEvents.Desertification)
        {
            var payload = evt.Payload.RootElement;

            var regionId = GetStringProperty(payload, "regionId") ?? evt.EntityId;

            var temperature = GetDoubleProperty(payload, "temperature") ?? 0.0;
            var moisture = GetDoubleProperty(payload, "moisture") ?? 0.0;
            var precipitation = GetDoubleProperty(payload, "precipitation") ?? 0.0;
            var isDrought = GetBoolProperty(payload, "isDrought") ?? false;
            var koppenClass = GetStringProperty(payload, "koppenClass");

            var climateData = new ClimateData(
                RegionId: regionId,
                Tick: evt.Tick,
                Temperature: temperature,
                Moisture: moisture,
                Precipitation: precipitation,
                IsDrought: isDrought,
                KoppenClass: koppenClass);

            var document = new MaterializedClimateState
            {
                Id = $"{evt.WorldId}:{regionId}:{evt.Tick}",
                WorldId = evt.WorldId,
                Data = climateData
            };

            await context.UpsertAsync(CollectionName, document, cancellationToken).ConfigureAwait(false);
        }
    }

    public Task RebuildAsync(
        IAsyncEnumerable<WorldEvent> events,
        CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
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
