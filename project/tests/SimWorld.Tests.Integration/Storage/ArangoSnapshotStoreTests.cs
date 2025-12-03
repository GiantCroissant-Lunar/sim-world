using System;
using System.Text.Json;
using System.Threading.Tasks;
using SimWorld.Storage;
using SimWorld.Storage.ArangoDB;
using SimWorld.Storage.ArangoDB.Repositories;
using Xunit;

namespace SimWorld.Tests.Integration.Storage;

[Trait("Category", "Integration")]
public sealed class ArangoSnapshotStoreTests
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

    private static WorldSnapshot CreateSnapshot(string worldId, long tick, string chainHash, string stateJson)
    {
        return new WorldSnapshot
        {
            WorldId = worldId,
            Tick = tick,
            ChainHash = chainHash,
            CreatedAt = DateTimeOffset.UtcNow,
            State = JsonDocument.Parse(stateJson)
        };
    }

    [Fact]
    public async Task SaveSnapshotAsync_PersistsSnapshotAndRoundTrips_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoSnapshotStore(context.Database);

        var worldId = $"world_task13_snapshot_rt_{Guid.NewGuid():N}";
        var snapshot = CreateSnapshot(worldId, 10, "hash-10", "{\"value\":10}");

        await store.SaveSnapshotAsync(snapshot);

        var loaded = await store.GetNearestSnapshotAsync(worldId, 10);

        Assert.NotNull(loaded);
        Assert.Equal(snapshot.WorldId, loaded!.WorldId);
        Assert.Equal(snapshot.Tick, loaded.Tick);
        Assert.Equal(snapshot.ChainHash, loaded.ChainHash);
        Assert.Equal(snapshot.CreatedAt.ToUnixTimeSeconds(), loaded.CreatedAt.ToUnixTimeSeconds());
        Assert.Equal(snapshot.State.RootElement.GetRawText(), loaded.State.RootElement.GetRawText());
    }

    [Fact]
    public async Task GetNearestSnapshotAsync_ReturnsClosestSnapshotBelowOrEqualTick_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var store = new ArangoSnapshotStore(context.Database);

        var worldId = $"world_task13_snapshot_nearest_{Guid.NewGuid():N}";

        var s1 = CreateSnapshot(worldId, 5, "hash-5", "{\"value\":5}");
        var s2 = CreateSnapshot(worldId, 10, "hash-10", "{\"value\":10}");
        var s3 = CreateSnapshot(worldId, 20, "hash-20", "{\"value\":20}");

        await store.SaveSnapshotAsync(s1);
        await store.SaveSnapshotAsync(s2);
        await store.SaveSnapshotAsync(s3);

        var at7 = await store.GetNearestSnapshotAsync(worldId, 7);
        var at15 = await store.GetNearestSnapshotAsync(worldId, 15);
        var at25 = await store.GetNearestSnapshotAsync(worldId, 25);
        var at0 = await store.GetNearestSnapshotAsync(worldId, 0);

        Assert.NotNull(at7);
        Assert.Equal(5, at7!.Tick);

        Assert.NotNull(at15);
        Assert.Equal(10, at15!.Tick);

        Assert.NotNull(at25);
        Assert.Equal(20, at25!.Tick);

        Assert.Null(at0);
    }
}
