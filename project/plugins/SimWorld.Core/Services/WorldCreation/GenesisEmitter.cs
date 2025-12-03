using System;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Abstractions.WorldCreation;
using SimWorld.Abstractions.Space;
using SimWorld.Abstractions.Time;
using SimWorld.Abstractions.Geology;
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

        // Create world document
        var world = new World
        {
            Id = worldId,
            Name = config.Name,
            Description = config.Description,
            Seed = config.Seed,
            CanonicalScale = config.Scale,
            CreatedAt = DateTimeOffset.UtcNow,
            CurrentTick = 0
        };

        await _worlds.Create(world, ct);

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

        // Emit Genesis event (tick 0, null previous hash)
        await _events.AppendEvent(new WorldEvent
        {
            WorldId = worldId,
            Tick = 0,
            EventType = Rfc020EventTypes.World.Genesis,
            DomainLayer = "World",
            EntityType = "World",
            EntityId = worldId,
            Payload = JsonSerializer.Serialize(genesisPayload),
            PreviousHash = null,
            Timestamp = DateTimeOffset.UtcNow
        }, ct);

        return worldId;
    }
}
