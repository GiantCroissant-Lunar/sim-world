using System;
using SimWorld.Core.Events.Versioning;
using Xunit;

namespace SimWorld.Tests.Unit.Versioning;

public sealed class EventSchemaRegistryTests
{
    [Fact]
    public void Register_AddsSchemaToRegistry()
    {
        var registry = new EventSchemaRegistry();
        var schema = new EventSchemaInfo
        {
            EventType = "TestEvent",
            Version = 1,
            SemanticVersion = "1.0.0",
            PayloadType = typeof(string),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.NonBreaking
        };

        registry.Register(schema);

        var retrieved = registry.GetSchema("TestEvent", 1);
        Assert.NotNull(retrieved);
        Assert.Equal("TestEvent", retrieved.EventType);
        Assert.Equal(1, retrieved.Version);
    }

    [Fact]
    public void Register_ThrowsWhenDuplicateSchema()
    {
        var registry = new EventSchemaRegistry();
        var schema = new EventSchemaInfo
        {
            EventType = "TestEvent",
            Version = 1,
            SemanticVersion = "1.0.0",
            PayloadType = typeof(string),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.NonBreaking
        };

        registry.Register(schema);

        Assert.Throws<InvalidOperationException>(() => registry.Register(schema));
    }

    [Fact]
    public void GetLatestVersion_ReturnsHighestVersion()
    {
        var registry = new EventSchemaRegistry();

        registry.Register(CreateSchema("TestEvent", 1));
        registry.Register(CreateSchema("TestEvent", 2));
        registry.Register(CreateSchema("TestEvent", 3));

        Assert.Equal(3, registry.GetLatestVersion("TestEvent"));
    }

    [Fact]
    public void GetLatestVersion_ReturnsZeroWhenNoSchemasRegistered()
    {
        var registry = new EventSchemaRegistry();

        Assert.Equal(0, registry.GetLatestVersion("NonExistentEvent"));
    }

    [Fact]
    public void GetAllVersions_ReturnsOrderedVersions()
    {
        var registry = new EventSchemaRegistry();

        registry.Register(CreateSchema("TestEvent", 3));
        registry.Register(CreateSchema("TestEvent", 1));
        registry.Register(CreateSchema("TestEvent", 2));

        var versions = registry.GetAllVersions("TestEvent");

        Assert.Equal(3, versions.Count);
        Assert.Equal(1, versions[0].Version);
        Assert.Equal(2, versions[1].Version);
        Assert.Equal(3, versions[2].Version);
    }

    [Fact]
    public void GetEventTypes_ReturnsDistinctTypes()
    {
        var registry = new EventSchemaRegistry();

        registry.Register(CreateSchema("EventA", 1));
        registry.Register(CreateSchema("EventA", 2));
        registry.Register(CreateSchema("EventB", 1));

        var types = registry.GetEventTypes();

        Assert.Equal(2, types.Count);
        Assert.Contains("EventA", types);
        Assert.Contains("EventB", types);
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
}
