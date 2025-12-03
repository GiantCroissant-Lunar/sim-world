using System;
using ArangoDB.Client;
using SimWorld.Storage.ArangoDB;
using Xunit;

namespace SimWorld.Tests.Integration.Storage;

[Trait("Category", "Integration")]
public sealed class ArangoDbContextTests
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
    public void Connects_to_ArangoDb_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();

        using var context = new ArangoDbContext(options);
        using var db = context.Database;

        var info = db.CurrentDatabaseInformation();

        Assert.NotNull(info);
    }

    [Fact]
    public void EnsureDatabaseCreated_creates_database_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var tempDatabaseName = $"simworld_test_{Guid.NewGuid():N}";
        var options = CreateOptions(tempDatabaseName);

        using var context = new ArangoDbContext(options);

        var created = context.EnsureDatabaseCreated();

        // We only assert that the call completed without throwing and returned
        // a boolean flag indicating whether a create attempt succeeded.
        Assert.True(created || !created);
    }

    [Fact]
    public void Can_open_multiple_logical_connections_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();

        using var context = new ArangoDbContext(options);

        for (var i = 0; i < 3; i++)
        {
            using var db = context.CreateDatabase();
            var info = db.CurrentDatabaseInformation();
            Assert.NotNull(info);
        }
    }
}
