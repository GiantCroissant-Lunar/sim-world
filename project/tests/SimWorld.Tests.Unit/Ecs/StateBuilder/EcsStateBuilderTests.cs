using System.Text.Json;
using Arch.Core;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Ecs;
using SimWorld.Species.Ecs.Components;
using SimWorld.Ecs.Components.Physical;
using SimWorld.Ecs.Components.SocioCultural;
using SimWorld.Ecs.StateBuilder;
using SimWorld.Ecs.Worlds;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs.StateBuilder;

/// <summary>
/// Tests for EcsStateBuilder.
/// </summary>
public sealed class EcsStateBuilderTests : IDisposable
{
    private readonly EcsStateBuilder _builder;

    public EcsStateBuilderTests()
    {
        _builder = new EcsStateBuilder();
    }

    public void Dispose()
    {
        // Cleanup if needed
    }

    [Fact]
    public async Task BuildWorldStateAsync_ThrowsArgumentException_WhenDomainNameEmpty()
    {
        // Arrange
        var events = GetEmptyEventStream();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _builder.BuildWorldStateAsync("", null, events));
    }

    [Fact]
    public async Task BuildWorldStateAsync_ThrowsArgumentException_WhenUnknownDomain()
    {
        // Arrange
        var events = GetEmptyEventStream();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _builder.BuildWorldStateAsync("UnknownDomain", null, events));
    }

    [Fact]
    public async Task BuildWorldStateAsync_CreatesPhysicalWorld_WhenDomainIsPhysical()
    {
        // Arrange
        var events = GetEmptyEventStream();

        // Act
        var world = await _builder.BuildWorldStateAsync(PhysicalWorld.Domain, null, events);

        // Assert
        Assert.NotNull(world);
        Assert.Equal(PhysicalWorld.Domain, world.DomainName);
        Assert.IsType<PhysicalWorld>(world);
    }

    [Fact]
    public async Task BuildWorldStateAsync_CreatesEcoWorld_WhenDomainIsEco()
    {
        // Arrange
        var events = GetEmptyEventStream();

        // Act
        var world = await _builder.BuildWorldStateAsync(EcoWorld.Domain, null, events);

        // Assert
        Assert.NotNull(world);
        Assert.Equal(EcoWorld.Domain, world.DomainName);
        Assert.IsType<EcoWorld>(world);
    }

    [Fact]
    public async Task BuildWorldStateAsync_CreatesSocioCulturalWorld_WhenDomainIsSocioCultural()
    {
        // Arrange
        var events = GetEmptyEventStream();

        // Act
        var world = await _builder.BuildWorldStateAsync(SocioCulturalWorld.Domain, null, events);

        // Assert
        Assert.NotNull(world);
        Assert.Equal(SocioCulturalWorld.Domain, world.DomainName);
        Assert.IsType<SocioCulturalWorld>(world);
    }

    [Fact]
    public async Task BuildWorldStateAsync_AppliesRegionCreatedEvent_ToPhysicalWorld()
    {
        // Arrange
        var events = CreateEventsStream(new WorldEvent
        {
            Id = "evt1",
            WorldId = "test",
            SchemaVersion = 1,
            Tick = 1,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "RegionCreated",
            DomainLayer = "Physical",
            EntityType = "Region",
            EntityId = "r1",
            Payload = CreatePayload(new { regionId = "r1", elevation = 500f, slope = 10f, roughness = 0.5f }),
            PreviousHash = null,
            Hash = "hash1"
        });

        // Act
        var world = await _builder.BuildWorldStateAsync(PhysicalWorld.Domain, null, events);

        // Assert
        Assert.NotNull(world);
        var physicalWorld = (PhysicalWorld)world;

        // Verify entity was created
        var query = new QueryDescription().WithAll<RegionRef, TerrainData>();
        var count = 0;
        physicalWorld.EcsWorld.Query(in query, (Entity entity) => count++);
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task BuildWorldStateAsync_AppliesPopulationEstablishedEvent_ToEcoWorld()
    {
        // Arrange
        var events = CreateEventsStream(new WorldEvent
        {
            Id = "evt1",
            WorldId = "test",
            SchemaVersion = 1,
            Tick = 1,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "PopulationEstablished",
            DomainLayer = "Eco",
            EntityType = "Species",
            EntityId = "s1",
            Payload = CreatePayload(new { regionId = "r1", speciesId = "s1", population = 1000L, capacity = 2000L }),
            PreviousHash = null,
            Hash = "hash1"
        });

        // Act
        var world = await _builder.BuildWorldStateAsync(EcoWorld.Domain, null, events);

        // Assert
        Assert.NotNull(world);
        var ecoWorld = (EcoWorld)world;

        var query = new QueryDescription().WithAll<RegionRef, SpeciesPopulation, CarryingCapacity>();
        var count = 0;
        ecoWorld.EcsWorld.Query(in query, (Entity entity) => count++);
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task BuildWorldStateAsync_AppliesCultureEstablishedEvent_ToSocioCulturalWorld()
    {
        // Arrange
        var events = CreateEventsStream(new WorldEvent
        {
            Id = "evt1",
            WorldId = "test",
            SchemaVersion = 1,
            Tick = 1,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "CultureEstablished",
            DomainLayer = "SocioCultural",
            EntityType = "Culture",
            EntityId = "c1",
            Payload = CreatePayload(new { cultureId = "c1", regionId = "r1" }),
            PreviousHash = null,
            Hash = "hash1"
        });

        // Act
        var world = await _builder.BuildWorldStateAsync(SocioCulturalWorld.Domain, null, events);

        // Assert
        Assert.NotNull(world);
        var socioWorld = (SocioCulturalWorld)world;

        var query = new QueryDescription().WithAll<CultureRef, RegionRef>();
        var count = 0;
        socioWorld.EcsWorld.Query(in query, (Entity entity) => count++);
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task BuildWorldStateAsync_AppliesSettlementFoundedEvent_ToSocioCulturalWorld()
    {
        // Arrange
        var events = CreateEventsStream(new WorldEvent
        {
            Id = "evt1",
            WorldId = "test",
            SchemaVersion = 1,
            Tick = 1,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "SettlementFounded",
            DomainLayer = "SocioCultural",
            EntityType = "Settlement",
            EntityId = "set1",
            Payload = CreatePayload(new { settlementId = "set1", regionId = "r1", population = 500L }),
            PreviousHash = null,
            Hash = "hash1"
        });

        // Act
        var world = await _builder.BuildWorldStateAsync(SocioCulturalWorld.Domain, null, events);

        // Assert
        Assert.NotNull(world);
        var socioWorld = (SocioCulturalWorld)world;

        var query = new QueryDescription().WithAll<SettlementRef, RegionRef>();
        var count = 0;
        socioWorld.EcsWorld.Query(in query, (Entity entity) => count++);
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task BuildWorldStateAsync_AppliesMultipleEvents_InOrder()
    {
        // Arrange
        var events = CreateEventsStream(
            new WorldEvent
            {
                Id = "evt1",
                WorldId = "test",
                SchemaVersion = 1,
                Tick = 1,
                RecordedAt = DateTimeOffset.UtcNow,
                EventType = "PopulationEstablished",
                DomainLayer = "Eco",
                EntityType = "Species",
                EntityId = "s1",
                Payload = CreatePayload(new { regionId = "r1", speciesId = "s1", population = 1000L }),
                PreviousHash = null,
                Hash = "hash1"
            },
            new WorldEvent
            {
                Id = "evt2",
                WorldId = "test",
                SchemaVersion = 1,
                Tick = 2,
                RecordedAt = DateTimeOffset.UtcNow,
                EventType = "PopulationEstablished",
                DomainLayer = "Eco",
                EntityType = "Species",
                EntityId = "s2",
                Payload = CreatePayload(new { regionId = "r2", speciesId = "s2", population = 2000L }),
                PreviousHash = "hash1",
                Hash = "hash2"
            }
        );

        // Act
        var world = await _builder.BuildWorldStateAsync(EcoWorld.Domain, null, events);

        // Assert
        Assert.NotNull(world);
        var ecoWorld = (EcoWorld)world;

        var query = new QueryDescription().WithAll<RegionRef, SpeciesPopulation>();
        var count = 0;
        ecoWorld.EcsWorld.Query(in query, (Entity entity) => count++);
        Assert.Equal(2, count);
    }

    [Fact]
    public async Task BuildWorldStateAsync_WithCancellation_ThrowsOperationCanceledException()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var events = CreateEventsStream(new WorldEvent
        {
            Id = "evt1",
            WorldId = "test",
            SchemaVersion = 1,
            Tick = 1,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "PopulationEstablished",
            DomainLayer = "Eco",
            EntityType = "Species",
            EntityId = "s1",
            Payload = CreatePayload(new { regionId = "r1", speciesId = "s1", population = 1000L }),
            PreviousHash = null,
            Hash = "hash1"
        });

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _builder.BuildWorldStateAsync(EcoWorld.Domain, null, events, cts.Token));
    }

    private static JsonDocument CreatePayload(object data)
    {
        return JsonDocument.Parse(JsonSerializer.Serialize(data));
    }

    private static async IAsyncEnumerable<WorldEvent> GetEmptyEventStream()
    {
        await Task.CompletedTask;
        yield break;
    }

    private static async IAsyncEnumerable<WorldEvent> CreateEventsStream(params WorldEvent[] events)
    {
        foreach (var evt in events)
        {
            yield return evt;
        }
        await Task.CompletedTask;
    }
}
