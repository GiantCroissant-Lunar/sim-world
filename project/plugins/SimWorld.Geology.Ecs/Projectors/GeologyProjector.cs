using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Events.Materialization;

namespace SimWorld.Geology.Projectors;

/// <summary>
/// Materialized geology state for a region.
/// Stores terrain source configuration and aggregated uplift/erosion metrics.
/// One document is maintained per (world, region) pair.
/// </summary>
public sealed record MaterializedGeologyRegionState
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
    /// Current terrain source kind as a string (matches TerrainSourceKind enum names).
    /// </summary>
    public string? TerrainSourceKind { get; init; }

    /// <summary>
    /// External dataset identifier, if terrain is sourced from external heightfield data.
    /// </summary>
    public string? ExternalSourceId { get; init; }

    /// <summary>
    /// Version or timestamp of the external dataset.
    /// </summary>
    public string? ExternalSourceVersion { get; init; }

    /// <summary>
    /// Import mode for external heightfield (e.g., Fixed or Seeded).
    /// </summary>
    public string? ExternalImportMode { get; init; }

    /// <summary>
    /// Nominal grid resolution in meters.
    /// </summary>
    public double? ResolutionMeters { get; init; }

    /// <summary>
    /// Checksum of the imported heightfield bytes.
    /// </summary>
    public string? Checksum { get; init; }

    /// <summary>
    /// Cumulative uplift in canonical length units (CLU).
    /// </summary>
    public double CumulativeUplift { get; init; }

    /// <summary>
    /// Amount of uplift from the latest PlateUplift event.
    /// </summary>
    public double? LastUpliftAmount { get; init; }

    /// <summary>
    /// Tick of the latest PlateUplift event.
    /// </summary>
    public long? LastUpliftTick { get; init; }

    /// <summary>
    /// Cumulative delta growth from erosion summaries in canonical length units (CLU).
    /// </summary>
    public double CumulativeDeltaGrowth { get; init; }

    /// <summary>
    /// Tick of the latest ErosionEpochSummary event affecting this region.
    /// </summary>
    public long? LastErosionEpochTick { get; init; }

    /// <summary>
    /// Schema version for forward compatibility.
    /// </summary>
    public int SchemaVersion { get; init; } = 1;
}

/// <summary>
/// Projects geology-related events into materialized regional geology state.
/// Handles RFC-005 geology events: PlateUplift, ErosionEpochSummary,
/// ExternalHeightfieldImported, and TerrainSourceChanged.
/// </summary>
public sealed class GeologyProjector : IEventProjector
{
    /// <summary>
    /// Collection name for geology region documents in the projection context.
    /// </summary>
    public const string CollectionName = "geology_regions";

    private static readonly HashSet<string> EventTypes = new(StringComparer.Ordinal)
    {
        Rfc005EventTypes.GeologyEvents.PlateUplift,
        Rfc005EventTypes.GeologyEvents.ErosionEpochSummary,
        Rfc005EventTypes.GeologyEvents.ExternalHeightfieldImported,
        Rfc005EventTypes.GeologyEvents.TerrainSourceChanged
    };

    /// <inheritdoc />
    public IReadOnlySet<string> HandledEventTypes => EventTypes;

    /// <inheritdoc />
    public string DomainLayer => "Geology";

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
            case var t when t == Rfc005EventTypes.GeologyEvents.ExternalHeightfieldImported:
                await HandleExternalHeightfieldImportedAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;

            case var t when t == Rfc005EventTypes.GeologyEvents.TerrainSourceChanged:
                await HandleTerrainSourceChangedAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;

            case var t when t == Rfc005EventTypes.GeologyEvents.PlateUplift:
                await HandlePlateUpliftAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;

            case var t when t == Rfc005EventTypes.GeologyEvents.ErosionEpochSummary:
                await HandleErosionEpochSummaryAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
        }
    }

    /// <inheritdoc />
    public Task RebuildAsync(
        IAsyncEnumerable<WorldEvent> events,
        CancellationToken cancellationToken = default)
    {
        // Let BatchProjector handle ordered application; this projector is
        // stateless beyond what is stored in the projection context, so
        // per-event ApplyAsync is sufficient.
        return Task.CompletedTask;
    }

    private static async Task HandleExternalHeightfieldImportedAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var payload = evt.Payload.RootElement;

        var worldId = evt.WorldId;
        var regionId = GetStringProperty(payload, "regionId") ?? evt.EntityId;

        var sourceId = GetStringProperty(payload, "sourceId");
        var sourceVersion = GetStringProperty(payload, "sourceVersion");
        var importMode = GetStringProperty(payload, "importMode");
        var checksum = GetStringProperty(payload, "checksum");
        var resolution = GetDoubleProperty(payload, "resolutionMeters");

        var docId = $"{worldId}:{regionId}";

        var existing = await context.GetAsync<MaterializedGeologyRegionState>(
            CollectionName,
            docId,
            cancellationToken).ConfigureAwait(false);

        var state = new MaterializedGeologyRegionState
        {
            Id = docId,
            WorldId = worldId,
            RegionId = regionId,
            Tick = evt.Tick,
            TerrainSourceKind = importMode is null ? existing?.TerrainSourceKind : "ExternalHeightfield",
            ExternalSourceId = sourceId ?? existing?.ExternalSourceId,
            ExternalSourceVersion = sourceVersion ?? existing?.ExternalSourceVersion,
            ExternalImportMode = importMode ?? existing?.ExternalImportMode,
            ResolutionMeters = resolution ?? existing?.ResolutionMeters,
            Checksum = checksum ?? existing?.Checksum,
            CumulativeUplift = existing?.CumulativeUplift ?? 0,
            LastUpliftAmount = existing?.LastUpliftAmount,
            LastUpliftTick = existing?.LastUpliftTick,
            CumulativeDeltaGrowth = existing?.CumulativeDeltaGrowth ?? 0,
            LastErosionEpochTick = existing?.LastErosionEpochTick,
            SchemaVersion = existing?.SchemaVersion ?? 1
        };

        await context.UpsertAsync(CollectionName, state, cancellationToken).ConfigureAwait(false);
    }

    private static async Task HandleTerrainSourceChangedAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var payload = evt.Payload.RootElement;

        var worldId = evt.WorldId;
        var regionId = evt.EntityId;

        var newSource = GetStringProperty(payload, "newSource");
        var externalSourceId = GetStringProperty(payload, "externalSourceId");

        var docId = $"{worldId}:{regionId}";

        var existing = await context.GetAsync<MaterializedGeologyRegionState>(
            CollectionName,
            docId,
            cancellationToken).ConfigureAwait(false);

        var state = (existing ?? new MaterializedGeologyRegionState
        {
            Id = docId,
            WorldId = worldId,
            RegionId = regionId,
            Tick = evt.Tick,
            CumulativeUplift = 0,
            CumulativeDeltaGrowth = 0
        }) with
        {
            Tick = evt.Tick,
            TerrainSourceKind = newSource ?? existing?.TerrainSourceKind,
            ExternalSourceId = externalSourceId ?? existing?.ExternalSourceId
        };

        await context.UpsertAsync(CollectionName, state, cancellationToken).ConfigureAwait(false);
    }

    private static async Task HandlePlateUpliftAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var payload = evt.Payload.RootElement;

        var worldId = evt.WorldId;
        var regionId = evt.EntityId;

        var upliftAmount = GetDoubleProperty(payload, "upliftAmount") ?? 0.0;

        var docId = $"{worldId}:{regionId}";

        var existing = await context.GetAsync<MaterializedGeologyRegionState>(
            CollectionName,
            docId,
            cancellationToken).ConfigureAwait(false);

        var cumulativeUplift = existing?.CumulativeUplift ?? 0.0;

        var state = new MaterializedGeologyRegionState
        {
            Id = docId,
            WorldId = worldId,
            RegionId = regionId,
            Tick = evt.Tick,
            TerrainSourceKind = existing?.TerrainSourceKind,
            ExternalSourceId = existing?.ExternalSourceId,
            ExternalSourceVersion = existing?.ExternalSourceVersion,
            ExternalImportMode = existing?.ExternalImportMode,
            ResolutionMeters = existing?.ResolutionMeters,
            Checksum = existing?.Checksum,
            CumulativeUplift = cumulativeUplift + upliftAmount,
            LastUpliftAmount = upliftAmount,
            LastUpliftTick = evt.Tick,
            CumulativeDeltaGrowth = existing?.CumulativeDeltaGrowth ?? 0.0,
            LastErosionEpochTick = existing?.LastErosionEpochTick,
            SchemaVersion = existing?.SchemaVersion ?? 1
        };

        await context.UpsertAsync(CollectionName, state, cancellationToken).ConfigureAwait(false);
    }

    private static async Task HandleErosionEpochSummaryAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var payload = evt.Payload.RootElement;

        if (!payload.TryGetProperty("majorRiverDeltas", out var deltas) ||
            deltas.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        var worldId = evt.WorldId;

        foreach (var delta in deltas.EnumerateArray())
        {
            var regionId = GetStringProperty(delta, "regionId");
            if (string.IsNullOrEmpty(regionId))
            {
                continue;
            }

            var growth = GetDoubleProperty(delta, "growth") ?? 0.0;

            var docId = $"{worldId}:{regionId}";

            var existing = await context.GetAsync<MaterializedGeologyRegionState>(
                CollectionName,
                docId,
                cancellationToken).ConfigureAwait(false);

            var cumulativeGrowth = existing?.CumulativeDeltaGrowth ?? 0.0;

            var state = new MaterializedGeologyRegionState
            {
                Id = docId,
                WorldId = worldId,
                RegionId = regionId,
                Tick = evt.Tick,
                TerrainSourceKind = existing?.TerrainSourceKind,
                ExternalSourceId = existing?.ExternalSourceId,
                ExternalSourceVersion = existing?.ExternalSourceVersion,
                ExternalImportMode = existing?.ExternalImportMode,
                ResolutionMeters = existing?.ResolutionMeters,
                Checksum = existing?.Checksum,
                CumulativeUplift = existing?.CumulativeUplift ?? 0.0,
                LastUpliftAmount = existing?.LastUpliftAmount,
                LastUpliftTick = existing?.LastUpliftTick,
                CumulativeDeltaGrowth = cumulativeGrowth + growth,
                LastErosionEpochTick = evt.Tick,
                SchemaVersion = existing?.SchemaVersion ?? 1
            };

            await context.UpsertAsync(CollectionName, state, cancellationToken).ConfigureAwait(false);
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

    private static double? GetDoubleProperty(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.Number)
        {
            return prop.GetDouble();
        }

        return null;
    }
}
