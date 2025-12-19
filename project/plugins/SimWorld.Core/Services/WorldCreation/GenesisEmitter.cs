using System;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.WorldCreation;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Geology.Abstractions;
using System.Text.Json;

namespace SimWorld.Core.Services.WorldCreation;

/// <summary>
/// Creates the Genesis event and initializes world document.
/// </summary>
public class GenesisEmitter
{
    private readonly IEventStore _events;
    private readonly IWorldRepository _worlds;

    public GenesisEmitter(IEventStore events, IWorldRepository worlds)
    {
        _events = events;
        _worlds = worlds;
    }

    public async Task<string> EmitGenesisAsync(
        WorldCreationConfig config,
        CancellationToken ct)
    {
        // Generate world ID
        var worldId = $"world_{Guid.NewGuid():N}";

        var nowSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // Create world document for genesis using current World schema
        var world = new World
        {
            Id = worldId,
            Seed = checked((int)config.Seed),
            CurrentTick = 0,
            CurrentPhase = config.InitialPhase.ToString(),
            GenesisHash = string.Empty,
            CurrentHash = string.Empty,
            CreatedAt = nowSeconds,
            UpdatedAt = nowSeconds
        };

        // Create Genesis event payload
        var genesisPayload = new GenesisEventPayload
        {
            Seed = config.Seed,
            WorldName = config.Name,
            CanonicalScale = config.Scale,
            TerrainSource = config.Terrain.TerrainSource,
            PlateCount = config.PlateCount,
            PrimordialLexemeCount = config.PrimordialLexemeCount,
            InitialPhase = config.InitialPhase,
            AdditionalParams = new()
        };

        using var payloadJson = JsonSerializer.SerializeToDocument(genesisPayload);

        // Emit Genesis event (tick 0, null previous hash)
        var genesisEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = 0,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = Rfc020EventTypes.WorldEvents.Genesis,
            DomainLayer = "World",
            EntityType = "World",
            EntityId = worldId,
            Payload = payloadJson,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = "Genesis event",
            SignificanceScore = 10
        };

        var appendedEvent = await _events.AppendEvent(genesisEvent, ct).ConfigureAwait(false);

        // Update world hash fields based on the appended genesis event
        world = world with
        {
            GenesisHash = appendedEvent.Hash,
            CurrentHash = appendedEvent.Hash,
            UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };

        await _worlds.Create(world, ct).ConfigureAwait(false);

        return worldId;
    }
}
