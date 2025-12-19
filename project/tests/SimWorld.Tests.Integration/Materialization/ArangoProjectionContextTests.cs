using System;
using Plate.TimeDete.Time.Primitives;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Infrastructure.Materialization;
using SimWorld.Storage.ArangoDB;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Integration.Materialization;

[Trait("Category", "Integration")]
public sealed class ArangoProjectionContextTests
{
    private const string ProjectionCollectionName = "projection_test_docs";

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

    private static void EnsureProjectionCollection(ArangoDbContext context)
    {
        using var db = context.CreateDatabase();
        EnsureCollectionExists(db, ProjectionCollectionName);
    }

    private static void EnsureCollectionExists(IArangoDatabase db, string name)
    {
        try
        {
            db.CreateCollection(name);
        }
        catch (ArangoServerException ex)
        {
            if (!ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase)
                && !ex.Message.Contains("duplicate name", StringComparison.OrdinalIgnoreCase))
            {
                throw;
            }
        }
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
        EnsureProjectionCollection(context);

        var worldId = $"world_projection_{Guid.NewGuid():N}";
        var tick = CanonicalTick.FromLong(42);
        var projectionContext = new ArangoProjectionContext(context, worldId, tick);

        var id = $"proj_{Guid.NewGuid():N}";
        var document = new ProjectionTestDocument
        {
            Key = id,
            Id = id,
            Payload = "initial"
        };

        await projectionContext.UpsertAsync(ProjectionCollectionName, document);

        var loaded = await projectionContext.GetAsync<ProjectionTestDocument>(ProjectionCollectionName, id);

        Assert.NotNull(loaded);
        Assert.Equal(document.Id, loaded!.Id);
        Assert.Equal(document.Payload, loaded.Payload);
        Assert.Equal(worldId, projectionContext.WorldId);
        Assert.Equal(tick, projectionContext.CurrentTick);
    }

    [Fact]
    public async Task Upsert_overwrites_existing_document_with_same_id_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        EnsureProjectionCollection(context);

        var worldId = $"world_projection_{Guid.NewGuid():N}";
        var tick = CanonicalTick.FromLong(100);
        var projectionContext = new ArangoProjectionContext(context, worldId, tick);

        var id = $"proj_overwrite_{Guid.NewGuid():N}";
        var first = new ProjectionTestDocument
        {
            Key = id,
            Id = id,
            Payload = "first"
        };

        await projectionContext.UpsertAsync(ProjectionCollectionName, first);

        var second = new ProjectionTestDocument
        {
            Key = id,
            Id = id,
            Payload = "second"
        };

        await projectionContext.UpsertAsync(ProjectionCollectionName, second);

        var loaded = await projectionContext.GetAsync<ProjectionTestDocument>(ProjectionCollectionName, id);

        Assert.NotNull(loaded);
        Assert.Equal("second", loaded!.Payload);
    }

    [Fact]
    public async Task Delete_removes_document_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        EnsureProjectionCollection(context);

        var worldId = $"world_projection_{Guid.NewGuid():N}";
        var tick = CanonicalTick.FromLong(7);
        var projectionContext = new ArangoProjectionContext(context, worldId, tick);

        var id = $"proj_delete_{Guid.NewGuid():N}";
        var document = new ProjectionTestDocument
        {
            Key = id,
            Id = id,
            Payload = "to_delete"
        };

        await projectionContext.UpsertAsync(ProjectionCollectionName, document);

        var loadedBeforeDelete = await projectionContext.GetAsync<ProjectionTestDocument>(ProjectionCollectionName, id);
        Assert.NotNull(loadedBeforeDelete);

        await projectionContext.DeleteAsync<ProjectionTestDocument>(ProjectionCollectionName, id);

        var loadedAfterDelete = await projectionContext.GetAsync<ProjectionTestDocument>(ProjectionCollectionName, id);
        Assert.Null(loadedAfterDelete);
    }

    [Fact]
    public async Task GetAsync_throws_ArgumentNullException_for_null_arguments_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var projectionContext = new ArangoProjectionContext(context, "world_guard", CanonicalTick.FromLong(0));

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => projectionContext.GetAsync<ProjectionTestDocument>(null!, "id"));

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => projectionContext.GetAsync<ProjectionTestDocument>(ProjectionCollectionName, null!));
    }

    [Fact]
    public async Task UpsertAsync_and_DeleteAsync_throw_ArgumentNullException_for_null_arguments_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var projectionContext = new ArangoProjectionContext(context, "world_guard", CanonicalTick.FromLong(1));

        var doc = new ProjectionTestDocument { Key = "k", Id = "k", Payload = "p" };

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => projectionContext.UpsertAsync<ProjectionTestDocument>(null!, doc));

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => projectionContext.UpsertAsync<ProjectionTestDocument>(ProjectionCollectionName, null!));

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => projectionContext.DeleteAsync<ProjectionTestDocument>(null!, "id"));

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => projectionContext.DeleteAsync<ProjectionTestDocument>(ProjectionCollectionName, null!));
    }

    [Fact]
    public async Task Concurrent_Upserts_and_Gets_are_consistent_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        EnsureProjectionCollection(context);

        var worldId = $"world_projection_concurrent_{Guid.NewGuid():N}";
        var tick = CanonicalTick.FromLong(123);
        var projectionContext = new ArangoProjectionContext(context, worldId, tick);

        const int documentCount = 20;
        var ids = new string[documentCount];
        var upsertTasks = new Task[documentCount];

        for (var i = 0; i < documentCount; i++)
        {
            var id = $"proj_concurrent_{i}_{Guid.NewGuid():N}";
            ids[i] = id;

            var document = new ProjectionTestDocument
            {
                Key = id,
                Id = id,
                Payload = $"payload_{i}"
            };

            upsertTasks[i] = projectionContext.UpsertAsync(ProjectionCollectionName, document);
        }

        await Task.WhenAll(upsertTasks);

        var loadTasks = new Task[documentCount];
        for (var i = 0; i < documentCount; i++)
        {
            var id = ids[i];
            loadTasks[i] = Task.Run(async () =>
            {
                var loaded = await projectionContext.GetAsync<ProjectionTestDocument>(ProjectionCollectionName, id);
                Assert.NotNull(loaded);
                Assert.Equal(id, loaded!.Id);
            });
        }

        await Task.WhenAll(loadTasks);
    }

    [CollectionProperty(CollectionName = ProjectionCollectionName)]
    private sealed class ProjectionTestDocument
    {
        [DocumentProperty(Identifier = IdentifierType.Key)]
        public string Key { get; set; } = string.Empty;

        public string Id { get; set; } = string.Empty;

        public string Payload { get; set; } = string.Empty;
    }
}
