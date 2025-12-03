using System;
using System.Text.Json;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Core;
using SimWorld.EventSourcing;
using SimWorld.Storage.ArangoDB;
using SimWorld.Storage.ArangoDB.Repositories;
using SimWorld.Time.Runtime;
using Xunit;

namespace SimWorld.Tests.Integration.Core;

[Trait("Category", "Integration")]
public sealed class WorldServiceTests
{
    private static bool IntegrationEnabled =>
        string.Equals(
            Environment.GetEnvironmentVariable("SIMWORLD_ENABLE_ARANGO_TESTS"),
            "1",
            StringComparison.OrdinalIgnoreCase);

    private static ArangoDbOptions CreateOptions(string? databaseOverride = null)
    {
        var url = Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_URL") ?? "http://localhost:8529";
        var database = databaseOverride
                       ?? Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_DATABASE")
                       ?? "simworld";
        var username = Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_USERNAME") ?? "root";
        var password = Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_PASSWORD") ?? "simworld_dev";

        return new ArangoDbOptions
        {
            Url = url,
            Database = database,
            Username = username,
            Password = password
        };
    }

    [Fact]
    public async Task CreateWorld_persists_world_and_genesis_event_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);

        var worldRepository = new WorldRepository(context);
        var eventRepository = new EventRepository(context);
        var eventStore = new EventStore(eventRepository);
        var clock = new CanonicalClock();
        var service = new WorldService(worldRepository, eventStore, clock);

        var parameters = new WorldParameters
        {
            Seed = 12345,
            PlateCount = 6,
            SpeciesCount = 3
        };

        var world = await service.CreateWorldAsync(parameters);

        Assert.NotNull(world);
        Assert.False(string.IsNullOrWhiteSpace(world.Id));
        Assert.Equal(parameters.Seed, world.Seed);
        Assert.False(string.IsNullOrWhiteSpace(world.GenesisHash));
        Assert.False(string.IsNullOrWhiteSpace(world.CurrentHash));

        // Verify world record was persisted.
        var reloadedWorld = await worldRepository.GetById(world.Id);
        Assert.NotNull(reloadedWorld);
        Assert.Equal(world.Id, reloadedWorld!.Id);

        // Verify genesis event was persisted with null previous hash and non-empty hash.
        var query = new EventQuery
        {
            WorldId = world.Id,
            FromTick = null,
            ToTick = null,
            DomainLayer = "World",
            EntityType = "World",
            EntityId = world.Id,
            EventTypes = new[] { "Genesis" }
        };

        var events = await eventStore.QueryEvents(query);

        var genesis = Assert.Single(events);
        Assert.Equal(world.Id, genesis.WorldId);
        Assert.Null(genesis.PreviousHash);
        Assert.False(string.IsNullOrWhiteSpace(genesis.Hash));

        // Basic payload sanity check: it should contain the seed value.
        using var payload = genesis.Payload;
        var root = payload.RootElement;
        Assert.True(root.TryGetProperty("Seed", out var seedProperty));
        Assert.Equal(parameters.Seed, seedProperty.GetInt32());
    }
}
