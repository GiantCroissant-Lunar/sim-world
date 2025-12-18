using SimWorld.Events.Versioning;
using SimWorld.EventSourcing.Migration;
using Xunit;

namespace SimWorld.Tests.Unit.Cli;

/// <summary>
/// Tests for SchemaLoadingHostedService.
/// </summary>
public sealed class SchemaLoadingHostedServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _eventsDir;
    private readonly string _entitiesDir;

    public SchemaLoadingHostedServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"schema-hosted-tests-{Guid.NewGuid():N}");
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
    public async Task StartAsync_loads_event_schemas()
    {
        // Arrange
        CreateSchemaFile(_eventsDir, "test-event.v1.schema.json", @"{
            ""type"": ""object"",
            ""$simworld"": { ""version"": 1 }
        }");

        var registry = new EventSchemaRegistry();
        var loader = new SchemaRegistryLoader(registry);
        var config = new TestSchemaDirectoryConfiguration
        {
            EventsSchemaDirectory = _eventsDir,
            EntitiesSchemaDirectory = null
        };

        var service = new SchemaLoadingHostedService(registry, loader, config);

        // Act
        await service.StartAsync(CancellationToken.None);

        // Assert
        Assert.Equal(1, registry.GetLatestVersion("TestEvent"));
    }

    [Fact]
    public async Task StartAsync_loads_entity_schemas()
    {
        // Arrange
        CreateSchemaFile(_entitiesDir, "test-entity.v1.schema.json", @"{
            ""type"": ""object"",
            ""$simworld"": { ""version"": 1 }
        }");

        var registry = new EventSchemaRegistry();
        var loader = new SchemaRegistryLoader(registry);
        var config = new TestSchemaDirectoryConfiguration
        {
            EventsSchemaDirectory = string.Empty,
            EntitiesSchemaDirectory = _entitiesDir
        };

        var service = new SchemaLoadingHostedService(registry, loader, config);

        // Act
        await service.StartAsync(CancellationToken.None);

        // Assert
        Assert.Equal(1, registry.GetLatestEntityVersion("TestEntity"));
    }

    [Fact]
    public async Task StartAsync_loads_both_event_and_entity_schemas()
    {
        // Arrange
        CreateSchemaFile(_eventsDir, "genesis.v1.schema.json", @"{
            ""type"": ""object"",
            ""$simworld"": { ""version"": 1 }
        }");
        CreateSchemaFile(_entitiesDir, "species.v1.schema.json", @"{
            ""type"": ""object"",
            ""$simworld"": { ""version"": 1 }
        }");

        var registry = new EventSchemaRegistry();
        var loader = new SchemaRegistryLoader(registry);
        var config = new TestSchemaDirectoryConfiguration
        {
            EventsSchemaDirectory = _eventsDir,
            EntitiesSchemaDirectory = _entitiesDir
        };

        var service = new SchemaLoadingHostedService(registry, loader, config);

        // Act
        await service.StartAsync(CancellationToken.None);

        // Assert
        Assert.Equal(1, registry.GetLatestVersion("Genesis"));
        Assert.Equal(1, registry.GetLatestEntityVersion("Species"));
    }

    [Fact]
    public async Task StartAsync_handles_empty_directories()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var loader = new SchemaRegistryLoader(registry);
        var config = new TestSchemaDirectoryConfiguration
        {
            EventsSchemaDirectory = _eventsDir,
            EntitiesSchemaDirectory = _entitiesDir
        };

        var service = new SchemaLoadingHostedService(registry, loader, config);

        // Act - should not throw
        await service.StartAsync(CancellationToken.None);

        // Assert
        Assert.Empty(registry.GetEventTypes());
    }

    [Fact]
    public async Task StartAsync_handles_null_directories()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var loader = new SchemaRegistryLoader(registry);
        var config = new TestSchemaDirectoryConfiguration
        {
            EventsSchemaDirectory = string.Empty,
            EntitiesSchemaDirectory = null
        };

        var service = new SchemaLoadingHostedService(registry, loader, config);

        // Act - should not throw
        await service.StartAsync(CancellationToken.None);

        // Assert
        Assert.Empty(registry.GetEventTypes());
    }

    [Fact]
    public async Task StartAsync_respects_cancellation()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var loader = new SchemaRegistryLoader(registry);
        var config = new TestSchemaDirectoryConfiguration
        {
            EventsSchemaDirectory = _eventsDir,
            EntitiesSchemaDirectory = _entitiesDir
        };

        var service = new SchemaLoadingHostedService(registry, loader, config);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act & Assert - may throw or return early, but should not hang
        try
        {
            await service.StartAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            // Expected
        }
    }

    [Fact]
    public async Task StopAsync_completes_successfully()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var loader = new SchemaRegistryLoader(registry);
        var config = new TestSchemaDirectoryConfiguration
        {
            EventsSchemaDirectory = _eventsDir,
            EntitiesSchemaDirectory = _entitiesDir
        };

        var service = new SchemaLoadingHostedService(registry, loader, config);

        // Act
        await service.StopAsync(CancellationToken.None);

        // Assert - no exception thrown
    }

    private static void CreateSchemaFile(string directory, string fileName, string content)
    {
        File.WriteAllText(Path.Combine(directory, fileName), content);
    }

    private sealed class TestSchemaDirectoryConfiguration : ISchemaDirectoryConfiguration
    {
        public string EventsSchemaDirectory { get; init; } = string.Empty;
        public string? EntitiesSchemaDirectory { get; init; }
    }
}
