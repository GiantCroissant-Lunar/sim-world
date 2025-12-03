using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Abstractions.Geology;
using SimWorld.Abstractions.Space;
using SimWorld.Abstractions.WorldCreation;
using System.Text.Json;

namespace SimWorld.Core.Services.WorldCreation;

/// <summary>
/// Initializes the terrain heightfield.
/// </summary>
public class PhysicalBootstrapper
{
    private readonly IHeightfieldService _heightfield;
    private readonly IEventStore _events;

    public PhysicalBootstrapper(
        IHeightfieldService heightfield,
        IEventStore events)
    {
        _heightfield = heightfield;
        _events = events;
    }

    public async Task<PhysicalBootstrapResult> BootstrapAsync(
        string worldId,
        WorldCreationConfig config,
        IReadOnlyList<Region> regions,
        CancellationToken ct)
    {
        var tick = 2; // After spatial bootstrap

        switch (config.Terrain.TerrainSource)
        {
            case TerrainSourceKind.ProceduralTectonics:
                return await BootstrapProceduralAsync(worldId, config, regions, tick, ct);

            case TerrainSourceKind.ExternalHeightfieldFixed:
            case TerrainSourceKind.ExternalHeightfieldSeeded:
                return await BootstrapExternalAsync(worldId, config, regions, tick, ct);

            case TerrainSourceKind.ExternalKeyframed:
                return await BootstrapKeyframedAsync(worldId, config, regions, tick, ct);

            default:
                throw new ArgumentException($"Unknown terrain source: {config.Terrain.TerrainSource}");
        }
    }

    private async Task<PhysicalBootstrapResult> BootstrapProceduralAsync(
        string worldId,
        WorldCreationConfig config,
        IReadOnlyList<Region> regions,
        long tick,
        CancellationToken ct)
    {
        var rng = new Random((int)config.Seed + 1000);

        // Initialize heightfield with noise
        var heightfield = await _heightfield.CreateEmpty(
            config.Scale.WorldExtent,
            resolution: 1024);

        // Apply continental/oceanic base heights
        foreach (var region in regions)
        {
            var isOceanic = rng.NextDouble() < 0.7; // 70% ocean
            var baseHeight = isOceanic
                ? rng.NextDouble() * -3.0 - 1.0 // -4 to -1 CLU
                : rng.NextDouble() * 0.5 + 0.1;  // 0.1 to 0.6 CLU

            await _heightfield.FillRegion(heightfield, region, baseHeight);
        }

        // Add noise for terrain variation
        await _heightfield.ApplyPerlinNoise(heightfield,
            octaves: 6,
            persistence: 0.5,
            scale: 100.0,
            seed: config.Seed);

        // Emit TerrainSourceSet event
        await _events.AppendEvent(new WorldEvent
        {
            WorldId = worldId,
            Tick = tick,
            EventType = Rfc020EventTypes.Geology.TerrainSourceSet,
            DomainLayer = "Geology",
            EntityType = "World",
            EntityId = worldId,
            Payload = JsonSerializer.Serialize(new
            {
                Source = "ProceduralTectonics",
                Resolution = 1024,
                Checksum = _heightfield.ComputeChecksum(heightfield)
            }),
            PreviousHash = null, // Will be set by event store
            Timestamp = DateTimeOffset.UtcNow
        }, ct);

        return new PhysicalBootstrapResult
        {
            TerrainSource = TerrainSourceKind.ProceduralTectonics,
            HeightfieldResolution = 1024,
            HeightfieldChecksum = _heightfield.ComputeChecksum(heightfield)
        };
    }

    private async Task<PhysicalBootstrapResult> BootstrapExternalAsync(
        string worldId,
        WorldCreationConfig config,
        IReadOnlyList<Region> regions,
        long tick,
        CancellationToken ct)
    {
        // TODO: Implement external heightfield loading
        // This would load from external DEM sources

        // For now, create a placeholder heightfield
        var heightfield = await _heightfield.CreateEmpty(
            config.Scale.WorldExtent,
            resolution: 1024);

        // Emit TerrainSourceSet event
        await _events.AppendEvent(new WorldEvent
        {
            WorldId = worldId,
            Tick = tick,
            EventType = Rfc020EventTypes.Geology.TerrainSourceSet,
            DomainLayer = "Geology",
            EntityType = "World",
            EntityId = worldId,
            Payload = JsonSerializer.Serialize(new
            {
                Source = config.Terrain.TerrainSource.ToString(),
                Resolution = 1024,
                ExternalSourceId = config.Terrain.ExternalSourceId,
                Checksum = _heightfield.ComputeChecksum(heightfield)
            }),
            PreviousHash = null, // Will be set by event store
            Timestamp = DateTimeOffset.UtcNow
        }, ct);

        return new PhysicalBootstrapResult
        {
            TerrainSource = config.Terrain.TerrainSource,
            HeightfieldResolution = 1024,
            HeightfieldChecksum = _heightfield.ComputeChecksum(heightfield)
        };
    }

    private async Task<PhysicalBootstrapResult> BootstrapKeyframedAsync(
        string worldId,
        WorldCreationConfig config,
        IReadOnlyList<Region> regions,
        long tick,
        CancellationToken ct)
    {
        // TODO: Implement keyframed terrain loading
        // This would register all keyframes and load the first one

        // For now, create a placeholder heightfield
        var heightfield = await _heightfield.CreateEmpty(
            config.Scale.WorldExtent,
            resolution: 1024);

        // Emit TerrainSourceSet event
        await _events.AppendEvent(new WorldEvent
        {
            WorldId = worldId,
            Tick = tick,
            EventType = Rfc020EventTypes.Geology.TerrainSourceSet,
            DomainLayer = "Geology",
            EntityType = "World",
            EntityId = worldId,
            Payload = JsonSerializer.Serialize(new
            {
                Source = "ExternalKeyframed",
                Resolution = 1024,
                KeyframeCount = config.Terrain.Keyframes?.Count ?? 0,
                Checksum = _heightfield.ComputeChecksum(heightfield)
            }),
            PreviousHash = null, // Will be set by event store
            Timestamp = DateTimeOffset.UtcNow
        }, ct);

        return new PhysicalBootstrapResult
        {
            TerrainSource = TerrainSourceKind.ExternalKeyframed,
            HeightfieldResolution = 1024,
            HeightfieldChecksum = _heightfield.ComputeChecksum(heightfield)
        };
    }
}

/// <summary>
/// Result of physical bootstrap stage.
/// </summary>
public record PhysicalBootstrapResult
{
    public required TerrainSourceKind TerrainSource { get; init; }
    public required int HeightfieldResolution { get; init; }
    public required string HeightfieldChecksum { get; init; }
    public int? KeyframeCount { get; init; }
}
