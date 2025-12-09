using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Space;
using SimWorld.Abstractions.Time;

namespace SimWorld.Window.Avalonia.Services.InMemory;

/// <summary>
/// Seeds in-memory stores with sample data for development/demo purposes.
/// </summary>
public static class InMemoryDataSeeder
{
    private const string DefaultWorldId = "world_demo_001";

    /// <summary>
    /// Seeds all in-memory stores with sample data.
    /// </summary>
    public static async Task SeedAsync(
        IWorldRepository worldRepository,
        IRegionRepository regionRepository,
        IEventStore eventStore)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // Seed world
        var world = new World
        {
            Id = DefaultWorldId,
            Seed = 42,
            CurrentTick = 1000,
            CreatedAt = now,
            UpdatedAt = now,
            CurrentPhase = "Geological",
            GenesisHash = "0000000000000000000000000000000000000000000000000000000000000000",
            CurrentHash = "0000000000000000000000000000000000000000000000000000000000000000"
        };
        await worldRepository.Create(world);

        // Seed regions with polygons
        var regions = CreateSampleRegions();
        foreach (var region in regions)
        {
            await regionRepository.SaveAsync(region);
        }

        // Seed events
        var events = CreateSampleEvents();
        foreach (var evt in events)
        {
            await eventStore.AppendEvent(evt);
        }
    }

    private static List<Region> CreateSampleRegions()
    {
        var regions = new List<Region>();
        var random = new Random(42); // Fixed seed for reproducibility

        // Create a grid of regions
        var gridSize = 4;
        var cellSize = 200.0;
        var biomes = new[] { "Forest", "Plains", "Mountains", "Desert", "Tundra", "Swamp" };

        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                var regionId = $"region_{x}_{y}";
                var baseX = x * cellSize;
                var baseY = y * cellSize;

                // Create polygon with slight variations for natural look
                var vertices = new List<Point2>
                {
                    new(baseX + random.NextDouble() * 20, baseY + random.NextDouble() * 20),
                    new(baseX + cellSize - random.NextDouble() * 20, baseY + random.NextDouble() * 20),
                    new(baseX + cellSize - random.NextDouble() * 20, baseY + cellSize - random.NextDouble() * 20),
                    new(baseX + random.NextDouble() * 20, baseY + cellSize - random.NextDouble() * 20)
                };

                // Calculate centroid
                var centerX = baseX + cellSize / 2;
                var centerY = baseY + cellSize / 2;

                var region = new Region
                {
                    Id = new RegionId(regionId),
                    WorldId = DefaultWorldId,
                    Level = 0,
                    Site = new Point2(centerX, centerY),
                    Type = RegionType.VoronoiCell,
                    Status = RegionStatus.Active,
                    Vertices = vertices,
                    Area = new CanonicalArea(cellSize * cellSize),
                    Biome = biomes[random.Next(biomes.Length)],
                    FormedTick = new CanonicalTick(0),
                    DissolvedTick = null,
                    ParentId = null,
                    NeighborIds = GetNeighborIds(x, y, gridSize)
                };

                regions.Add(region);
            }
        }

        return regions;
    }

    private static List<RegionId> GetNeighborIds(int x, int y, int gridSize)
    {
        var neighbors = new List<RegionId>();
        var offsets = new[] { (-1, 0), (1, 0), (0, -1), (0, 1) };

        foreach (var (dx, dy) in offsets)
        {
            var nx = x + dx;
            var ny = y + dy;
            if (nx >= 0 && nx < gridSize && ny >= 0 && ny < gridSize)
            {
                neighbors.Add(new RegionId($"region_{nx}_{ny}"));
            }
        }

        return neighbors;
    }

    private static List<WorldEvent> CreateSampleEvents()
    {
        var events = new List<WorldEvent>();
        var eventTypes = new[]
        {
            ("WorldCreated", "World", "World"),
            ("RegionFormed", "Geology", "Region"),
            ("ClimateUpdated", "Climate", "Region"),
            ("ErosionEpoch", "Geology", "Region"),
            ("BiomeChanged", "Ecology", "Region"),
            ("SpeciesSpawned", "Species", "Region"),
            ("SettlementFounded", "Culture", "Settlement"),
            ("LanguageEvolved", "Language", "Language")
        };

        var random = new Random(42);
        var chainId = Guid.NewGuid().ToString("N");

        // Genesis event
        events.Add(CreateEvent(0, "WorldCreated", "World", "World", DefaultWorldId, null, null));

        // Region formation events
        for (int x = 0; x < 4; x++)
        {
            for (int y = 0; y < 4; y++)
            {
                var regionId = $"region_{x}_{y}";
                events.Add(CreateEvent(
                    tick: 10 + x * 4 + y,
                    eventType: "RegionFormed",
                    domainLayer: "Geology",
                    entityType: "Region",
                    entityId: regionId,
                    causalEventId: null,
                    causalChainId: null));
            }
        }

        // Simulation events at various ticks
        for (int i = 0; i < 50; i++)
        {
            var tick = 100 + i * 20;
            var (eventType, domain, entityType) = eventTypes[random.Next(1, eventTypes.Length)];
            var regionX = random.Next(4);
            var regionY = random.Next(4);
            var entityId = entityType == "Region"
                ? $"region_{regionX}_{regionY}"
                : string.Format(CultureInfo.InvariantCulture, "{0}_{1}", entityType.ToLowerInvariant(), i);

            events.Add(CreateEvent(
                tick: tick,
                eventType: eventType,
                domainLayer: domain,
                entityType: entityType,
                entityId: entityId,
                causalEventId: i > 0 && random.NextDouble() > 0.7 ? events[^1].Id : null,
                causalChainId: i > 0 && random.NextDouble() > 0.7 ? chainId : null));
        }

        return events;
    }

    private static WorldEvent CreateEvent(
        long tick,
        string eventType,
        string domainLayer,
        string entityType,
        string entityId,
        string? causalEventId,
        string? causalChainId)
    {
        var payload = JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            details = $"Sample {eventType} event",
            tick
        }));

        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = DefaultWorldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = eventType,
            DomainLayer = domainLayer,
            EntityType = entityType,
            EntityId = entityId,
            Payload = payload,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = causalEventId,
            CausalChainId = causalChainId,
            Description = $"Sample {eventType} at tick {tick}",
            SignificanceScore = null
        };
    }
}
