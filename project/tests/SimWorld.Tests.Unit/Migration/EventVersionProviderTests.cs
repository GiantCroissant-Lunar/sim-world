using SimWorld.Core.Events.Versioning;
using SimWorld.EventSourcing.Migration;
using Xunit;

namespace SimWorld.Tests.Unit.Migration;

public class EventVersionProviderTests
{
    [Fact]
    public void GetCurrentVersion_WhenNoSchemaRegistered_ReturnsDefaultVersion()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var provider = new EventVersionProvider(registry);

        // Act
        var version = provider.GetCurrentVersion("UnregisteredEvent");

        // Assert
        Assert.Equal(1, version);
    }

    [Fact]
    public void GetCurrentVersion_WhenSchemaRegistered_ReturnsLatestVersion()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        registry.Register(new EventSchemaInfo
        {
            EventType = "TestEvent",
            Version = 1,
            SemanticVersion = "1.0.0",
            PayloadType = typeof(object),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.NonBreaking
        });
        registry.Register(new EventSchemaInfo
        {
            EventType = "TestEvent",
            Version = 2,
            SemanticVersion = "2.0.0",
            PayloadType = typeof(object),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.MigrationRequired
        });
        var provider = new EventVersionProvider(registry);

        // Act
        var version = provider.GetCurrentVersion("TestEvent");

        // Assert
        Assert.Equal(2, version);
    }

    [Fact]
    public void GetCurrentVersion_WhenEventTypeIsEmpty_ReturnsDefaultVersion()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var provider = new EventVersionProvider(registry);

        // Act
        var version = provider.GetCurrentVersion("");

        // Assert
        Assert.Equal(1, version);
    }

    [Fact]
    public void GetEntityVersion_WhenNoSchemaRegistered_ReturnsDefaultVersion()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var provider = new EventVersionProvider(registry);

        // Act
        var version = provider.GetEntityVersion("species");

        // Assert
        Assert.Equal(1, version);
    }

    [Fact]
    public void GetEntityVersion_WhenSchemaRegistered_ReturnsLatestVersion()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        registry.Register(new EventSchemaInfo
        {
            EventType = "species",
            Version = 1,
            SemanticVersion = "1.0.0",
            PayloadType = typeof(object),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.NonBreaking
        });
        registry.Register(new EventSchemaInfo
        {
            EventType = "species",
            Version = 3,
            SemanticVersion = "3.0.0",
            PayloadType = typeof(object),
            ReleasedAt = DateTimeOffset.UtcNow,
            Severity = SchemaChangeSeverity.MigrationRequired
        });
        var provider = new EventVersionProvider(registry);

        // Act
        var version = provider.GetEntityVersion("species");

        // Assert
        Assert.Equal(3, version);
    }

    [Fact]
    public void ApplicationVersion_WhenProvidedInConstructor_ReturnsProvidedVersion()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var provider = new EventVersionProvider(registry, "2.5.0");

        // Act
        var version = provider.ApplicationVersion;

        // Assert
        Assert.Equal("2.5.0", version);
    }

    [Fact]
    public void ApplicationVersion_WhenNotProvidedInConstructor_ReturnsAssemblyVersion()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var provider = new EventVersionProvider(registry);

        // Act
        var version = provider.ApplicationVersion;

        // Assert - Should be a valid version string
        Assert.NotNull(version);
        Assert.NotEmpty(version);
    }

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenRegistryIsNull()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new EventVersionProvider(null!));
    }
}
