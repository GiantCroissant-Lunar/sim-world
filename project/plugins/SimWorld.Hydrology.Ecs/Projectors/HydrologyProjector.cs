using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Events.Materialization;

namespace SimWorld.Hydrology.Projectors;

/// <summary>
/// Materialized hydrology state for a region.
/// Stores megaflood history and aggregated hydrological metrics.
/// One document is maintained per (world, region) pair.
/// </summary>
public sealed record MaterializedHydrologyRegionState
{
    /// <summary>
    /// Document identifier in the form "{WorldId}:{RegionId}".
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// World identifier this region belongs to.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Region identifier (e.g., "region_001").
    /// </summary>
    public required string RegionId { get; init; }

    /// <summary>
    /// Tick at which this snapshot was recorded.
    /// </summary>
    public required long Tick { get; init; }

    /// <summary>
    /// Peak discharge of the most recent megaflood affecting this region,
    /// in cubic meters per second (m³/s).
    /// </summary>
    public double? LastMegaFloodPeakDischarge { get; init; }

    /// <summary>
    /// Maximum peak discharge observed across all recorded megafloods
    /// affecting this region, in cubic meters per second (m³/s).
    /// </summary>
    public double? MaxMegaFloodPeakDischarge { get; init; }

    /// <summary>
    /// Total number of megaflood events that have affected this region.
    /// </summary>
    public int MegaFloodCount { get; init; }

    /// <summary>
    /// Source/cause of the most recent megaflood (e.g., GlacialLakeBurst).
    /// </summary>
    public string? LastMegaFloodSource { get; init; }

    /// <summary>
    /// Erosion impact classification of the most recent megaflood
    /// (e.g., CanyonFormation, ScablandCreation).
    /// </summary>
    public string? LastMegaFloodErosionImpact { get; init; }

    /// <summary>
    /// Tick of the most recent megaflood affecting this region.
    /// </summary>
    public long? LastMegaFloodTick { get; init; }

    /// <summary>
    /// Schema version for forward compatibility.
    /// </summary>
    public int SchemaVersion { get; init; } = 1;
}

/// <summary>
/// Projects hydrology-related events into materialized regional hydrology state.
/// Handles RFC-005 hydrology events such as MegaFlood.
/// </summary>
public sealed class HydrologyProjector : IEventProjector
{
    public const string CollectionName = "hydrology_regions";

    private static readonly HashSet<string> EventTypes = new(StringComparer.Ordinal)
    {
        Rfc005EventTypes.HydrologyEvents.MegaFlood
    };

    /// <inheritdoc />
    public IReadOnlySet<string> HandledEventTypes => EventTypes;

    /// <inheritdoc />
    public string DomainLayer => "Hydrology";

    /// <inheritdoc />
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

    /// <inheritdoc />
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

        var lastPeak = peakDischarge ?? existing?.LastMegaFloodPeakDischarge;
        var previousMax = existing?.MaxMegaFloodPeakDischarge;

        double? maxPeak;
        if (previousMax is null && lastPeak is null)
        {
            maxPeak = null;
        }
        else if (previousMax is null)
        {
            maxPeak = lastPeak;
        }
        else if (lastPeak is null)
        {
            maxPeak = previousMax;
        }
        else
        {
            maxPeak = Math.Max(previousMax.Value, lastPeak.Value);
        }

        var floodCount = (existing?.MegaFloodCount ?? 0) + 1;

        var state = new MaterializedHydrologyRegionState
        {
            Id = docId,
            WorldId = worldId,
            RegionId = regionId,
            Tick = evt.Tick,
            LastMegaFloodPeakDischarge = lastPeak,
            MaxMegaFloodPeakDischarge = maxPeak,
            MegaFloodCount = floodCount,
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
