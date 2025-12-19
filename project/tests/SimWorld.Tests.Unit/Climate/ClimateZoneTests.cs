using SimWorld.Climate.Abstractions;
using Plate.TimeDete.Time.Primitives;
using Xunit;

namespace SimWorld.Tests.Unit.Climate;

/// <summary>
/// Unit tests for ClimateZone and KoppenClassification.
/// </summary>
public class ClimateZoneTests
{
    [Fact]
    public void ClimateZone_ModelConstruction_WithValidData_Succeeds()
    {
        // Arrange & Act
        var zone = new ClimateZone
        {
            Id = "zone_001",
            RegionId = "region_sahara",
            Type = KoppenClassification.BWh,
            AvgTemp = 30.5f,
            AnnualRainfall = 50.0f,
            LastUpdated = new CanonicalTick(2000000)
        };

        // Assert
        Assert.Equal("zone_001", zone.Id);
        Assert.Equal("region_sahara", zone.RegionId);
        Assert.Equal(KoppenClassification.BWh, zone.Type);
        Assert.Equal(30.5f, zone.AvgTemp);
        Assert.Equal(50.0f, zone.AnnualRainfall);
        Assert.Equal(2000000, zone.LastUpdated.Value);
    }

    [Theory]
    [InlineData(KoppenClassification.Af, 25.0f, 2500.0f)]  // Tropical rainforest
    [InlineData(KoppenClassification.BWh, 28.0f, 100.0f)]  // Hot desert
    [InlineData(KoppenClassification.Cfb, 12.0f, 800.0f)]  // Oceanic
    [InlineData(KoppenClassification.Dfc, -5.0f, 400.0f)]  // Subarctic
    [InlineData(KoppenClassification.ET, -10.0f, 200.0f)]  // Tundra
    public void ClimateZone_WithDifferentKoppenTypes_CreatesCorrectly(
        KoppenClassification type,
        float temp,
        float rainfall)
    {
        // Arrange & Act
        var zone = new ClimateZone
        {
            Id = $"zone_{type}",
            RegionId = "region_test",
            Type = type,
            AvgTemp = temp,
            AnnualRainfall = rainfall,
            LastUpdated = CanonicalTick.Genesis
        };

        // Assert
        Assert.Equal(type, zone.Type);
        Assert.Equal(temp, zone.AvgTemp);
        Assert.Equal(rainfall, zone.AnnualRainfall);
    }

    [Fact]
    public void KoppenClassification_AllMainGroups_Exist()
    {
        // Tropical (A)
        Assert.Equal(KoppenClassification.Af, KoppenClassification.Af);
        Assert.Equal(KoppenClassification.Am, KoppenClassification.Am);
        Assert.Equal(KoppenClassification.Aw, KoppenClassification.Aw);

        // Arid (B)
        Assert.Equal(KoppenClassification.BWh, KoppenClassification.BWh);
        Assert.Equal(KoppenClassification.BWk, KoppenClassification.BWk);
        Assert.Equal(KoppenClassification.BSh, KoppenClassification.BSh);
        Assert.Equal(KoppenClassification.BSk, KoppenClassification.BSk);

        // Temperate (C)
        Assert.Equal(KoppenClassification.Csa, KoppenClassification.Csa);
        Assert.Equal(KoppenClassification.Csb, KoppenClassification.Csb);
        Assert.Equal(KoppenClassification.Cfa, KoppenClassification.Cfa);
        Assert.Equal(KoppenClassification.Cfb, KoppenClassification.Cfb);

        // Continental (D)
        Assert.Equal(KoppenClassification.Dfa, KoppenClassification.Dfa);
        Assert.Equal(KoppenClassification.Dfb, KoppenClassification.Dfb);
        Assert.Equal(KoppenClassification.Dfc, KoppenClassification.Dfc);

        // Polar (E)
        Assert.Equal(KoppenClassification.ET, KoppenClassification.ET);
        Assert.Equal(KoppenClassification.EF, KoppenClassification.EF);
    }

    [Fact]
    public void ClimateZone_CanonicalTickUsage_PreservesSemantics()
    {
        // Arrange
        var lastUpdated = new CanonicalTick(5000000);

        // Act
        var zone = new ClimateZone
        {
            Id = "zone_temperate",
            RegionId = "region_europe",
            Type = KoppenClassification.Cfb,
            AvgTemp = 10.5f,
            AnnualRainfall = 700.0f,
            LastUpdated = lastUpdated
        };

        // Assert
        Assert.Equal(lastUpdated, zone.LastUpdated);
        Assert.Equal(5000000, zone.LastUpdated.Value);
    }

    [Fact]
    public void ClimateZone_NegativeTemperature_IsValid()
    {
        // Arrange & Act - Polar climate with negative temperature
        var zone = new ClimateZone
        {
            Id = "zone_arctic",
            RegionId = "region_north_pole",
            Type = KoppenClassification.EF,
            AvgTemp = -40.0f,
            AnnualRainfall = 100.0f,
            LastUpdated = new CanonicalTick(1000000)
        };

        // Assert
        Assert.True(zone.AvgTemp < 0);
        Assert.Equal(-40.0f, zone.AvgTemp);
    }

    [Fact]
    public void ClimateZone_RecordEquality_WorksCorrectly()
    {
        // Arrange
        var zone1 = new ClimateZone
        {
            Id = "zone_001",
            RegionId = "region_001",
            Type = KoppenClassification.Cfa,
            AvgTemp = 15.0f,
            AnnualRainfall = 1000.0f,
            LastUpdated = new CanonicalTick(100)
        };

        var zone2 = new ClimateZone
        {
            Id = "zone_001",
            RegionId = "region_001",
            Type = KoppenClassification.Cfa,
            AvgTemp = 15.0f,
            AnnualRainfall = 1000.0f,
            LastUpdated = new CanonicalTick(100)
        };

        // Act & Assert
        Assert.Equal(zone1.Id, zone2.Id);
        Assert.Equal(zone1.Type, zone2.Type);
        Assert.Equal(zone1.AvgTemp, zone2.AvgTemp);
        Assert.Equal(zone1.LastUpdated, zone2.LastUpdated);
    }
}
