using SimWorld.Abstractions;
using SimWorld.Climate.Abstractions;
using SimWorld.Spatial.Abstractions;
using Xunit;

namespace SimWorld.Tests.Unit.Space;

public class EarthDefaultsTests
{
    [Fact]
    public void EarthDefaults_ContainsExpectedSpatialConstants()
    {
        // Test spatial constants
        Assert.Equal(1000.0, EarthDefaults.MetersPerClu);
        Assert.Equal(6371.0, EarthDefaults.WorldRadiusClu);
        Assert.Equal(40075.0, EarthDefaults.WorldCircumferenceClu);
        Assert.Equal(510_100_000.0, EarthDefaults.WorldSurfaceAreaClu2);
        Assert.Equal(9.81, EarthDefaults.GravityMps2);
    }

    [Fact]
    public void EarthDefaults_ContainsExpectedTickRates()
    {
        // Test temporal constants
        Assert.Equal(100_000L, EarthDefaults.TickRates.GeologicalTickYears);
        Assert.Equal(10_000L, EarthDefaults.TickRates.BiologicalTickYears);
        Assert.Equal(100L, EarthDefaults.TickRates.CulturalTickYears);
        Assert.Equal(10L, EarthDefaults.TickRates.PoliticalTickYears);
        Assert.Equal(1L, EarthDefaults.TickRates.HistoricalTickYears);
    }

    [Fact]
    public void EarthDefaults_ContainsExpectedGeologyThresholds()
    {
        // Test geology thresholds
        Assert.Equal(0.0, EarthDefaults.GeologyDefaults.SeaLevelClu);
        Assert.Equal(9.0, EarthDefaults.GeologyDefaults.MaxMountainHeightClu);
        Assert.Equal(-11.0, EarthDefaults.GeologyDefaults.MaxOceanDepthClu);
        Assert.Equal(0.84, EarthDefaults.GeologyDefaults.AvgLandElevationClu);
        Assert.Equal(-3.7, EarthDefaults.GeologyDefaults.AvgOceanDepthClu);
    }

    [Fact]
    public void EarthDefaults_ContainsExpectedClimateThresholds()
    {
        // Test climate thresholds
        Assert.Equal(14.0, EarthDefaults.ClimateDefaults.GlobalAvgTempC);
        Assert.Equal(2.0, EarthDefaults.ClimateDefaults.TempChangeEventThresholdC);
        Assert.Equal(100.0, EarthDefaults.ClimateDefaults.RainfallChangeEventThresholdMm);
    }

    [Fact]
    public void WorldScalePresets_ContainsExpectedPresets()
    {
        // Test that presets are properly configured
        Assert.NotNull(WorldScalePresets.EarthLike);
        Assert.NotNull(WorldScalePresets.Regional);
        Assert.NotNull(WorldScalePresets.Continental);
        Assert.NotNull(WorldScalePresets.SmallWorld);
        Assert.NotNull(WorldScalePresets.LargeWorld);

        // Test EarthLike preset values
        Assert.Equal(1000.0, WorldScalePresets.EarthLike.LengthInMeters);
        Assert.Equal(6371.0, WorldScalePresets.EarthLike.WorldRadius.Value);
        Assert.Equal(9.81, WorldScalePresets.EarthLike.GravityInMetersPerSecondSquared);
    }

    [Fact]
    public void CanonicalTimeConversions_ConvertsTicksToYearsCorrectly()
    {
        // Test time conversions
        var years = CanonicalTimeConversions.TicksToYears(1, SimulationPhase.Geological);
        Assert.Equal(100_000.0, years);

        years = CanonicalTimeConversions.TicksToYears(1, SimulationPhase.Biological);
        Assert.Equal(10_000.0, years);

        years = CanonicalTimeConversions.TicksToYears(1, SimulationPhase.Cultural);
        Assert.Equal(100.0, years);
    }

    [Fact]
    public void CanonicalTimeConversions_ConvertsYearsToTicksCorrectly()
    {
        // Test time conversions
        var ticks = CanonicalTimeConversions.YearsToTicks(100_000, SimulationPhase.Geological);
        Assert.Equal(1L, ticks);

        ticks = CanonicalTimeConversions.YearsToTicks(10_000, SimulationPhase.Biological);
        Assert.Equal(1L, ticks);

        ticks = CanonicalTimeConversions.YearsToTicks(100, SimulationPhase.Cultural);
        Assert.Equal(1L, ticks);
    }

    [Fact]
    public void KoppenThresholds_ContainsExpectedThresholds()
    {
        // Test that Koppen thresholds are properly defined
        Assert.Equal(10.0, KoppenThresholds.HotMonthThreshold);
        Assert.Equal(-3.0, KoppenThresholds.ColdMonthThreshold);
        Assert.Equal(18.0, KoppenThresholds.TropicalMinTemp);
        Assert.Equal(10.0, KoppenThresholds.PolarMaxTemp);
        Assert.Equal(250.0, KoppenThresholds.AridThresholdMm);
        Assert.Equal(500.0, KoppenThresholds.SemiAridThresholdMm);
    }
}
