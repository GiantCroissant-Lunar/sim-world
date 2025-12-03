using System;
using System.Collections.Generic;
using SimWorld.Core.Events.Versioning;
using SimWorld.EventSourcing.Migration;
using Xunit;

namespace SimWorld.Tests.Unit.Migration;

public sealed class WorldCompatibilityCheckerTests
{
    [Fact]
    public void CheckCompatibility_FullyCompatible_WhenAllVersionsMatch()
    {
        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("Speciation", 1));
        registry.Register(CreateSchema("Extinction", 1));

        var checker = new WorldCompatibilityChecker(registry, currentVersion: "1.0.0");

        var metadata = CreateMetadata(
            eventVersions: new Dictionary<string, int>
            {
                ["Speciation"] = 1,
                ["Extinction"] = 1
            });

        var result = checker.CheckCompatibility(metadata);

        Assert.Equal(Compatibility.FullyCompatible, result.Compatibility);
        Assert.True(result.CanLoad);
        Assert.False(result.NeedsMigration);
    }

    [Fact]
    public void CheckCompatibility_MigrationRequired_WhenEventVersionsBehind()
    {
        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("Speciation", 1));
        registry.Register(CreateSchema("Speciation", 2, SchemaChangeSeverity.MigrationRecommended));

        var checker = new WorldCompatibilityChecker(registry, currentVersion: "2.0.0");

        var metadata = CreateMetadata(
            eventVersions: new Dictionary<string, int>
            {
                ["Speciation"] = 1
            });

        var result = checker.CheckCompatibility(metadata);

        Assert.Equal(Compatibility.MigrationRequired, result.Compatibility);
        Assert.True(result.CanLoad);
        Assert.True(result.NeedsMigration);
    }

    [Fact]
    public void GetDetailedReport_ReturnsEventTypeDetails()
    {
        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("Speciation", 1));
        registry.Register(CreateSchema("Speciation", 2, SchemaChangeSeverity.MigrationRequired));
        registry.Register(CreateSchema("Extinction", 1));
        registry.Register(CreateSchema("Extinction", 2, SchemaChangeSeverity.NonBreaking));

        var checker = new WorldCompatibilityChecker(registry, currentVersion: "2.0.0");

        var metadata = CreateMetadata(
            eventVersions: new Dictionary<string, int>
            {
                ["Speciation"] = 1,
                ["Extinction"] = 1
            });

        var report = checker.GetDetailedReport(metadata);

        Assert.Equal(2, report.EventTypes.Count);

        var speciationInfo = report.EventTypes.First(e => e.EventType == "Speciation");
        Assert.Equal(1, speciationInfo.CurrentVersion);
        Assert.Equal(2, speciationInfo.LatestVersion);
        Assert.True(speciationInfo.RequiresMigration);
        Assert.Equal(SchemaChangeSeverity.MigrationRequired, speciationInfo.Severity);
        Assert.Equal(1, speciationInfo.MigrationSteps);

        var extinctionInfo = report.EventTypes.First(e => e.EventType == "Extinction");
        Assert.True(extinctionInfo.RequiresMigration);
        Assert.Equal(SchemaChangeSeverity.NonBreaking, extinctionInfo.Severity);
    }

    [Fact]
    public void GetDetailedReport_ReturnsEntityCollectionDetails()
    {
        var registry = new EventSchemaRegistry();
        // Use entity schema (collection name as event type)
        registry.Register(CreateSchema("species", 1));
        registry.Register(CreateSchema("species", 2, SchemaChangeSeverity.MigrationRecommended));

        var checker = new WorldCompatibilityChecker(registry, currentVersion: "2.0.0");

        var metadata = CreateMetadata(
            entityVersions: new Dictionary<string, int>
            {
                ["species"] = 1
            });

        var report = checker.GetDetailedReport(metadata);

        Assert.Single(report.EntityCollections);

        var speciesInfo = report.EntityCollections[0];
        Assert.Equal("species", speciesInfo.CollectionName);
        Assert.Equal(1, speciesInfo.CurrentVersion);
        Assert.Equal(2, speciesInfo.LatestVersion);
        Assert.True(speciesInfo.RequiresMigration);
    }

    [Fact]
    public void CheckCompatibility_CompatibleWhenNoSchemaRegistered()
    {
        var registry = new EventSchemaRegistry();
        // No schemas registered

        var checker = new WorldCompatibilityChecker(registry, currentVersion: "1.0.0");

        var metadata = CreateMetadata(
            eventVersions: new Dictionary<string, int>
            {
                ["CustomEvent"] = 5
            });

        var result = checker.CheckCompatibility(metadata);

        // Unknown event types are assumed compatible
        Assert.Equal(Compatibility.FullyCompatible, result.Compatibility);
    }

    [Fact]
    public void GetDetailedReport_CountsMigrationNeeds()
    {
        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("Event1", 1));
        registry.Register(CreateSchema("Event1", 2, SchemaChangeSeverity.MigrationRequired));
        registry.Register(CreateSchema("Event2", 1));
        registry.Register(CreateSchema("Event2", 2, SchemaChangeSeverity.MigrationRequired));
        registry.Register(CreateSchema("Event3", 1)); // Only v1, no migration needed

        var checker = new WorldCompatibilityChecker(registry, currentVersion: "2.0.0");

        var metadata = CreateMetadata(
            eventVersions: new Dictionary<string, int>
            {
                ["Event1"] = 1,
                ["Event2"] = 1,
                ["Event3"] = 1
            });

        var report = checker.GetDetailedReport(metadata);

        Assert.Equal(2, report.EventTypesRequiringMigration);
        Assert.Equal(0, report.EntityCollectionsRequiringMigration);
    }

    [Fact]
    public void GetDetailedReport_TracksHighestSeverityInChain()
    {
        var registry = new EventSchemaRegistry();
        registry.Register(CreateSchema("Event1", 1));
        registry.Register(CreateSchema("Event1", 2, SchemaChangeSeverity.NonBreaking));
        registry.Register(CreateSchema("Event1", 3, SchemaChangeSeverity.MigrationRequired));
        registry.Register(CreateSchema("Event1", 4, SchemaChangeSeverity.NonBreaking));

        var checker = new WorldCompatibilityChecker(registry, currentVersion: "4.0.0");

        var metadata = CreateMetadata(
            eventVersions: new Dictionary<string, int>
            {
                ["Event1"] = 1
            });

        var report = checker.GetDetailedReport(metadata);

        var eventInfo = report.EventTypes.First();
        // Should be the highest severity across all versions between 1 and 4
        Assert.Equal(SchemaChangeSeverity.MigrationRequired, eventInfo.Severity);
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

    private static WorldMetadata CreateMetadata(
        Dictionary<string, int>? eventVersions = null,
        Dictionary<string, int>? entityVersions = null)
    {
        return new WorldMetadata
        {
            WorldId = "test_world",
            CreatedWithVersion = "1.0.0",
            EventSchemaVersions = eventVersions ?? new Dictionary<string, int>(),
            EntitySchemaVersions = entityVersions ?? new Dictionary<string, int>(),
            MigrationHistory = new List<MigrationRecord>()
        };
    }
}
