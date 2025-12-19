using System;
using Plate.TimeDete.Time.Primitives;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Events.Materialization.Models;
using SimWorld.Infrastructure.Materialization;
using SimWorld.Storage.ArangoDB;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Integration.Materialization;

[Trait("Category", "Integration")]
public sealed class CheckpointManagerTests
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

    private static void EnsureCheckpointCollection(ArangoDbContext context)
    {
        using var db = context.CreateDatabase();
        try
        {
            db.CreateCollection("projection_checkpoints");
        }
        catch (ArangoServerException ex)
        {
            if (!ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
            {
                throw;
            }
        }
    }

    [Fact]
    public async Task GetCheckpointAsync_returns_null_when_missing_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        EnsureCheckpointCollection(context);

        var manager = new CheckpointManager(context);

        var checkpoint = await manager.GetCheckpointAsync("TestProjector", "world_missing");

        Assert.Null(checkpoint);
    }

    [Fact]
    public async Task Upsert_and_Get_round_trip_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        EnsureCheckpointCollection(context);

        var manager = new CheckpointManager(context);
        var now = DateTimeOffset.UtcNow;

        var checkpoint = new ProjectionCheckpoint
        {
            ProjectorId = "TestProjector",
            WorldId = "world_roundtrip",
            LastProcessedTick = CanonicalTick.FromLong(123),
            LastProcessedEventHash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef", // pragma: allowlist secret
            UpdatedAt = now
        };

        await manager.UpsertCheckpointAsync(checkpoint);

        var loaded = await manager.GetCheckpointAsync("TestProjector", "world_roundtrip");

        Assert.NotNull(loaded);
        Assert.Equal(checkpoint.ProjectorId, loaded!.ProjectorId);
        Assert.Equal(checkpoint.WorldId, loaded.WorldId);
        Assert.Equal(checkpoint.LastProcessedTick, loaded.LastProcessedTick);
        Assert.Equal(checkpoint.LastProcessedEventHash, loaded.LastProcessedEventHash);
    }

    [Fact]
    public async Task Upsert_updates_existing_checkpoint_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        EnsureCheckpointCollection(context);

        var manager = new CheckpointManager(context);

        var initial = new ProjectionCheckpoint
        {
            ProjectorId = "TestProjectorUpdate",
            WorldId = "world_update",
            LastProcessedTick = CanonicalTick.FromLong(10),
            LastProcessedEventHash = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            UpdatedAt = DateTimeOffset.UtcNow.AddMinutes(-5)
        };

        await manager.UpsertCheckpointAsync(initial);

        var updated = new ProjectionCheckpoint
        {
            ProjectorId = initial.ProjectorId,
            WorldId = initial.WorldId,
            LastProcessedTick = CanonicalTick.FromLong(20),
            LastProcessedEventHash = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await manager.UpsertCheckpointAsync(updated);

        var loaded = await manager.GetCheckpointAsync(initial.ProjectorId, initial.WorldId);

        Assert.NotNull(loaded);
        Assert.Equal(updated.LastProcessedTick, loaded!.LastProcessedTick);
        Assert.Equal(updated.LastProcessedEventHash, loaded.LastProcessedEventHash);
    }
}
