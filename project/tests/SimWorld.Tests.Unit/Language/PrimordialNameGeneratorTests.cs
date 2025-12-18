using System;
using SimWorld.Language.Primordial;
using SimWorld.Spatial.Abstractions;
using SimWorld.Core.Primordial;
using SimWorld.Time;
using Xunit;
using SpaceTerrainType = SimWorld.Spatial.Abstractions.TerrainType;

namespace SimWorld.Tests.Unit.Language;

public sealed class PrimordialNameGeneratorTests
{
    private static PrimordialNameGenerator CreateGenerator() => new(12345);

    [Fact]
    public void GenerateTrueName_IsDeterministic_ForSameSeedAndInputs()
    {
        var g1 = CreateGenerator();
        var g2 = CreateGenerator();

        var name1 = g1.GenerateTrueName(SemanticField.Water, "high", "water");
        var name2 = g2.GenerateTrueName(SemanticField.Water, "high", "water");

        Assert.Equal(name1, name2);
        Assert.False(string.IsNullOrWhiteSpace(name1));
    }

    [Fact]
    public void GenerateTerrainName_MapsMountainToMountainField_WithoutModifiers()
    {
        var feature = new TerrainStub(SpaceTerrainType.Mountain, new SimWorld.Spatial.Abstractions.CanonicalLength(1.0), false, false);

        var g1 = CreateGenerator();
        var terrainName = g1.GenerateTerrainName(feature);

        var g2 = CreateGenerator();
        var directName = g2.GenerateTrueName(SemanticField.Mountain);

        Assert.Equal(directName, terrainName);
    }

    [Fact]
    public void GenerateTerrainName_AppliesHighAndFireModifiers_ForHighVolcanicMountain()
    {
        var feature = new TerrainStub(SpaceTerrainType.Mountain, new SimWorld.Spatial.Abstractions.CanonicalLength(10.0), false, true);

        var g1 = CreateGenerator();
        var terrainName = g1.GenerateTerrainName(feature);

        var g2 = CreateGenerator();
        var expected = g2.GenerateTrueName(SemanticField.Mountain, "high", "fire");

        Assert.Equal(expected, terrainName);
    }

    [Fact]
    public void GenerateTerrainName_AppliesLowAndWaterModifiers_ForLowValleyWithRiver()
    {
        var feature = new TerrainStub(SpaceTerrainType.Valley, new SimWorld.Spatial.Abstractions.CanonicalLength(-1.0), true, false);

        var g1 = CreateGenerator();
        var terrainName = g1.GenerateTerrainName(feature);

        var g2 = CreateGenerator();
        var expected = g2.GenerateTrueName(SemanticField.Valley, "low", "water");

        Assert.Equal(expected, terrainName);
    }

    [Fact]
    public void GenerateTerrainName_UsesTerrainFallback_ForUnknownTerrainType()
    {
        var unknownType = (SpaceTerrainType)999;
        var feature = new TerrainStub(unknownType, new SimWorld.Spatial.Abstractions.CanonicalLength(1.0), false, false);

        var g1 = CreateGenerator();
        var terrainName = g1.GenerateTerrainName(feature);

        var g2 = CreateGenerator();
        var expected = g2.GenerateTrueName(SemanticField.Terrain);

        Assert.Equal(expected, terrainName);
    }

    [Fact]
    public void GenerateSpeciesName_MapsMammalToMammalField_WithoutModifiers()
    {
        var mammal = new { Type = SpeciesType.Mammal, IsSentient = false, CanFly = false, IsAquatic = false };

        var g1 = CreateGenerator();
        var speciesName = g1.GenerateSpeciesName(mammal);

        var g2 = CreateGenerator();
        var expected = g2.GenerateTrueName(SemanticField.Mammal);

        Assert.Equal(expected, speciesName);
    }

    [Fact]
    public void GenerateSpeciesName_AppliesWiseAndSkyModifiers_ForSentientFlyingBird()
    {
        var bird = new { Type = SpeciesType.Bird, IsSentient = true, CanFly = true, IsAquatic = false };

        var g1 = CreateGenerator();
        var speciesName = g1.GenerateSpeciesName(bird);

        var g2 = CreateGenerator();
        var expected = g2.GenerateTrueName(SemanticField.Bird, "wise", "sky");

        Assert.Equal(expected, speciesName);
    }

    [Fact]
    public void GenerateSpeciesName_AppliesWiseAndWaterModifiers_ForSentientAquaticMagicalSpecies()
    {
        var magical = new { Type = SpeciesType.Magical, IsSentient = true, CanFly = false, IsAquatic = true };

        var g1 = CreateGenerator();
        var speciesName = g1.GenerateSpeciesName(magical);

        var g2 = CreateGenerator();
        var expected = g2.GenerateTrueName(SemanticField.Magical, "wise", "water");

        Assert.Equal(expected, speciesName);
    }

    [Fact]
    public void GenerateSpeciesName_UsesSpeciesFallback_ForUnknownSpeciesType()
    {
        var unknownType = (SpeciesType)999;
        var unknown = new { Type = unknownType, IsSentient = false, CanFly = false, IsAquatic = false };

        var g1 = CreateGenerator();
        var speciesName = g1.GenerateSpeciesName(unknown);

        var g2 = CreateGenerator();
        var expected = g2.GenerateTrueName(SemanticField.Species);

        Assert.Equal(expected, speciesName);
    }

    private sealed record TerrainStub(
        SpaceTerrainType Type,
        SimWorld.Spatial.Abstractions.CanonicalLength Elevation,
        bool HasRiver,
        bool IsVolcanic);
}
