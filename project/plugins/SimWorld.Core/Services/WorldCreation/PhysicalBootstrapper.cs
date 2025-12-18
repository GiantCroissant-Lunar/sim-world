using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Geology.Abstractions;
using SimWorld.Spatial.Abstractions;
using SimWorld.WorldCreation;
using System.Text.Json;

namespace SimWorld.Core.Services.WorldCreation;

/// <summary>
/// Initializes the terrain heightfield.
/// </summary>
public class PhysicalBootstrapper
{
    private readonly IHeightfieldService _heightfield;
    private readonly IEventStore _events;
    private readonly ITerrainKeyframeService _terrainKeyframes;

    public PhysicalBootstrapper(
        IHeightfieldService heightfield,
        IEventStore events,
        ITerrainKeyframeService terrainKeyframes)
    {
        _heightfield = heightfield;
        _events = events;
        _terrainKeyframes = terrainKeyframes;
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
        var rng = new Random(checked((int)config.Seed + 1000));

        // Initialize heightfield with noise
        var heightfield = await _heightfield.CreateEmpty(
            config.Scale.WorldExtent,
            resolution: 1024,
            ct).ConfigureAwait(false);

        // Apply continental/oceanic base heights
        foreach (var region in regions)
        {
            var isOceanic = rng.NextDouble() < 0.7; // 70% ocean
            var baseHeight = isOceanic
                ? rng.NextDouble() * -3.0 - 1.0 // -4 to -1 CLU
                : rng.NextDouble() * 0.5 + 0.1;  // 0.1 to 0.6 CLU

            await _heightfield.FillRegion(heightfield, region, baseHeight, ct).ConfigureAwait(false);
        }

        // Add noise for terrain variation
        await _heightfield.ApplyPerlinNoise(heightfield,
            octaves: 6,
            persistence: 0.5,
            scale: 100.0,
            seed: config.Seed,
            ct).ConfigureAwait(false);

        var checksum = _heightfield.ComputeChecksum(heightfield);

        // Emit TerrainSourceSet event using current WorldEvent schema
        var payload = new
        {
            source = TerrainSourceKind.ProceduralTectonics.ToString(),
            resolution = heightfield.Resolution,
            checksum
        };

        using var payloadJson = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = Rfc020EventTypes.GeologyEvents.TerrainSourceSet,
            DomainLayer = "Geology",
            EntityType = "World",
            EntityId = worldId,
            Payload = payloadJson,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = "Terrain source initialized (procedural tectonics)",
            SignificanceScore = 7
        };

        await _events.AppendEvent(worldEvent, ct).ConfigureAwait(false);

        return new PhysicalBootstrapResult
        {
            TerrainSource = TerrainSourceKind.ProceduralTectonics,
            HeightfieldResolution = heightfield.Resolution,
            HeightfieldChecksum = checksum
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
            resolution: 1024,
            ct).ConfigureAwait(false);

        var checksum = _heightfield.ComputeChecksum(heightfield);

        var payload = new
        {
            source = config.Terrain.TerrainSource.ToString(),
            resolution = heightfield.Resolution,
            externalSourceId = config.Terrain.ExternalSourceId,
            externalSourceVersion = config.Terrain.ExternalSourceVersion,
            checksum
        };

        using var payloadJson = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = Rfc020EventTypes.GeologyEvents.TerrainSourceSet,
            DomainLayer = "Geology",
            EntityType = "World",
            EntityId = worldId,
            Payload = payloadJson,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = "Terrain source initialized (external heightfield)",
            SignificanceScore = 7
        };

        await _events.AppendEvent(worldEvent, ct).ConfigureAwait(false);

        return new PhysicalBootstrapResult
        {
            TerrainSource = config.Terrain.TerrainSource,
            HeightfieldResolution = heightfield.Resolution,
            HeightfieldChecksum = checksum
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
            resolution: 1024,
            ct).ConfigureAwait(false);

        var keyframes = config.Terrain.Keyframes;
        var keyframeCount = keyframes?.Count ?? 0;
        var checksum = _heightfield.ComputeChecksum(heightfield);

        // Register keyframes with the runtime keyframe service so the Physical World
        // can construct timelines and anchoring state (RFC-015 §7.1).
        if (keyframes is { Count: > 0 })
        {
            foreach (var keyframe in keyframes)
            {
                // Ensure keyframe worldId matches the newly created world
                var worldKeyframe = keyframe.WorldId == worldId
                    ? keyframe
                    : keyframe with { WorldId = worldId };

                await _terrainKeyframes.RegisterKeyframeAsync(worldKeyframe, ct).ConfigureAwait(false);
            }
        }

        // Emit one TerrainKeyframeRegistered event per configured keyframe (RFC-015 §5.1)
        if (keyframes is { Count: > 0 })
        {
            foreach (var keyframe in keyframes)
            {
                var keyframePayload = new
                {
                    worldId,
                    tick = keyframe.Tick,
                    ageInMillionsOfYears = keyframe.AgeInMillionsOfYears,
                    sourceKind = keyframe.SourceKind.ToString(),
                    externalSourceId = keyframe.ExternalSourceId,
                    externalSourceVersion = keyframe.ExternalSourceVersion,
                    heightfieldChecksum = keyframe.HeightfieldChecksum,
                    keyframeId = keyframe.Id,
                    anchoring = new
                    {
                        anchorStrength = keyframe.Anchoring.AnchorStrength,
                        maxDriftClu = keyframe.Anchoring.MaxDriftClu,
                        lockBathymetry = keyframe.Anchoring.LockBathymetry
                    }
                };

                using var keyframePayloadJson = JsonSerializer.SerializeToDocument(keyframePayload);

                var keyframeEvent = new WorldEvent
                {
                    Id = Guid.NewGuid().ToString("N"),
                    WorldId = worldId,
                    SchemaVersion = 1,
                    Tick = tick,
                    RecordedAt = DateTimeOffset.UtcNow,
                    EventType = Rfc020EventTypes.GeologyEvents.TerrainKeyframeRegistered,
                    DomainLayer = "Geology",
                    EntityType = "TerrainKeyframe",
                    EntityId = keyframe.Id,
                    Payload = keyframePayloadJson,
                    PreviousHash = null,
                    Hash = string.Empty,
                    CausalEventId = null,
                    CausalChainId = null,
                    Description = "Terrain keyframe registered during world creation",
                    SignificanceScore = 6
                };

                await _events.AppendEvent(keyframeEvent, ct).ConfigureAwait(false);
            }
        }

        var payload = new
        {
            source = TerrainSourceKind.ExternalKeyframed.ToString(),
            resolution = heightfield.Resolution,
            keyframeCount,
            extrapolationMode = config.Terrain.ExtrapolationMode.ToString(),
            checksum
        };

        using var payloadJson = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = Rfc020EventTypes.GeologyEvents.TerrainSourceSet,
            DomainLayer = "Geology",
            EntityType = "World",
            EntityId = worldId,
            Payload = payloadJson,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = "Terrain source initialized (external keyframed)",
            SignificanceScore = 7
        };

        await _events.AppendEvent(worldEvent, ct).ConfigureAwait(false);

        return new PhysicalBootstrapResult
        {
            TerrainSource = TerrainSourceKind.ExternalKeyframed,
            HeightfieldResolution = heightfield.Resolution,
            HeightfieldChecksum = checksum,
            KeyframeCount = keyframeCount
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
