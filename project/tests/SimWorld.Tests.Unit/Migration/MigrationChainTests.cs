using System;
using System.Text.Json;
using SimWorld.Core.Events.Migration;
using SimWorld.Core.Events.Versioning;
using SimWorld.EventSourcing.Migration;
using Xunit;

namespace SimWorld.Tests.Unit.Migration;

public sealed class MigrationChainTests
{
    [Fact]
    public void Register_AddsMigratorToChain()
    {
        var chain = new MigrationChain();
        var migrator = new TestMigrator("EventA", 1, 2);

        chain.Register(migrator);

        Assert.Equal(1, chain.Count);
    }

    [Fact]
    public void Register_ThrowsWhenDuplicateMigrator()
    {
        var chain = new MigrationChain();
        var migrator = new TestMigrator("EventA", 1, 2);

        chain.Register(migrator);

        Assert.Throws<InvalidOperationException>(() => chain.Register(migrator));
    }

    [Fact]
    public void MigrateToLatest_ReturnsOriginalWhenAlreadyLatest()
    {
        var chain = new MigrationChain();
        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("EventA", 1));

        var payload = JsonDocument.Parse("{\"value\": 42}");

        var result = chain.MigrateToLatest("EventA", 1, payload, registry);

        Assert.Same(payload, result);
    }

    [Fact]
    public void MigrateToLatest_PerformsSingleStepMigration()
    {
        var chain = new MigrationChain();
        var migrator = new TestMigrator("EventA", 1, 2);
        chain.Register(migrator);

        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("EventA", 1));
        registry.Register(CreateSchema("EventA", 2));

        var payload = JsonDocument.Parse("{\"old\": \"value\"}");

        var result = chain.MigrateToLatest("EventA", 1, payload, registry);

        Assert.NotSame(payload, result);
        Assert.True(migrator.WasCalled);
    }

    [Fact]
    public void MigrateToLatest_PerformsMultiStepMigration()
    {
        var chain = new MigrationChain();
        var migrator1To2 = new TestMigrator("EventA", 1, 2);
        var migrator2To3 = new TestMigrator("EventA", 2, 3);
        chain.Register(migrator1To2);
        chain.Register(migrator2To3);

        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("EventA", 1));
        registry.Register(CreateSchema("EventA", 2));
        registry.Register(CreateSchema("EventA", 3));

        var payload = JsonDocument.Parse("{\"v1\": \"data\"}");

        var result = chain.MigrateToLatest("EventA", 1, payload, registry);

        Assert.True(migrator1To2.WasCalled);
        Assert.True(migrator2To3.WasCalled);
    }

    [Fact]
    public void MigrateToLatest_ThrowsWhenMigratorMissing()
    {
        var chain = new MigrationChain();
        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("EventA", 1));
        registry.Register(CreateSchema("EventA", 2)); // No migrator from 1 to 2

        var payload = JsonDocument.Parse("{\"value\": 42}");

        var ex = Assert.Throws<MigrationException>(
            () => chain.MigrateToLatest("EventA", 1, payload, registry));

        Assert.Equal("EventA", ex.EventType);
        Assert.Equal(1, ex.FromVersion);
        Assert.Equal(2, ex.ToVersion);
    }

    [Fact]
    public void MigrateToLatest_ReturnsOriginalWhenNoSchemaRegistered()
    {
        var chain = new MigrationChain();
        var registry = new EventSchemaRegistry();

        var payload = JsonDocument.Parse("{\"value\": 42}");

        var result = chain.MigrateToLatest("UnknownEvent", 1, payload, registry);

        Assert.Same(payload, result);
    }

    private static EventSchemaInfo CreateSchema(string eventType, int version)
    {
        return new EventSchemaInfo
        {
            EventType = eventType,
            Version = version,
            SemanticVersion = $"{version}.0.0",
            PayloadType = typeof(string),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.NonBreaking
        };
    }

    private sealed class TestMigrator : IEventMigrator
    {
        public TestMigrator(string eventType, int fromVersion, int toVersion)
        {
            EventType = eventType;
            FromVersion = fromVersion;
            ToVersion = toVersion;
        }

        public string EventType { get; }
        public int FromVersion { get; }
        public int ToVersion { get; }
        public bool WasCalled { get; private set; }

        public JsonDocument Migrate(JsonDocument oldPayload)
        {
            WasCalled = true;
            // Simple transformation: add a "migrated" field
            var migrated = new { migrated = true, original = oldPayload.RootElement };
            return JsonDocument.Parse(JsonSerializer.Serialize(migrated));
        }
    }
}
