using System;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Storage.ArangoDB;
using SimWorld.Storage.ArangoDB.Repositories;
using Xunit;

namespace SimWorld.Tests.Integration.Storage;

[Trait("Category", "Integration")]
public sealed class WorldRepositoryTests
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

    private static World CreateSampleWorld(string id)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        return new World
        {
            Id = id,
            Seed = 12345,
            CurrentTick = 0,
            CurrentPhase = "Geological",
            GenesisHash = "genesis_hash",
            CurrentHash = "current_hash",
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    [Fact]
    public async Task Create_and_GetById_round_trip_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var repository = new WorldRepository(context);

        var id = $"world_task23_{Guid.NewGuid():N}";
        var world = CreateSampleWorld(id);

        await repository.Create(world);

        var loaded = await repository.GetById(id);

        Assert.NotNull(loaded);
        Assert.Equal(id, loaded!.Id);
        Assert.Equal(world.Seed, loaded.Seed);
        Assert.Equal(world.CurrentPhase, loaded.CurrentPhase);
    }

    [Fact]
    public async Task Exists_returns_true_after_create_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var repository = new WorldRepository(context);

        var id = $"world_task23_exists_{Guid.NewGuid():N}";
        var world = CreateSampleWorld(id);

        await repository.Create(world);

        var exists = await repository.Exists(id);

        Assert.True(exists);
    }

    [Fact]
    public async Task Update_modifies_world_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var repository = new WorldRepository(context);

        var id = $"world_task23_update_{Guid.NewGuid():N}";
        var world = CreateSampleWorld(id);

        await repository.Create(world);

        var updated = world with
        {
            CurrentTick = world.CurrentTick + 10,
            CurrentPhase = "Biological",
            CurrentHash = "updated_hash",
            UpdatedAt = world.UpdatedAt + 100
        };

        await repository.Update(updated);

        var reloaded = await repository.GetById(id);

        Assert.NotNull(reloaded);
        Assert.Equal(updated.CurrentTick, reloaded!.CurrentTick);
        Assert.Equal(updated.CurrentPhase, reloaded.CurrentPhase);
        Assert.Equal(updated.CurrentHash, reloaded.CurrentHash);
        Assert.Equal(updated.UpdatedAt, reloaded.UpdatedAt);
    }
}
