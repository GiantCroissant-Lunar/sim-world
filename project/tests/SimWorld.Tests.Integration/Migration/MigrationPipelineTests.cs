using System.Text.Json;
using SimWorld.Core.Events.Migration;
using SimWorld.Core.Events.Versioning;
using SimWorld.EventSourcing.Migration;
using SimWorld.EventSourcing.Migration.Migrators;
using Xunit;

namespace SimWorld.Tests.Integration.Migration;

/// <summary>
/// Integration tests for RFC-011 migration pipeline.
/// Tests end-to-end migration scenarios including round-trip validation.
/// </summary>
public sealed class MigrationPipelineTests
{
    [Fact]
    public void FullPipeline_MigratesEventFromV1ToV2()
    {
        // Arrange - Set up registry with v1 and v2 schemas
        var registry = new EventSchemaRegistry();
        registry.Register(new EventSchemaInfo
        {
            EventType = "Speciation",
            Version = 1,
            SemanticVersion = "1.0.0",
            PayloadType = typeof(JsonDocument),
            ReleasedAt = DateTimeOffset.Parse("2024-01-01"),
            Severity = SchemaChangeSeverity.NonBreaking
        });
        registry.Register(new EventSchemaInfo
        {
            EventType = "Speciation",
            Version = 2,
            SemanticVersion = "2.0.0",
            PayloadType = typeof(JsonDocument),
            ReleasedAt = DateTimeOffset.Parse("2024-06-01"),
            Severity = SchemaChangeSeverity.MigrationRequired
        });

        // Set up migration chain
        var chain = new MigrationChain();
        chain.Register(new ExampleSpeciationV1ToV2Migrator());

        // Create v1 payload
        var v1Payload = new
        {
            parentSpeciesId = "sp_001",
            childSpeciesId = "sp_002",
            mechanism = "allopatric",
            mutationSummary = "Wing color mutation",
            changedGenes = new[] { "wingColorGene" },
            oldValues = new { wingColorGene = "brown" },
            newValues = new { wingColorGene = "blue" },
            environmentalPressure = "predator_evasion"
        };
        using var v1Doc = JsonDocument.Parse(JsonSerializer.Serialize(v1Payload));

        // Act - Migrate to latest
        using var migratedDoc = chain.MigrateToLatest("Speciation", 1, v1Doc, registry);

        // Assert - Verify migration succeeded
        var root = migratedDoc.RootElement;

        // Check flat fields preserved
        Assert.Equal("sp_001", root.GetProperty("parentSpeciesId").GetString());
        Assert.Equal("sp_002", root.GetProperty("childSpeciesId").GetString());
        Assert.Equal("allopatric", root.GetProperty("mechanism").GetString());
        Assert.Equal("predator_evasion", root.GetProperty("environmentalPressure").GetString());

        // Check genomeDiff nested structure
        Assert.True(root.TryGetProperty("genomeDiff", out var genomeDiff));
        Assert.True(genomeDiff.TryGetProperty("changedGenes", out var genes));
        Assert.Equal(JsonValueKind.Array, genes.ValueKind);
        Assert.Equal(1, genes.GetArrayLength());

        // Verify gene values migrated
        var oldVals = genomeDiff.GetProperty("oldValues");
        var newVals = genomeDiff.GetProperty("newValues");
        Assert.Equal("brown", oldVals.GetProperty("wingColorGene").GetString());
        Assert.Equal("blue", newVals.GetProperty("wingColorGene").GetString());
    }

    [Fact]
    public void CompatibilityChecker_IdentifiesOutdatedWorld()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        registry.Register(new EventSchemaInfo
        {
            EventType = "Speciation",
            Version = 1,
            SemanticVersion = "1.0.0",
            PayloadType = typeof(JsonDocument),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.NonBreaking
        });
        registry.Register(new EventSchemaInfo
        {
            EventType = "Speciation",
            Version = 2,
            SemanticVersion = "2.0.0",
            PayloadType = typeof(JsonDocument),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.MigrationRequired
        });

        var checker = new WorldCompatibilityChecker(registry, currentVersion: "2.0.0");

        var metadata = new WorldMetadata
        {
            WorldId = "test_world",
            CreatedWithVersion = "1.0.0",
            EventSchemaVersions = new Dictionary<string, int>
            {
                ["Speciation"] = 1 // Outdated
            },
            EntitySchemaVersions = new Dictionary<string, int>(),
            MigrationHistory = new List<MigrationRecord>()
        };

        // Act
        var result = checker.CheckCompatibility(metadata);

        // Assert
        Assert.Equal(Compatibility.MigrationRequired, result.Compatibility);
        Assert.Contains("migration", result.Summary, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CompatibilityChecker_ReportsFullyCompatible_WhenUpToDate()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        registry.Register(new EventSchemaInfo
        {
            EventType = "Speciation",
            Version = 2,
            SemanticVersion = "2.0.0",
            PayloadType = typeof(JsonDocument),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.NonBreaking
        });

        var checker = new WorldCompatibilityChecker(registry, currentVersion: "2.0.0");

        var metadata = new WorldMetadata
        {
            WorldId = "test_world",
            CreatedWithVersion = "2.0.0",
            EventSchemaVersions = new Dictionary<string, int>
            {
                ["Speciation"] = 2 // Up to date
            },
            EntitySchemaVersions = new Dictionary<string, int>(),
            MigrationHistory = new List<MigrationRecord>()
        };

        // Act
        var result = checker.CheckCompatibility(metadata);

        // Assert
        Assert.Equal(Compatibility.FullyCompatible, result.Compatibility);
    }

    [Fact]
    public void EventVersionProvider_ReturnsLatestVersion()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        registry.Register(new EventSchemaInfo
        {
            EventType = "Genesis",
            Version = 1,
            SemanticVersion = "1.0.0",
            PayloadType = typeof(JsonDocument),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.NonBreaking
        });
        registry.Register(new EventSchemaInfo
        {
            EventType = "Speciation",
            Version = 1,
            SemanticVersion = "1.0.0",
            PayloadType = typeof(JsonDocument),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.NonBreaking
        });
        registry.Register(new EventSchemaInfo
        {
            EventType = "Speciation",
            Version = 2,
            SemanticVersion = "2.0.0",
            PayloadType = typeof(JsonDocument),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.MigrationRequired
        });

        var provider = new EventVersionProvider(registry, "2.0.0");

        // Act & Assert
        Assert.Equal(1, provider.GetCurrentVersion("Genesis"));
        Assert.Equal(2, provider.GetCurrentVersion("Speciation"));
        Assert.Equal(1, provider.GetCurrentVersion("UnknownEvent")); // Default
        Assert.Equal("2.0.0", provider.ApplicationVersion);
    }

    [Fact]
    public async Task SchemaRegistryLoader_LoadsFromDirectory()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var loader = new SchemaRegistryLoader(registry);

        // Use the actual schemas directory in the project
        var schemasDir = FindSchemasDirectory();
        if (schemasDir is null)
        {
            // Skip if schemas directory not found (CI environment)
            return;
        }

        var eventsDir = Path.Combine(schemasDir, "events");

        // Act
        var count = await loader.LoadFromDirectoryAsync(eventsDir);

        // Assert
        Assert.True(count > 0, "Should load at least one schema");
        Assert.True(registry.GetLatestVersion("Speciation") > 0, "Should have Speciation schemas");
    }

    [Fact]
    public void MigrationChain_ThrowsWhenMigratorMissing()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        registry.Register(new EventSchemaInfo
        {
            EventType = "TestEvent",
            Version = 1,
            SemanticVersion = "1.0.0",
            PayloadType = typeof(JsonDocument),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.NonBreaking
        });
        registry.Register(new EventSchemaInfo
        {
            EventType = "TestEvent",
            Version = 2,
            SemanticVersion = "2.0.0",
            PayloadType = typeof(JsonDocument),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.MigrationRequired
        });

        var chain = new MigrationChain(); // No migrators registered

        using var payload = JsonDocument.Parse("{}");

        // Act & Assert
        var ex = Assert.Throws<MigrationException>(() =>
            chain.MigrateToLatest("TestEvent", 1, payload, registry));

        Assert.Equal("TestEvent", ex.EventType);
        Assert.Equal(1, ex.FromVersion);
        Assert.Equal(2, ex.ToVersion);
    }

    private static string? FindSchemasDirectory()
    {
        // Walk up from current directory to find project/schemas
        var dir = Directory.GetCurrentDirectory();
        for (int i = 0; i < 10; i++)
        {
            var schemasPath = Path.Combine(dir, "project", "schemas");
            if (Directory.Exists(schemasPath))
            {
                return schemasPath;
            }

            schemasPath = Path.Combine(dir, "schemas");
            if (Directory.Exists(schemasPath))
            {
                return schemasPath;
            }

            var parent = Directory.GetParent(dir);
            if (parent is null) break;
            dir = parent.FullName;
        }

        return null;
    }
}
