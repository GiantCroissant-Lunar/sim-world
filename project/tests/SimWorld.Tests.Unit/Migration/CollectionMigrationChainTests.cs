using System.Text.Json;
using SimWorld.Core.Events.Migration;
using SimWorld.EventSourcing.Migration;
using Xunit;

namespace SimWorld.Tests.Unit.Migration;

/// <summary>
/// Tests for CollectionMigrationChain.
/// </summary>
public sealed class CollectionMigrationChainTests
{
    [Fact]
    public void Register_adds_migrator()
    {
        // Arrange
        var chain = new CollectionMigrationChain();
        var migrator = new TestCollectionMigrator("species", 1, 2);

        // Act
        chain.Register(migrator);

        // Assert
        Assert.True(chain.CanMigrate("species", 1, 2));
    }

    [Fact]
    public void Register_throws_on_duplicate()
    {
        // Arrange
        var chain = new CollectionMigrationChain();
        var migrator1 = new TestCollectionMigrator("species", 1, 2);
        var migrator2 = new TestCollectionMigrator("species", 1, 2);
        chain.Register(migrator1);

        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(() => chain.Register(migrator2));
        Assert.Contains("already registered", ex.Message);
    }

    [Fact]
    public void Register_throws_on_null()
    {
        // Arrange
        var chain = new CollectionMigrationChain();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => chain.Register(null!));
    }

    [Fact]
    public void CanMigrate_returns_true_when_path_exists()
    {
        // Arrange
        var chain = new CollectionMigrationChain();
        chain.Register(new TestCollectionMigrator("species", 1, 2));
        chain.Register(new TestCollectionMigrator("species", 2, 3));

        // Act & Assert
        Assert.True(chain.CanMigrate("species", 1, 3));
        Assert.True(chain.CanMigrate("species", 1, 2));
        Assert.True(chain.CanMigrate("species", 2, 3));
    }

    [Fact]
    public void CanMigrate_returns_false_when_path_incomplete()
    {
        // Arrange
        var chain = new CollectionMigrationChain();
        chain.Register(new TestCollectionMigrator("species", 1, 2));
        // Missing v2 -> v3 migrator

        // Act & Assert
        Assert.False(chain.CanMigrate("species", 1, 3));
    }

    [Fact]
    public void CanMigrate_returns_true_when_no_migration_needed()
    {
        // Arrange
        var chain = new CollectionMigrationChain();

        // Act & Assert
        Assert.True(chain.CanMigrate("species", 2, 2)); // Same version
        Assert.True(chain.CanMigrate("species", 3, 2)); // Downgrade (no-op)
    }

    [Fact]
    public void GetMigrationPath_returns_ordered_migrators()
    {
        // Arrange
        var chain = new CollectionMigrationChain();
        var m1 = new TestCollectionMigrator("species", 1, 2);
        var m2 = new TestCollectionMigrator("species", 2, 3);
        var m3 = new TestCollectionMigrator("species", 3, 4);
        chain.Register(m1);
        chain.Register(m2);
        chain.Register(m3);

        // Act
        var path = chain.GetMigrationPath("species", 1, 4);

        // Assert
        Assert.Equal(3, path.Count);
        Assert.Same(m1, path[0]);
        Assert.Same(m2, path[1]);
        Assert.Same(m3, path[2]);
    }

    [Fact]
    public void GetMigrationPath_returns_empty_when_no_migration_needed()
    {
        // Arrange
        var chain = new CollectionMigrationChain();
        chain.Register(new TestCollectionMigrator("species", 1, 2));

        // Act
        var path = chain.GetMigrationPath("species", 2, 2);

        // Assert
        Assert.Empty(path);
    }

    [Fact]
    public void GetMigrationPath_returns_empty_when_path_incomplete()
    {
        // Arrange
        var chain = new CollectionMigrationChain();
        chain.Register(new TestCollectionMigrator("species", 1, 2));

        // Act
        var path = chain.GetMigrationPath("species", 1, 4);

        // Assert
        Assert.Empty(path);
    }

    [Fact]
    public void MigrateEntity_applies_chain_of_migrators()
    {
        // Arrange
        var chain = new CollectionMigrationChain();
        chain.Register(new AddFieldMigrator("test", 1, 2, "field1", "value1"));
        chain.Register(new AddFieldMigrator("test", 2, 3, "field2", "value2"));

        var entity = JsonDocument.Parse("""{"id": "test123"}""");

        // Act
        var migrated = chain.MigrateEntity("test", 1, 3, entity);

        // Assert
        var root = migrated.RootElement;
        Assert.Equal("test123", root.GetProperty("id").GetString());
        Assert.Equal("value1", root.GetProperty("field1").GetString());
        Assert.Equal("value2", root.GetProperty("field2").GetString());
    }

    [Fact]
    public void MigrateEntity_returns_original_when_no_migration_needed()
    {
        // Arrange
        var chain = new CollectionMigrationChain();
        var entity = JsonDocument.Parse("""{"id": "test123"}""");

        // Act
        var migrated = chain.MigrateEntity("test", 2, 2, entity);

        // Assert
        Assert.Same(entity, migrated);
    }

    [Fact]
    public void MigrateEntity_throws_when_path_incomplete()
    {
        // Arrange
        var chain = new CollectionMigrationChain();
        chain.Register(new TestCollectionMigrator("test", 1, 2));
        var entity = JsonDocument.Parse("""{"id": "test123"}""");

        // Act & Assert
        var ex = Assert.Throws<MigrationException>(() => chain.MigrateEntity("test", 1, 4, entity));
        Assert.Contains("No migration path", ex.Message);
    }

    [Fact]
    public void MigrateCollection_applies_migration_to_all_entities()
    {
        // Arrange
        var chain = new CollectionMigrationChain();
        chain.Register(new AddFieldMigrator("test", 1, 2, "version", "2"));

        var entities = new[]
        {
            JsonDocument.Parse("""{"id": "1"}"""),
            JsonDocument.Parse("""{"id": "2"}"""),
            JsonDocument.Parse("""{"id": "3"}""")
        };

        // Act
        var migrated = chain.MigrateCollection("test", 1, 2, entities).ToList();

        // Assert
        Assert.Equal(3, migrated.Count);
        foreach (var entity in migrated)
        {
            Assert.Equal("2", entity.RootElement.GetProperty("version").GetString());
        }
    }

    [Fact]
    public void GetRegisteredCollections_returns_distinct_collections()
    {
        // Arrange
        var chain = new CollectionMigrationChain();
        chain.Register(new TestCollectionMigrator("species", 1, 2));
        chain.Register(new TestCollectionMigrator("species", 2, 3));
        chain.Register(new TestCollectionMigrator("settlements", 1, 2));

        // Act
        var collections = chain.GetRegisteredCollections();

        // Assert
        Assert.Equal(2, collections.Count);
        Assert.Contains("settlements", collections);
        Assert.Contains("species", collections);
    }

    [Fact]
    public void GetMigratorsForCollection_returns_ordered_by_version()
    {
        // Arrange
        var chain = new CollectionMigrationChain();
        var m2 = new TestCollectionMigrator("species", 2, 3);
        var m1 = new TestCollectionMigrator("species", 1, 2);
        chain.Register(m2);
        chain.Register(m1);

        // Act
        var migrators = chain.GetMigratorsForCollection("species");

        // Assert
        Assert.Equal(2, migrators.Count);
        Assert.Same(m1, migrators[0]);
        Assert.Same(m2, migrators[1]);
    }

    // Test helpers
    private sealed class TestCollectionMigrator : ICollectionMigrator
    {
        public string CollectionName { get; }
        public int FromVersion { get; }
        public int ToVersion { get; }

        public TestCollectionMigrator(string collectionName, int from, int to)
        {
            CollectionName = collectionName;
            FromVersion = from;
            ToVersion = to;
        }

        public IEnumerable<JsonDocument> MigrateCollection(IEnumerable<JsonDocument> entities)
            => entities.Select(MigrateEntity);

        public JsonDocument MigrateEntity(JsonDocument entity) => entity;
    }

    private sealed class AddFieldMigrator : ICollectionMigrator
    {
        public string CollectionName { get; }
        public int FromVersion { get; }
        public int ToVersion { get; }
        private readonly string _fieldName;
        private readonly string _fieldValue;

        public AddFieldMigrator(string collectionName, int from, int to, string fieldName, string fieldValue)
        {
            CollectionName = collectionName;
            FromVersion = from;
            ToVersion = to;
            _fieldName = fieldName;
            _fieldValue = fieldValue;
        }

        public IEnumerable<JsonDocument> MigrateCollection(IEnumerable<JsonDocument> entities)
            => entities.Select(MigrateEntity);

        public JsonDocument MigrateEntity(JsonDocument entity)
        {
            var dict = new Dictionary<string, object>();
            foreach (var prop in entity.RootElement.EnumerateObject())
            {
                dict[prop.Name] = prop.Value.Clone();
            }
            dict[_fieldName] = _fieldValue;
            return JsonDocument.Parse(JsonSerializer.Serialize(dict));
        }
    }
}
