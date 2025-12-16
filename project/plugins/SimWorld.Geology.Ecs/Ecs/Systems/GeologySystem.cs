using System;
using System.Text.Json;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.EventSourcing;
using SimWorld.Abstractions.Events;
using SimWorld.Geology.Abstractions;
using GeologyPlate = SimWorld.Geology.Abstractions.Plate;
using SimWorld.Geology.Ecs;
using SimWorld.Geology.Ecs.Geology;
using SimWorld.EventSourcing;
using EventSourcingWorldStateContext = SimWorld.Abstractions.EventSourcing.IWorldStateContext;

namespace SimWorld.Geology.Ecs.Systems;

/// <summary>
/// ECS system responsible for geological simulation including plate tectonics,
/// erosion, and geological event emission.
/// </summary>
public class GeologySystem : IGeologySystem
{
    private readonly HeightfieldSimulator _heightfieldSimulator;
    private readonly IGeologyRepository _geologyRepository;
    private readonly IEventStore _eventStore;
    private readonly ISignificancePolicy _significancePolicy;
    private readonly TerrainSourceManager _terrainSourceManager;

    private long _lastErosionEpochTick;
    private const long ErosionEpochInterval = 10_000;

    /// <summary>
    /// Initializes a new instance of the <see cref="GeologySystem"/> class.
    /// </summary>
    public GeologySystem(
        HeightfieldSimulator heightfieldSimulator,
        IGeologyRepository geologyRepository,
        IEventStore eventStore,
        ISignificancePolicy significancePolicy,
        TerrainSourceManager terrainSourceManager)
    {
        _heightfieldSimulator = heightfieldSimulator ?? throw new ArgumentNullException(nameof(heightfieldSimulator));
        _geologyRepository = geologyRepository ?? throw new ArgumentNullException(nameof(geologyRepository));
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
        _significancePolicy = significancePolicy ?? throw new ArgumentNullException(nameof(significancePolicy));
        _terrainSourceManager = terrainSourceManager ?? throw new ArgumentNullException(nameof(terrainSourceManager));
    }

    /// <inheritdoc />
    public async Task UpdateAsync(World world, float deltaTime)
    {
        if (world is null) throw new ArgumentNullException(nameof(world));

        // 1. Simulate heightfield evolution (tectonics + erosion)
        var heightfield = await _heightfieldSimulator.SimulateAsync(world, deltaTime);

        // 2. Detect and emit geological events
        await DetectAndEmitGeologicalEvents(world, heightfield);

        // 3. Check for erosion epoch summary emission
        if (world.CurrentTick - _lastErosionEpochTick >= ErosionEpochInterval)
        {
            await EmitErosionEpochSummary(world);
            _lastErosionEpochTick = world.CurrentTick;
        }
    }

    private async Task DetectAndEmitGeologicalEvents(World world, float[,] heightfield)
    {
        // Placeholder for event detection logic
        // In a full implementation, this would:
        // 1. Query plates from repository
        // 2. Detect collisions using TectonicEngine
        // 3. Create candidate events
        // 4. Filter through significance policy
        // 5. Emit significant events

        // Example stub for PlateUplift detection
        var plates = await _geologyRepository.GetPlatesByWorldId(world.Id);

        foreach (var plate in plates)
        {
            // Detect plate collisions and uplift events
            // This is a placeholder - real implementation would use TectonicEngine

            // Example: Create a candidate PlateUplift event
            var candidateEvent = CreatePlateUpliftEvent(world, plate, 1.0f); // 1.0 CLU uplift

            // Filter through significance policy
            if (_significancePolicy.ShouldEmit(candidateEvent, CreateWorldStateContext(world)))
            {
                await _eventStore.AppendEvent(candidateEvent);
            }
        }
    }

    private WorldEvent CreatePlateUpliftEvent(World world, GeologyPlate plate, float upliftAmount)
    {
        var payload = JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            // RFC-005 §2.3 / plate-uplift-event schema
            plateA = plate.Id,
            plateB = plate.Id,
            collisionType = "Convergent",
            upliftAmount = upliftAmount,
            affectedArea = 100.0 // square CLU (stub value)
        }));

        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = world.Id,
            SchemaVersion = 1,
            Tick = world.CurrentTick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = Rfc005EventTypes.GeologyEvents.PlateUplift,
            DomainLayer = "Geology",
            EntityType = "Plate",
            EntityId = plate.Id,
            Payload = payload,
            PreviousHash = world.CurrentHash,
            Hash = ComputeEventHash(world, payload),
            Description = $"Plate {plate.Id} experienced {upliftAmount} CLU of uplift",
            SignificanceScore = 7
        };
    }

    private async Task EmitErosionEpochSummary(World world)
    {
        // Placeholder for erosion epoch summary (RFC-005 §2.4 / erosion-epoch-summary-event schema)
        var duration = world.CurrentTick - _lastErosionEpochTick;

        var payload = JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            duration,
            totalSedimentMoved = 1_000_000_000.0, // stub value in canonical mass units
            majorRiverDeltas = new[]
            {
                new { regionId = "region_delta_stub", growth = 50.0 } // CLU
            },
            maxErosionPoint = new { x = 100.0, y = 50.0, amount = -0.2 } // CLU
        }));

        var erosionEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = world.Id,
            SchemaVersion = 1,
            Tick = world.CurrentTick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = Rfc005EventTypes.GeologyEvents.ErosionEpochSummary,
            DomainLayer = "Geology",
            EntityType = "World",
            EntityId = world.Id,
            Payload = payload,
            PreviousHash = world.CurrentHash,
            Hash = ComputeEventHash(world, payload),
            Description = $"Erosion epoch summary for ticks {_lastErosionEpochTick}-{world.CurrentTick}",
            SignificanceScore = 5
        };

        await _eventStore.AppendEvent(erosionEvent);
    }

    private string ComputeEventHash(World world, JsonDocument payload)
    {
        // Placeholder - real implementation would use CanonicalJsonSerializer + SHA256
        return $"hash_{Guid.NewGuid():N}";
    }

    private EventSourcingWorldStateContext CreateWorldStateContext(World world)
    {
        // Return a simple context implementation
        return new SimpleWorldStateContext();
    }

    private class SimpleWorldStateContext : EventSourcingWorldStateContext
    {
        // Marker implementation for now
    }
}
