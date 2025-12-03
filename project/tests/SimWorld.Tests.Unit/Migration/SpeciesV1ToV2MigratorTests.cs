using System.Text.Json;
using SimWorld.EventSourcing.Migration.CollectionMigrators;
using Xunit;

namespace SimWorld.Tests.Unit.Migration;

/// <summary>
/// Tests for SpeciesV1ToV2Migrator.
/// </summary>
public sealed class SpeciesV1ToV2MigratorTests
{
    private readonly SpeciesV1ToV2Migrator _migrator = new();

    [Fact]
    public void CollectionName_is_species()
    {
        Assert.Equal("species", _migrator.CollectionName);
    }

    [Fact]
    public void FromVersion_is_1()
    {
        Assert.Equal(1, _migrator.FromVersion);
    }

    [Fact]
    public void ToVersion_is_2()
    {
        Assert.Equal(2, _migrator.ToVersion);
    }

    [Fact]
    public void MigrateEntity_renames_population_to_currentPopulation()
    {
        // Arrange
        var v1Entity = JsonDocument.Parse("""
        {
            "id": "species_001",
            "name": "Wolf",
            "scientificName": "Canis lupus",
            "domain": "fauna",
            "status": "extant",
            "population": 500000
        }
        """);

        // Act
        var v2Entity = _migrator.MigrateEntity(v1Entity);

        // Assert
        var root = v2Entity.RootElement;
        Assert.False(root.TryGetProperty("population", out _));
        Assert.Equal(500000, root.GetProperty("currentPopulation").GetInt32());
    }

    [Fact]
    public void MigrateEntity_adds_genome_with_defaults()
    {
        // Arrange
        var v1Entity = JsonDocument.Parse("""
        {
            "id": "species_001",
            "name": "Wolf",
            "scientificName": "Canis lupus",
            "domain": "fauna",
            "status": "extant"
        }
        """);

        // Act
        var v2Entity = _migrator.MigrateEntity(v1Entity);

        // Assert
        var root = v2Entity.RootElement;
        Assert.True(root.TryGetProperty("genome", out var genome));
        Assert.True(genome.TryGetProperty("genes", out var genes));
        Assert.Equal(JsonValueKind.Array, genes.ValueKind);
        Assert.Equal(0.01, genome.GetProperty("mutationRate").GetDouble(), 2);
        Assert.Equal(0.5, genome.GetProperty("diversity").GetDouble(), 2);
    }

    [Fact]
    public void MigrateEntity_creates_populationHistory_from_population()
    {
        // Arrange
        var v1Entity = JsonDocument.Parse("""
        {
            "id": "species_001",
            "name": "Wolf",
            "scientificName": "Canis lupus",
            "domain": "fauna",
            "status": "extant",
            "population": 100000,
            "firstAppearanceTick": 1000
        }
        """);

        // Act
        var v2Entity = _migrator.MigrateEntity(v1Entity);

        // Assert
        var root = v2Entity.RootElement;
        Assert.True(root.TryGetProperty("populationHistory", out var history));
        Assert.Equal(JsonValueKind.Array, history.ValueKind);

        var entries = history.EnumerateArray().ToList();
        Assert.Single(entries);
        Assert.Equal(1000, entries[0].GetProperty("tick").GetInt32());
        Assert.Equal(100000, entries[0].GetProperty("count").GetInt32());
    }

    [Fact]
    public void MigrateEntity_creates_empty_populationHistory_when_population_zero()
    {
        // Arrange
        var v1Entity = JsonDocument.Parse("""
        {
            "id": "species_001",
            "name": "Wolf",
            "scientificName": "Canis lupus",
            "domain": "fauna",
            "status": "extinct",
            "population": 0,
            "firstAppearanceTick": 1000
        }
        """);

        // Act
        var v2Entity = _migrator.MigrateEntity(v1Entity);

        // Assert
        var root = v2Entity.RootElement;
        var history = root.GetProperty("populationHistory");
        Assert.Empty(history.EnumerateArray());
    }

    [Fact]
    public void MigrateEntity_updates_schemaVersion_to_2()
    {
        // Arrange
        var v1Entity = JsonDocument.Parse("""
        {
            "id": "species_001",
            "name": "Wolf",
            "scientificName": "Canis lupus",
            "domain": "fauna",
            "status": "extant",
            "schemaVersion": 1
        }
        """);

        // Act
        var v2Entity = _migrator.MigrateEntity(v1Entity);

        // Assert
        Assert.Equal(2, v2Entity.RootElement.GetProperty("schemaVersion").GetInt32());
    }

    [Fact]
    public void MigrateEntity_preserves_all_existing_fields()
    {
        // Arrange
        var v1Entity = JsonDocument.Parse("""
        {
            "id": "species_001",
            "name": "Wolf",
            "scientificName": "Canis lupus",
            "domain": "fauna",
            "status": "endangered",
            "parentSpeciesId": "species_000",
            "firstAppearanceTick": 500,
            "extinctionTick": null,
            "traits": ["carnivore", "pack_hunter", "territorial"],
            "habitatRegionIds": ["region_north", "region_central"],
            "population": 5000
        }
        """);

        // Act
        var v2Entity = _migrator.MigrateEntity(v1Entity);

        // Assert
        var root = v2Entity.RootElement;
        Assert.Equal("species_001", root.GetProperty("id").GetString());
        Assert.Equal("Wolf", root.GetProperty("name").GetString());
        Assert.Equal("Canis lupus", root.GetProperty("scientificName").GetString());
        Assert.Equal("fauna", root.GetProperty("domain").GetString());
        Assert.Equal("endangered", root.GetProperty("status").GetString());
        Assert.Equal("species_000", root.GetProperty("parentSpeciesId").GetString());
        Assert.Equal(500, root.GetProperty("firstAppearanceTick").GetInt32());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("extinctionTick").ValueKind);

        var traits = root.GetProperty("traits").EnumerateArray().Select(t => t.GetString()).ToList();
        Assert.Equal(3, traits.Count);
        Assert.Contains("carnivore", traits);

        var regions = root.GetProperty("habitatRegionIds").EnumerateArray().Select(r => r.GetString()).ToList();
        Assert.Equal(2, regions.Count);
    }

    [Fact]
    public void MigrateEntity_handles_missing_optional_fields()
    {
        // Arrange - minimal v1 entity
        var v1Entity = JsonDocument.Parse("""
        {
            "id": "species_001",
            "name": "Wolf",
            "scientificName": "Canis lupus",
            "domain": "fauna",
            "status": "extant"
        }
        """);

        // Act
        var v2Entity = _migrator.MigrateEntity(v1Entity);

        // Assert - should not throw and have reasonable defaults
        var root = v2Entity.RootElement;
        Assert.Equal("species_001", root.GetProperty("id").GetString());
        Assert.Equal(0, root.GetProperty("currentPopulation").GetInt32());
        Assert.Empty(root.GetProperty("traits").EnumerateArray());
        Assert.Empty(root.GetProperty("habitatRegionIds").EnumerateArray());
    }

    [Fact]
    public void MigrateCollection_migrates_all_entities()
    {
        // Arrange
        var entities = new[]
        {
            JsonDocument.Parse("""{"id": "s1", "name": "Wolf", "scientificName": "C. lupus", "domain": "fauna", "status": "extant", "population": 100}"""),
            JsonDocument.Parse("""{"id": "s2", "name": "Bear", "scientificName": "U. arctos", "domain": "fauna", "status": "extant", "population": 200}"""),
            JsonDocument.Parse("""{"id": "s3", "name": "Oak", "scientificName": "Q. robur", "domain": "flora", "status": "extant", "population": 1000}""")
        };

        // Act
        var migrated = _migrator.MigrateCollection(entities).ToList();

        // Assert
        Assert.Equal(3, migrated.Count);

        foreach (var entity in migrated)
        {
            Assert.Equal(2, entity.RootElement.GetProperty("schemaVersion").GetInt32());
            Assert.True(entity.RootElement.TryGetProperty("genome", out _));
            Assert.True(entity.RootElement.TryGetProperty("currentPopulation", out _));
        }
    }
}
