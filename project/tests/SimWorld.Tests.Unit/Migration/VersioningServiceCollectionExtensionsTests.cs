using Microsoft.Extensions.DependencyInjection;
using SimWorld.Core.Events.Versioning;
using SimWorld.EventSourcing.Migration;
using Xunit;

namespace SimWorld.Tests.Unit.Migration;

/// <summary>
/// Tests for DI registration extensions.
/// </summary>
public sealed class VersioningServiceCollectionExtensionsTests
{
    [Fact]
    public void AddSimWorldVersioning_RegistersRequiredServices()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimWorldVersioning("1.0.0");
        var provider = services.BuildServiceProvider();

        // Assert
        Assert.NotNull(provider.GetService<EventSchemaRegistry>());
        Assert.NotNull(provider.GetService<IEventVersionProvider>());
        Assert.NotNull(provider.GetService<MigrationChain>());
        Assert.NotNull(provider.GetService<IWorldCompatibilityChecker>());
        Assert.NotNull(provider.GetService<SchemaRegistryLoader>());
        Assert.NotNull(provider.GetService<MigrationChainBuilder>());
    }

    [Fact]
    public void AddSimWorldVersioning_UsesProvidedApplicationVersion()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimWorldVersioning("2.5.0");
        var provider = services.BuildServiceProvider();
        var versionProvider = provider.GetRequiredService<IEventVersionProvider>();

        // Assert
        Assert.Equal("2.5.0", versionProvider.ApplicationVersion);
    }

    [Fact]
    public void AddSimWorldVersioning_SharesEventSchemaRegistry()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSimWorldVersioning();

        var provider = services.BuildServiceProvider();

        // Act
        var registry1 = provider.GetRequiredService<EventSchemaRegistry>();
        var registry2 = provider.GetRequiredService<EventSchemaRegistry>();

        // Assert - Should be same singleton instance
        Assert.Same(registry1, registry2);
    }

    [Fact]
    public void AddInMemoryWorldMetadataStore_RegistersStore()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddInMemoryWorldMetadataStore();
        var provider = services.BuildServiceProvider();

        // Assert
        Assert.NotNull(provider.GetService<IWorldMetadataStore>());
    }

    [Fact]
    public void AddFileWorldMetadataStore_RegistersStoreWithPath()
    {
        // Arrange
        var services = new ServiceCollection();
        var basePath = Path.Combine(Path.GetTempPath(), "test_metadata");

        // Act
        services.AddFileWorldMetadataStore(basePath);
        var provider = services.BuildServiceProvider();

        // Assert
        Assert.NotNull(provider.GetService<IWorldMetadataStore>());
    }

    [Fact]
    public void AddSchemasFromDirectory_RegistersConfiguration()
    {
        // Arrange
        var services = new ServiceCollection();
        var eventsDir = Path.Combine(Path.GetTempPath(), "events");
        var entitiesDir = Path.Combine(Path.GetTempPath(), "entities");

        // Act
        services.AddSchemasFromDirectory(eventsDir, entitiesDir);
        var provider = services.BuildServiceProvider();

        // Assert
        var config = provider.GetService<ISchemaDirectoryConfiguration>();
        Assert.NotNull(config);
        Assert.Equal(eventsDir, config.EventsSchemaDirectory);
        Assert.Equal(entitiesDir, config.EntitiesSchemaDirectory);
    }

    [Fact]
    public void AddSimWorldVersioning_CanResolveVersionProviderWithRegistry()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSimWorldVersioning("3.0.0");

        var provider = services.BuildServiceProvider();

        // Pre-populate registry through the singleton
        var registry = provider.GetRequiredService<EventSchemaRegistry>();
        registry.Register(new EventSchemaInfo
        {
            EventType = "TestEvent",
            Version = 2,
            SemanticVersion = "2.0.0",
            PayloadType = typeof(object),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.NonBreaking
        });

        // Act
        var versionProvider = provider.GetRequiredService<IEventVersionProvider>();

        // Assert - Should see the registered schema
        Assert.Equal(2, versionProvider.GetCurrentVersion("TestEvent"));
    }
}
