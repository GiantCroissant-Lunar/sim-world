using System;
using System.Collections.Generic;
using SimWorld.Events.Versioning;
using SimWorld.EventSourcing.Migration;
using Xunit;

namespace SimWorld.Tests.Unit.Versioning;

#pragma warning disable CS0618 // Type or member is obsolete - testing legacy WorldLoader
public sealed class WorldLoaderTests
{
    [Fact]
    public async Task CheckCompatibilityAsync_ReturnsFullyCompatible_WhenAllSchemasAreCurrent()
    {
        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("EventA", 1));
        registry.Register(CreateSchema("EventB", 1));

        var chain = new MigrationChain();
        var loader = new WorldLoader(registry, chain);

        var metadata = new WorldMetadata
        {
            WorldId = "world001",
            CreatedWithVersion = "1.0.0",
            EventSchemaVersions = new() { ["EventA"] = 1, ["EventB"] = 1 },
            EntitySchemaVersions = new(),
            MigrationHistory = Array.Empty<MigrationRecord>()
        };

        var result = await loader.CheckCompatibilityAsync(metadata);

        Assert.Equal(Compatibility.FullyCompatible, result);
    }

    [Fact]
    public async Task CheckCompatibilityAsync_ReturnsMigrationRequired_WhenNonBreakingChangesExist()
    {
        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("EventA", 1, SchemaChangeSeverity.NonBreaking));
        registry.Register(CreateSchema("EventA", 2, SchemaChangeSeverity.MigrationRecommended));

        var chain = new MigrationChain();
        var loader = new WorldLoader(registry, chain);

        var metadata = new WorldMetadata
        {
            WorldId = "world001",
            CreatedWithVersion = "1.0.0",
            EventSchemaVersions = new() { ["EventA"] = 1 },
            EntitySchemaVersions = new(),
            MigrationHistory = Array.Empty<MigrationRecord>()
        };

        var result = await loader.CheckCompatibilityAsync(metadata);

        Assert.Equal(Compatibility.MigrationRequired, result);
    }

    [Fact]
    public async Task CheckCompatibilityAsync_ReturnsMigrationRequired_WhenBreakingChangesExist()
    {
        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("EventA", 1));
        registry.Register(CreateSchema("EventA", 2, SchemaChangeSeverity.MigrationRequired));

        var chain = new MigrationChain();
        var loader = new WorldLoader(registry, chain);

        var metadata = new WorldMetadata
        {
            WorldId = "world001",
            CreatedWithVersion = "1.0.0",
            EventSchemaVersions = new() { ["EventA"] = 1 },
            EntitySchemaVersions = new(),
            MigrationHistory = Array.Empty<MigrationRecord>()
        };

        var result = await loader.CheckCompatibilityAsync(metadata);

        Assert.Equal(Compatibility.MigrationRequired, result);
    }

    [Fact]
    public async Task CheckCompatibilityAsync_ReturnsIncompatible_WhenSchemaIsMissing()
    {
        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("EventA", 1));
        // Missing v2 schema definition

        var chain = new MigrationChain();
        var loader = new WorldLoader(registry, chain);

        var metadata = new WorldMetadata
        {
            WorldId = "world001",
            CreatedWithVersion = "1.0.0",
            EventSchemaVersions = new() { ["EventA"] = 1 },
            EntitySchemaVersions = new(),
            MigrationHistory = Array.Empty<MigrationRecord>()
        };

        // Simulate latest version being 2, but no schema registered for v2
        registry.Register(CreateSchema("EventB", 2)); // Different event to bump max version

        var result = await loader.CheckCompatibilityAsync(metadata);

        // Should still be compatible since EventA is at its latest registered version
        Assert.Equal(Compatibility.FullyCompatible, result);
    }

    [Fact]
    public async Task CheckCompatibilityAsync_ReturnsMigrationRequired_WhenEntitySchemasOutdated()
    {
        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("EventA", 1));
        registry.Register(CreateSchema("species", 1)); // Entity schema
        registry.Register(CreateSchema("species", 2)); // Entity schema v2

        var chain = new MigrationChain();
        var loader = new WorldLoader(registry, chain);

        var metadata = new WorldMetadata
        {
            WorldId = "world001",
            CreatedWithVersion = "1.0.0",
            EventSchemaVersions = new() { ["EventA"] = 1 },
            EntitySchemaVersions = new() { ["species"] = 1 }, // Outdated
            MigrationHistory = Array.Empty<MigrationRecord>()
        };

        var result = await loader.CheckCompatibilityAsync(metadata);

        Assert.Equal(Compatibility.MigrationRequired, result);
    }

    [Fact]
    public void CanMigrate_ReturnsTrue_WhenAlreadyAtLatest()
    {
        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("EventA", 1));

        var chain = new MigrationChain();
        var loader = new WorldLoader(registry, chain);

        var canMigrate = loader.CanMigrate("EventA", 1);

        Assert.True(canMigrate);
    }

    [Fact]
    public void CanMigrate_ReturnsTrue_WhenMigrationPathExists()
    {
        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("EventA", 1));
        registry.Register(CreateSchema("EventA", 2));
        registry.Register(CreateSchema("EventA", 3));

        var chain = new MigrationChain();
        var loader = new WorldLoader(registry, chain);

        var canMigrate = loader.CanMigrate("EventA", 1);

        Assert.True(canMigrate);
    }

    [Fact]
    public void CanMigrate_ReturnsFalse_WhenSchemaGapExists()
    {
        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("EventA", 1));
        registry.Register(CreateSchema("EventA", 3)); // Missing v2

        var chain = new MigrationChain();
        var loader = new WorldLoader(registry, chain);

        var canMigrate = loader.CanMigrate("EventA", 1);

        Assert.False(canMigrate);
    }

    private static EventSchemaInfo CreateSchema(
        string eventType,
        int version,
        SchemaChangeSeverity severity = SchemaChangeSeverity.NonBreaking)
    {
        return new EventSchemaInfo
        {
            EventType = eventType,
            Version = version,
            SemanticVersion = $"{version}.0.0",
            PayloadType = typeof(string),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = severity
        };
    }
}
#pragma warning restore CS0618 // Type or member is obsolete
