using System.Text.Json;
using SimWorld.Core.Events.Versioning;
using SimWorld.EventSourcing.Migration;
using Xunit;

namespace SimWorld.Tests.Unit.Migration;

public class SchemaRegistryLoaderTests
{
    private readonly string _testSchemaDir;

    public SchemaRegistryLoaderTests()
    {
        _testSchemaDir = Path.Combine(Path.GetTempPath(), $"schema_test_{Guid.NewGuid():N}");
    }

    [Fact]
    public async Task LoadFromDirectoryAsync_WhenDirectoryDoesNotExist_ReturnsZero()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var loader = new SchemaRegistryLoader(registry);
        var nonExistentDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

        // Act
        var count = await loader.LoadFromDirectoryAsync(nonExistentDir);

        // Assert
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task LoadFromDirectoryAsync_WhenValidSchemaFiles_RegistersThem()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var loader = new SchemaRegistryLoader(registry);
        CreateTestSchemaDirectory();

        try
        {
            // Create test schema files
            var schema1 = new { type = "object", properties = new { id = new { type = "string" } } };
            await File.WriteAllTextAsync(
                Path.Combine(_testSchemaDir, "speciation.v1.schema.json"),
                JsonSerializer.Serialize(schema1));

            var schema2 = new { type = "object", properties = new { id = new { type = "string" } } };
            await File.WriteAllTextAsync(
                Path.Combine(_testSchemaDir, "speciation.v2.schema.json"),
                JsonSerializer.Serialize(schema2));

            // Act
            var count = await loader.LoadFromDirectoryAsync(_testSchemaDir);

            // Assert
            Assert.Equal(2, count);
            Assert.Equal(2, registry.GetLatestVersion("Speciation"));
        }
        finally
        {
            CleanupTestSchemaDirectory();
        }
    }

    [Fact]
    public async Task LoadFromDirectoryAsync_WhenSchemaHasMetadata_ExtractsIt()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var loader = new SchemaRegistryLoader(registry);
        CreateTestSchemaDirectory();

        try
        {
            var schemaWithMeta = new
            {
                type = "object",
                properties = new { id = new { type = "string" } },
                // ReSharper disable once InconsistentNaming
                __simworld = new
                {
                    semanticVersion = "2.1.0",
                    severity = "MigrationRequired",
                    releasedAt = "2024-01-15T00:00:00Z"
                }
            };

            // Use $simworld as the key manually since C# identifiers can't start with $
            var json = JsonSerializer.Serialize(schemaWithMeta)
                .Replace("__simworld", "$simworld");

            await File.WriteAllTextAsync(
                Path.Combine(_testSchemaDir, "extinction.v2.schema.json"),
                json);

            // Act
            var count = await loader.LoadFromDirectoryAsync(_testSchemaDir);

            // Assert
            Assert.Equal(1, count);
            var schema = registry.GetSchema("Extinction", 2);
            Assert.NotNull(schema);
            Assert.Equal("2.1.0", schema.SemanticVersion);
            Assert.Equal(SchemaChangeSeverity.MigrationRequired, schema.Severity);
        }
        finally
        {
            CleanupTestSchemaDirectory();
        }
    }

    [Fact]
    public async Task LoadFromDirectoryAsync_WhenInvalidFileName_SkipsFile()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var loader = new SchemaRegistryLoader(registry);
        CreateTestSchemaDirectory();

        try
        {
            // Invalid filename (no version)
            await File.WriteAllTextAsync(
                Path.Combine(_testSchemaDir, "invalid.schema.json"),
                "{}");

            // Valid filename
            await File.WriteAllTextAsync(
                Path.Combine(_testSchemaDir, "valid.v1.schema.json"),
                "{}");

            // Act
            var count = await loader.LoadFromDirectoryAsync(_testSchemaDir);

            // Assert
            Assert.Equal(1, count);
        }
        finally
        {
            CleanupTestSchemaDirectory();
        }
    }

    [Fact]
    public async Task LoadFromDirectoryAsync_WhenDuplicateSchema_SkipsSecond()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var loader = new SchemaRegistryLoader(registry);
        CreateTestSchemaDirectory();

        try
        {
            // Pre-register a schema
            registry.Register(new EventSchemaInfo
            {
                EventType = "Conflict",
                Version = 1,
                SemanticVersion = "1.0.0",
                PayloadType = typeof(object),
                ReleasedAt = DateTimeOffset.UtcNow,
                Severity = SchemaChangeSeverity.NonBreaking
            });

            // Create file with same name/version
            await File.WriteAllTextAsync(
                Path.Combine(_testSchemaDir, "conflict.v1.schema.json"),
                "{}");

            // Act
            var count = await loader.LoadFromDirectoryAsync(_testSchemaDir);

            // Assert - Should skip because it's already registered
            Assert.Equal(0, count);
        }
        finally
        {
            CleanupTestSchemaDirectory();
        }
    }

    [Fact]
    public async Task LoadFromDirectoryAsync_WithSnakeCase_ConvertsToPascalCase()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var loader = new SchemaRegistryLoader(registry);
        CreateTestSchemaDirectory();

        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(_testSchemaDir, "sound_change.v1.schema.json"),
                "{}");

            // Act
            await loader.LoadFromDirectoryAsync(_testSchemaDir);

            // Assert
            Assert.Equal(1, registry.GetLatestVersion("SoundChange"));
        }
        finally
        {
            CleanupTestSchemaDirectory();
        }
    }

    [Fact]
    public async Task LoadFromDirectoryAsync_WithKebabCase_ConvertsToPascalCase()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var loader = new SchemaRegistryLoader(registry);
        CreateTestSchemaDirectory();

        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(_testSchemaDir, "population-shift.v1.schema.json"),
                "{}");

            // Act
            await loader.LoadFromDirectoryAsync(_testSchemaDir);

            // Assert
            Assert.Equal(1, registry.GetLatestVersion("PopulationShift"));
        }
        finally
        {
            CleanupTestSchemaDirectory();
        }
    }

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenRegistryIsNull()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new SchemaRegistryLoader(null!));
    }

    [Fact]
    public async Task LoadFromDirectoryAsync_ThrowsArgumentNullException_WhenDirectoryIsNull()
    {
        // Arrange
        var registry = new EventSchemaRegistry();
        var loader = new SchemaRegistryLoader(registry);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() => loader.LoadFromDirectoryAsync(null!));
    }

    private void CreateTestSchemaDirectory()
    {
        if (Directory.Exists(_testSchemaDir))
        {
            Directory.Delete(_testSchemaDir, true);
        }

        Directory.CreateDirectory(_testSchemaDir);
    }

    private void CleanupTestSchemaDirectory()
    {
        if (Directory.Exists(_testSchemaDir))
        {
            Directory.Delete(_testSchemaDir, true);
        }
    }
}
