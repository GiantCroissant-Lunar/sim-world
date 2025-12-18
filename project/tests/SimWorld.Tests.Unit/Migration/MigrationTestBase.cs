using System.Text.Json;
using SimWorld.Events.Migration;
using Xunit;

namespace SimWorld.Tests.Unit.Migration;

/// <summary>
/// Base class for testing event migrators per RFC-011.
/// Provides standardized test patterns for field preservation and transformation validation.
/// </summary>
public abstract class MigrationTestBase<TMigrator> where TMigrator : IEventMigrator, new()
{
    /// <summary>
    /// Gets the migrator instance under test.
    /// </summary>
    protected TMigrator Migrator { get; } = new();

    /// <summary>
    /// Creates a sample v1 payload for testing migration.
    /// Override this in derived classes to provide event-specific test data.
    /// </summary>
    protected abstract JsonDocument CreateSourcePayload();

    /// <summary>
    /// Validates that required fields are preserved after migration.
    /// Override to add event-specific field checks.
    /// </summary>
    /// <param name="migratedPayload">The migrated payload to validate.</param>
    protected abstract void ValidateRequiredFields(JsonDocument migratedPayload);

    /// <summary>
    /// Validates that the payload was correctly transformed.
    /// Override to add event-specific transformation checks.
    /// </summary>
    /// <param name="migratedPayload">The migrated payload to validate.</param>
    protected abstract void ValidateTransformation(JsonDocument migratedPayload);

    [Fact]
    public void Migrate_ProducesValidJsonDocument()
    {
        // Arrange
        using var source = CreateSourcePayload();

        // Act
        using var result = Migrator.Migrate(source);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(JsonValueKind.Undefined, result.RootElement.ValueKind);
    }

    [Fact]
    public void Migrate_PreservesRequiredFields()
    {
        // Arrange
        using var source = CreateSourcePayload();

        // Act
        using var result = Migrator.Migrate(source);

        // Assert
        ValidateRequiredFields(result);
    }

    [Fact]
    public void Migrate_TransformsFieldsCorrectly()
    {
        // Arrange
        using var source = CreateSourcePayload();

        // Act
        using var result = Migrator.Migrate(source);

        // Assert
        ValidateTransformation(result);
    }

    [Fact]
    public void Migrate_ThrowsWhenPayloadIsNull()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => Migrator.Migrate(null!));
    }

    [Fact]
    public void EventType_IsNotEmpty()
    {
        Assert.False(string.IsNullOrWhiteSpace(Migrator.EventType));
    }

    [Fact]
    public void FromVersion_IsLessThanToVersion()
    {
        Assert.True(Migrator.FromVersion < Migrator.ToVersion);
    }

    [Fact]
    public void Versions_ArePositive()
    {
        Assert.True(Migrator.FromVersion >= 1);
        Assert.True(Migrator.ToVersion >= 1);
    }

    /// <summary>
    /// Helper to assert a property exists in the payload.
    /// </summary>
    protected static void AssertPropertyExists(JsonDocument doc, string propertyName)
    {
        Assert.True(
            doc.RootElement.TryGetProperty(propertyName, out _),
            $"Property '{propertyName}' should exist in migrated payload");
    }

    /// <summary>
    /// Helper to assert a property has a specific string value.
    /// </summary>
    protected static void AssertPropertyEquals(JsonDocument doc, string propertyName, string expectedValue)
    {
        Assert.True(doc.RootElement.TryGetProperty(propertyName, out var prop),
            $"Property '{propertyName}' should exist");
        Assert.Equal(expectedValue, prop.GetString());
    }

    /// <summary>
    /// Helper to assert a nested property exists.
    /// </summary>
    protected static void AssertNestedPropertyExists(JsonDocument doc, string parentProperty, string childProperty)
    {
        Assert.True(doc.RootElement.TryGetProperty(parentProperty, out var parent),
            $"Parent property '{parentProperty}' should exist");
        Assert.True(parent.TryGetProperty(childProperty, out _),
            $"Child property '{childProperty}' should exist under '{parentProperty}'");
    }
}
