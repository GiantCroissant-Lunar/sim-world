using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Storage.ArangoDB;
using SimWorld.Storage.ArangoDB.Repositories;
using Xunit;

namespace SimWorld.Tests.Integration.Storage;

[Trait("Category", "Integration")]
public sealed class EventRepositoryTests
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

    private static WorldEvent CreateSampleEvent(string worldId, long tick)
    {
        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UnixEpoch,
            EventType = "TestEvent",
            DomainLayer = "World",
            EntityType = "World",
            EntityId = worldId,
            Payload = JsonDocument.Parse("{}"),
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };
    }

    [Fact]
    public async Task Append_and_GetLastEvent_round_trip_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var repository = new EventRepository(context);

        var worldId = $"world_task22_{Guid.NewGuid():N}";

        var e1 = CreateSampleEvent(worldId, 1);
        var e2 = CreateSampleEvent(worldId, 2);

        await repository.AppendAsync(e1);
        await repository.AppendAsync(e2);

        var last = await repository.GetLastEventAsync(worldId);

        Assert.NotNull(last);
        Assert.Equal(worldId, last!.WorldId);
        Assert.Equal(2, last.Tick);
    }

    [Fact]
    public async Task QueryAsync_applies_filters_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var repository = new EventRepository(context);

        var worldId = $"world_task22_query_{Guid.NewGuid():N}";

        var events = new List<WorldEvent>
        {
            CreateSampleEvent(worldId, 1),
            CreateSampleEvent(worldId, 5),
            CreateSampleEvent(worldId, 10),
            CreateSampleEvent(worldId, 20)
        };

        foreach (var evt in events)
        {
            await repository.AppendAsync(evt);
        }

        var query = new EventQuery
        {
            WorldId = worldId,
            FromTick = 5,
            ToTick = 10,
            DomainLayer = "World",
            EntityType = "World",
            EntityId = worldId,
            EventTypes = new[] { "TestEvent" }
        };

        var result = await repository.QueryAsync(query);

        Assert.Collection(
            result,
            e => Assert.Equal(5, e.Tick),
            e => Assert.Equal(10, e.Tick));
    }
}
