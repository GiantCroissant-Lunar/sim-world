using System.Text.Json;
using Microsoft.Extensions.Logging;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Ecs;
using SimWorld.Species.Ecs.Components;
using SimWorld.Ecs.Components.Physical;
using SimWorld.Ecs.Components.SocioCultural;
using SimWorld.Ecs.Worlds;
using RegionRef = SimWorld.Ecs.Components.Physical.RegionRef;

namespace SimWorld.Ecs.StateBuilder;

/// <summary>
/// Builds ECS world state from snapshot + events.
/// </summary>
/// <remarks>
/// Per RFC-012 §6.2, this implementation supports rebuilding world state
/// from a snapshot plus event tail for efficient replay. This enables:
/// - Time-travel debugging
/// - Efficient state reconstruction at any tick
/// - Snapshot verification
/// </remarks>
public sealed class EcsStateBuilder : IEcsStateBuilder
{
    private readonly ILogger<EcsStateBuilder>? _logger;

    private static readonly PhysicalSnapshotData PhysicalSnapshotDataTypeAnchor = new([]);
    private static readonly PhysicalRegionData PhysicalRegionDataTypeAnchor = new(
        "__type_anchor__",
        0,
        0,
        0,
        0,
        0,
        0);
    private static readonly EcoSnapshotData EcoSnapshotDataTypeAnchor = new([]);
    private static readonly EcoPopulationData EcoPopulationDataTypeAnchor = new(
        "__type_anchor__",
        "__type_anchor__",
        0,
        0);
    private static readonly SocioCulturalSnapshotData SocioCulturalSnapshotDataTypeAnchor = new([], []);
    private static readonly SocioCultureData SocioCultureDataTypeAnchor = new("__type_anchor__", "__type_anchor__");
    private static readonly SocioSettlementData SocioSettlementDataTypeAnchor = new("__type_anchor__", "__type_anchor__", 0);

    /// <summary>
    /// Initializes a new instance of the <see cref="EcsStateBuilder"/> class.
    /// </summary>
    /// <param name="logger">Optional logger.</param>
    public EcsStateBuilder(ILogger<EcsStateBuilder>? logger = null)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ISimWorld> BuildWorldStateAsync(
        string domainName,
        EcsWorldSnapshot? snapshot,
        IAsyncEnumerable<WorldEvent> eventsSinceSnapshot,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(domainName);
        ArgumentNullException.ThrowIfNull(eventsSinceSnapshot);
        ct.ThrowIfCancellationRequested();

        var world = CreateWorld(domainName);

        // If snapshot provided, deserialize and populate world
        if (snapshot != null)
        {
            await DeserializeSnapshotAsync(world, snapshot, ct);
            _logger?.LogDebug("Restored {Domain} world from snapshot at tick {Tick}",
                domainName, snapshot.Tick);
        }

        // Apply events since snapshot
        var eventCount = 0;
        await foreach (var evt in eventsSinceSnapshot.WithCancellation(ct))
        {
            ApplyEvent(world, evt);
            eventCount++;
        }

        _logger?.LogDebug("Applied {EventCount} events to {Domain} world",
            eventCount, domainName);

        return world;
    }

    private static ISimWorld CreateWorld(string domainName)
    {
        return domainName switch
        {
            PhysicalWorld.Domain => new PhysicalWorld("rebuild"),
            EcoWorld.Domain => new EcoWorld("rebuild"),
            SocioCulturalWorld.Domain => new SocioCulturalWorld("rebuild"),
            _ => throw new ArgumentException($"Unknown domain: {domainName}", nameof(domainName))
        };
    }

    private Task DeserializeSnapshotAsync(ISimWorld world, EcsWorldSnapshot snapshot, CancellationToken ct)
    {
        // Deserialize based on world type
        return world.DomainName switch
        {
            PhysicalWorld.Domain => DeserializePhysicalSnapshot((PhysicalWorld)world, snapshot, ct),
            EcoWorld.Domain => DeserializeEcoSnapshot((EcoWorld)world, snapshot, ct),
            SocioCulturalWorld.Domain => DeserializeSocioCulturalSnapshot((SocioCulturalWorld)world, snapshot, ct),
            _ => Task.CompletedTask
        };
    }

    private Task DeserializePhysicalSnapshot(PhysicalWorld world, EcsWorldSnapshot snapshot, CancellationToken ct)
    {
        _ = PhysicalSnapshotDataTypeAnchor;
        _ = PhysicalRegionDataTypeAnchor;

        // Deserialize Physical world entities from snapshot
        var data = JsonSerializer.Deserialize<PhysicalSnapshotData>(snapshot.SerializedData);
        if (data == null) return Task.CompletedTask;

        // Reconstruct entities
        foreach (var region in data.Regions)
        {
            world.EcsWorld.Create(
                new RegionRef(region.RegionId),
                new TerrainData(region.Elevation, region.Slope, region.Roughness),
                new ClimateCell(region.Temperature, region.Moisture, region.Pressure));
        }

        return Task.CompletedTask;
    }

    private Task DeserializeEcoSnapshot(EcoWorld world, EcsWorldSnapshot snapshot, CancellationToken ct)
    {
        _ = EcoSnapshotDataTypeAnchor;
        _ = EcoPopulationDataTypeAnchor;

        var data = JsonSerializer.Deserialize<EcoSnapshotData>(snapshot.SerializedData);
        if (data == null) return Task.CompletedTask;

        foreach (var pop in data.Populations)
        {
            world.EcsWorld.Create(
                new RegionRef(pop.RegionId),
                new SpeciesPopulation(pop.SpeciesId, pop.Population),
                new CarryingCapacity(pop.Capacity));
        }

        return Task.CompletedTask;
    }

    private Task DeserializeSocioCulturalSnapshot(SocioCulturalWorld world, EcsWorldSnapshot snapshot, CancellationToken ct)
    {
        _ = SocioCulturalSnapshotDataTypeAnchor;
        _ = SocioCultureDataTypeAnchor;
        _ = SocioSettlementDataTypeAnchor;

        var data = JsonSerializer.Deserialize<SocioCulturalSnapshotData>(snapshot.SerializedData);
        if (data == null) return Task.CompletedTask;

        foreach (var culture in data.Cultures)
        {
            world.EcsWorld.Create(
                new CultureRef(culture.CultureId),
                new RegionRef(culture.RegionId));
        }

        foreach (var settlement in data.Settlements)
        {
            world.EcsWorld.Create(
                new SettlementRef(settlement.SettlementId, settlement.Population),
                new RegionRef(settlement.RegionId));
        }

        return Task.CompletedTask;
    }

    private void ApplyEvent(ISimWorld world, WorldEvent evt)
    {
        // Route event to appropriate handler based on domain and type
        switch (world.DomainName)
        {
            case PhysicalWorld.Domain:
                ApplyPhysicalEvent((PhysicalWorld)world, evt);
                break;
            case EcoWorld.Domain:
                ApplyEcoEvent((EcoWorld)world, evt);
                break;
            case SocioCulturalWorld.Domain:
                ApplySocioCulturalEvent((SocioCulturalWorld)world, evt);
                break;
        }
    }

    private void ApplyPhysicalEvent(PhysicalWorld world, WorldEvent evt)
    {
        switch (evt.EventType)
        {
            case "RegionCreated":
                ApplyRegionCreated(world, evt);
                break;
            case "TerrainUpdated":
                ApplyTerrainUpdated(world, evt);
                break;
            case "ClimateUpdated":
                ApplyClimateUpdated(world, evt);
                break;
            // Add more event handlers as needed
        }
    }

    private void ApplyEcoEvent(EcoWorld world, WorldEvent evt)
    {
        switch (evt.EventType)
        {
            case "PopulationEstablished":
                ApplyPopulationEstablished(world, evt);
                break;
            case "PopulationChanged":
                ApplyPopulationChanged(world, evt);
                break;
            case "SpeciesExtinct":
                ApplySpeciesExtinct(world, evt);
                break;
        }
    }

    private void ApplySocioCulturalEvent(SocioCulturalWorld world, WorldEvent evt)
    {
        switch (evt.EventType)
        {
            case "CultureEstablished":
                ApplyCultureEstablished(world, evt);
                break;
            case "SettlementFounded":
                ApplySettlementFounded(world, evt);
                break;
            case "SettlementPopulationChanged":
                ApplySettlementPopulationChanged(world, evt);
                break;
        }
    }

    // Physical event handlers
    private void ApplyRegionCreated(PhysicalWorld world, WorldEvent evt)
    {
        var payload = evt.Payload.RootElement;
        var regionId = payload.GetProperty("regionId").GetString()!;
        var elevation = payload.TryGetProperty("elevation", out var e) ? e.GetSingle() : 0f;
        var slope = payload.TryGetProperty("slope", out var s) ? s.GetSingle() : 0f;
        var roughness = payload.TryGetProperty("roughness", out var r) ? r.GetSingle() : 0f;

        world.EcsWorld.Create(
            new RegionRef(regionId),
            new TerrainData(elevation, slope, roughness));
    }

    private void ApplyTerrainUpdated(PhysicalWorld world, WorldEvent evt)
    {
        // Find entity and update terrain data
        // This is a simplified version - real implementation would query by RegionRef
        var payload = evt.Payload.RootElement;
        var regionId = payload.GetProperty("regionId").GetString()!;
        // Update logic would go here
    }

    private void ApplyClimateUpdated(PhysicalWorld world, WorldEvent evt)
    {
        var payload = evt.Payload.RootElement;
        var regionId = payload.GetProperty("regionId").GetString()!;
        // Update logic would go here
    }

    // Eco event handlers
    private void ApplyPopulationEstablished(EcoWorld world, WorldEvent evt)
    {
        var payload = evt.Payload.RootElement;
        var regionId = payload.GetProperty("regionId").GetString()!;
        var speciesId = payload.GetProperty("speciesId").GetString()!;
        var population = payload.GetProperty("population").GetInt64();
        var capacity = payload.TryGetProperty("capacity", out var c) ? c.GetInt64() : population * 2;

        world.EcsWorld.Create(
            new RegionRef(regionId),
            new SpeciesPopulation(speciesId, population),
            new CarryingCapacity(capacity));
    }

    private void ApplyPopulationChanged(EcoWorld world, WorldEvent evt)
    {
        // Find and update population entity
        var payload = evt.Payload.RootElement;
        var regionId = payload.GetProperty("regionId").GetString()!;
        var speciesId = payload.GetProperty("speciesId").GetString()!;
        // Update logic would go here
    }

    private void ApplySpeciesExtinct(EcoWorld world, WorldEvent evt)
    {
        // Find and remove population entity
        var payload = evt.Payload.RootElement;
        var regionId = payload.GetProperty("regionId").GetString()!;
        var speciesId = payload.GetProperty("speciesId").GetString()!;
        // Remove logic would go here
    }

    // Socio-Cultural event handlers
    private void ApplyCultureEstablished(SocioCulturalWorld world, WorldEvent evt)
    {
        var payload = evt.Payload.RootElement;
        var cultureId = payload.GetProperty("cultureId").GetString()!;
        var regionId = payload.GetProperty("regionId").GetString()!;

        world.EcsWorld.Create(
            new CultureRef(cultureId),
            new RegionRef(regionId));
    }

    private void ApplySettlementFounded(SocioCulturalWorld world, WorldEvent evt)
    {
        var payload = evt.Payload.RootElement;
        var settlementId = payload.GetProperty("settlementId").GetString()!;
        var regionId = payload.GetProperty("regionId").GetString()!;
        var population = payload.TryGetProperty("population", out var p) ? p.GetInt64() : 100;

        world.EcsWorld.Create(
            new SettlementRef(settlementId, population),
            new RegionRef(regionId));
    }

    private void ApplySettlementPopulationChanged(SocioCulturalWorld world, WorldEvent evt)
    {
        // Find and update settlement population
        var payload = evt.Payload.RootElement;
        var settlementId = payload.GetProperty("settlementId").GetString()!;
        // Update logic would go here
    }
}

// Snapshot data classes for serialization
internal record PhysicalSnapshotData(List<PhysicalRegionData> Regions);
internal record PhysicalRegionData(
    string RegionId,
    float Elevation,
    float Slope,
    float Roughness,
    float Temperature,
    float Moisture,
    float Pressure);

internal record EcoSnapshotData(List<EcoPopulationData> Populations);
internal record EcoPopulationData(
    string RegionId,
    string SpeciesId,
    long Population,
    long Capacity);

internal record SocioCulturalSnapshotData(
    List<SocioCultureData> Cultures,
    List<SocioSettlementData> Settlements);
internal record SocioCultureData(string CultureId, string RegionId);
internal record SocioSettlementData(string SettlementId, string RegionId, long Population);
