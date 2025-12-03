using System.Text.Json;
using SimWorld.EventSourcing.Migration.Migrators;
using Xunit;

namespace SimWorld.Tests.Unit.Migration;

/// <summary>
/// Tests for ExampleSpeciationV1ToV2Migrator using MigrationTestBase.
/// Validates the v1 to v2 migration of Speciation events.
/// </summary>
public sealed class ExampleSpeciationV1ToV2MigratorTests
    : MigrationTestBase<ExampleSpeciationV1ToV2Migrator>
{
    protected override JsonDocument CreateSourcePayload()
    {
        var v1Payload = new
        {
            parentSpeciesId = "species_001",
            childSpeciesId = "species_002",
            mechanism = "allopatric",
            mutationSummary = "Gene X mutation leading to new phenotype",
            changedGenes = new[] { "geneX", "geneY" },
            oldValues = new { geneX = "value1", geneY = "value2" },
            newValues = new { geneX = "value1_mutated", geneY = "value2_mutated" },
            environmentalPressure = "climate_change"
        };

        return JsonDocument.Parse(JsonSerializer.Serialize(v1Payload));
    }

    protected override void ValidateRequiredFields(JsonDocument migratedPayload)
    {
        AssertPropertyExists(migratedPayload, "parentSpeciesId");
        AssertPropertyExists(migratedPayload, "childSpeciesId");
        AssertPropertyExists(migratedPayload, "mechanism");
        AssertPropertyExists(migratedPayload, "mutationSummary");
        AssertPropertyExists(migratedPayload, "genomeDiff");
    }

    protected override void ValidateTransformation(JsonDocument migratedPayload)
    {
        // Verify flat fields are preserved
        AssertPropertyEquals(migratedPayload, "parentSpeciesId", "species_001");
        AssertPropertyEquals(migratedPayload, "childSpeciesId", "species_002");
        AssertPropertyEquals(migratedPayload, "mechanism", "allopatric");
        AssertPropertyEquals(migratedPayload, "mutationSummary", "Gene X mutation leading to new phenotype");

        // Verify genomeDiff nesting
        AssertNestedPropertyExists(migratedPayload, "genomeDiff", "changedGenes");
        AssertNestedPropertyExists(migratedPayload, "genomeDiff", "oldValues");
        AssertNestedPropertyExists(migratedPayload, "genomeDiff", "newValues");

        // Verify optional field preserved
        AssertPropertyEquals(migratedPayload, "environmentalPressure", "climate_change");
    }

    [Fact]
    public void EventType_IsSpeciation()
    {
        Assert.Equal("Speciation", Migrator.EventType);
    }

    [Fact]
    public void Versions_AreCorrect()
    {
        Assert.Equal(1, Migrator.FromVersion);
        Assert.Equal(2, Migrator.ToVersion);
    }

    [Fact]
    public void Migrate_PreservesChangedGenesArray()
    {
        // Arrange
        using var source = CreateSourcePayload();

        // Act
        using var result = Migrator.Migrate(source);

        // Assert
        var genomeDiff = result.RootElement.GetProperty("genomeDiff");
        var changedGenes = genomeDiff.GetProperty("changedGenes");
        Assert.Equal(JsonValueKind.Array, changedGenes.ValueKind);
        Assert.Equal(2, changedGenes.GetArrayLength());
    }

    [Fact]
    public void Migrate_PreservesGeneValues()
    {
        // Arrange
        using var source = CreateSourcePayload();

        // Act
        using var result = Migrator.Migrate(source);

        // Assert
        var genomeDiff = result.RootElement.GetProperty("genomeDiff");
        var oldValues = genomeDiff.GetProperty("oldValues");
        var newValues = genomeDiff.GetProperty("newValues");

        Assert.Equal("value1", oldValues.GetProperty("geneX").GetString());
        Assert.Equal("value1_mutated", newValues.GetProperty("geneX").GetString());
    }

    [Fact]
    public void Migrate_HandlesNullEnvironmentalPressure()
    {
        // Arrange
        var v1Payload = new
        {
            parentSpeciesId = "species_001",
            childSpeciesId = "species_002",
            mechanism = "sympatric",
            mutationSummary = "Minor mutation",
            changedGenes = new[] { "geneA" },
            oldValues = new { geneA = "old" },
            newValues = new { geneA = "new" }
            // No environmentalPressure field
        };
        using var source = JsonDocument.Parse(JsonSerializer.Serialize(v1Payload));

        // Act
        using var result = Migrator.Migrate(source);

        // Assert
        Assert.True(result.RootElement.TryGetProperty("environmentalPressure", out var ep));
        Assert.Equal(JsonValueKind.Null, ep.ValueKind);
    }

    [Fact]
    public void Migrate_FlatFieldsNoLongerExistAtRoot()
    {
        // Arrange
        using var source = CreateSourcePayload();

        // Act
        using var result = Migrator.Migrate(source);

        // Assert - flat fields should NOT exist at root (moved to genomeDiff)
        Assert.False(result.RootElement.TryGetProperty("changedGenes", out _));
        Assert.False(result.RootElement.TryGetProperty("oldValues", out _));
        Assert.False(result.RootElement.TryGetProperty("newValues", out _));
    }
}
