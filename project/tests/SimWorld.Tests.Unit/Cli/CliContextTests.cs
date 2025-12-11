using SimWorld.Console.Command.Infrastructure;
using SimWorld.Events.Versioning;
using Xunit;

namespace SimWorld.Tests.Unit.Cli;

/// <summary>
/// Tests for CLI infrastructure components.
/// </summary>
public sealed class CliContextTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _eventsDir;
    private readonly string _entitiesDir;

    public CliContextTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"simworld-cli-tests-{Guid.NewGuid():N}");
        _eventsDir = Path.Combine(_tempDir, "events");
        _entitiesDir = Path.Combine(_tempDir, "entities");
        Directory.CreateDirectory(_eventsDir);
        Directory.CreateDirectory(_entitiesDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public void Constructor_creates_registry_and_loader()
    {
        using var context = new CliContext();

        Assert.NotNull(context.Registry);
        Assert.NotNull(context.Loader);
        Assert.NotNull(context.MigrationChain);
    }

    [Fact]
    public void EnsureSchemasLoaded_loads_event_schemas()
    {
        // Arrange - create a test schema file
        CreateSchemaFile(_eventsDir, "test-event.v1.schema.json", @"{
            ""$schema"": ""http://json-schema.org/draft-07/schema#"",
            ""type"": ""object"",
            ""$simworld"": {
                ""version"": 1,
                ""semanticVersion"": ""1.0.0"",
                ""severity"": ""nonbreaking""
            },
            ""properties"": {
                ""id"": { ""type"": ""string"" }
            }
        }");

        using var context = new CliContext();

        // Act
        context.EnsureSchemasLoaded(_tempDir);

        // Assert
        var schema = context.Registry.GetSchema("TestEvent", 1);
        Assert.NotNull(schema);
        Assert.Equal("TestEvent", schema.EventType);
        Assert.Equal(1, schema.Version);
    }

    [Fact]
    public void EnsureSchemasLoaded_loads_entity_schemas()
    {
        // Arrange
        CreateSchemaFile(_entitiesDir, "test-entity.v1.schema.json", @"{
            ""$schema"": ""http://json-schema.org/draft-07/schema#"",
            ""type"": ""object"",
            ""$simworld"": {
                ""version"": 1
            }
        }");

        using var context = new CliContext();

        // Act
        context.EnsureSchemasLoaded(_tempDir);

        // Assert
        var schema = context.Registry.GetEntitySchema("TestEntity", 1);
        Assert.NotNull(schema);
    }

    [Fact]
    public void EnsureSchemasLoaded_only_loads_once()
    {
        // Arrange
        CreateSchemaFile(_eventsDir, "event-a.v1.schema.json", @"{
            ""type"": ""object"",
            ""$simworld"": { ""version"": 1 }
        }");

        using var context = new CliContext();
        context.EnsureSchemasLoaded(_tempDir);

        // Add another schema after first load
        CreateSchemaFile(_eventsDir, "event-b.v1.schema.json", @"{
            ""type"": ""object"",
            ""$simworld"": { ""version"": 1 }
        }");

        // Act - second load should be no-op
        context.EnsureSchemasLoaded(_tempDir);

        // Assert - event-b should not be loaded
        var schemaB = context.Registry.GetSchema("EventB", 1);
        Assert.Null(schemaB);
    }

    [Fact]
    public void EnsureSchemasLoaded_handles_missing_directories()
    {
        using var context = new CliContext();
        var nonExistentDir = Path.Combine(_tempDir, "nonexistent");

        // Act - should not throw
        context.EnsureSchemasLoaded(nonExistentDir);

        // Assert - no schemas loaded
        Assert.Empty(context.Registry.GetEventTypes());
    }

    [Fact]
    public void CreateVersionProvider_returns_provider_with_registry()
    {
        // Arrange
        CreateSchemaFile(_eventsDir, "genesis.v1.schema.json", @"{
            ""type"": ""object"",
            ""$simworld"": { ""version"": 1 }
        }");

        using var context = new CliContext();
        context.EnsureSchemasLoaded(_tempDir);

        // Act
        var provider = context.CreateVersionProvider("1.0.0");

        // Assert
        Assert.NotNull(provider);
        Assert.Equal("1.0.0", provider.ApplicationVersion);
        Assert.Equal(1, provider.GetCurrentVersion("Genesis"));
    }

    [Fact]
    public void CreateCompatibilityChecker_returns_checker_with_registry()
    {
        // Arrange
        CreateSchemaFile(_eventsDir, "speciation.v1.schema.json", @"{
            ""type"": ""object"",
            ""$simworld"": { ""version"": 1 }
        }");

        using var context = new CliContext();
        context.EnsureSchemasLoaded(_tempDir);

        // Act
        var checker = context.CreateCompatibilityChecker("2.0.0");

        // Assert
        Assert.NotNull(checker);
    }

    [Fact]
    public void Registry_handles_multiple_versions()
    {
        // Arrange
        CreateSchemaFile(_eventsDir, "evolution.v1.schema.json", @"{
            ""type"": ""object"",
            ""$simworld"": { ""version"": 1, ""severity"": ""nonbreaking"" }
        }");
        CreateSchemaFile(_eventsDir, "evolution.v2.schema.json", @"{
            ""type"": ""object"",
            ""$simworld"": { ""version"": 2, ""severity"": ""migrationrequired"" }
        }");

        using var context = new CliContext();
        context.EnsureSchemasLoaded(_tempDir);

        // Assert
        Assert.Equal(2, context.Registry.GetLatestVersion("Evolution"));

        var v1 = context.Registry.GetSchema("Evolution", 1);
        var v2 = context.Registry.GetSchema("Evolution", 2);

        Assert.NotNull(v1);
        Assert.NotNull(v2);
        Assert.Equal(SchemaChangeSeverity.NonBreaking, v1.Severity);
        Assert.Equal(SchemaChangeSeverity.MigrationRequired, v2.Severity);
    }

    private static void CreateSchemaFile(string directory, string fileName, string content)
    {
        File.WriteAllText(Path.Combine(directory, fileName), content);
    }
}
