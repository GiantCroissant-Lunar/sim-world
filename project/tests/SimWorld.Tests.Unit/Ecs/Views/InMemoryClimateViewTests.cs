using SimWorld.Abstractions.Ecs;
using SimWorld.Climate.Ecs.Views;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs.Views;

/// <summary>
/// Tests for InMemoryClimateView.
/// </summary>
public sealed class InMemoryClimateViewTests
{
    [Fact]
    public async Task GetClimateForRegionAsync_ReturnsNull_WhenNoData()
    {
        // Arrange
        var view = new InMemoryClimateView();

        // Act
        var result = await view.GetClimateForRegionAsync("r1", 100);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetClimateForRegionAsync_ReturnsData_WhenExactTickExists()
    {
        // Arrange
        var view = new InMemoryClimateView();
        var climate = new ClimateData("r1", 100, 25.0, 0.6, 1000.0, false, "Cfa");
        view.UpdateClimate(climate);

        // Act
        var result = await view.GetClimateForRegionAsync("r1", 100);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("r1", result.RegionId);
        Assert.Equal(100, result.Tick);
        Assert.Equal(25.0, result.Temperature);
        Assert.Equal(0.6, result.Moisture);
    }

    [Fact]
    public async Task GetClimateForRegionAsync_ReturnsLatestData_WhenExactTickNotFound()
    {
        // Arrange
        var view = new InMemoryClimateView();
        view.UpdateClimate(new ClimateData("r1", 50, 20.0, 0.5, 900.0, false, "Cfb"));
        view.UpdateClimate(new ClimateData("r1", 100, 25.0, 0.6, 1000.0, false, "Cfa"));

        // Act - query for tick 75, should return tick 50 data
        var result = await view.GetClimateForRegionAsync("r1", 75);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(50, result.Tick);
    }

    [Fact]
    public async Task GetRegionsInDroughtAsync_ReturnsEmptyList_WhenNoDrought()
    {
        // Arrange
        var view = new InMemoryClimateView();
        view.UpdateClimate(new ClimateData("r1", 100, 25.0, 0.6, 1000.0, false, "Cfa"));

        // Act
        var result = await view.GetRegionsInDroughtAsync(100);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetRegionsInDroughtAsync_ReturnsRegions_WhenDroughtFlagSet()
    {
        // Arrange
        var view = new InMemoryClimateView();
        view.UpdateClimate(new ClimateData("r1", 100, 35.0, 0.1, 200.0, true, "BWh"));
        view.UpdateClimate(new ClimateData("r2", 100, 25.0, 0.6, 1000.0, false, "Cfa"));

        // Act
        var result = await view.GetRegionsInDroughtAsync(100);

        // Assert
        Assert.Single(result);
        Assert.Equal("r1", result[0]);
    }

    [Fact]
    public async Task GetRegionsInDroughtAsync_ReturnsRegions_WhenMoistureBelowThreshold()
    {
        // Arrange
        var view = new InMemoryClimateView();
        view.DroughtThreshold = 0.3;
        view.UpdateClimate(new ClimateData("r1", 100, 30.0, 0.15, 300.0, false, "BSk")); // Moisture below threshold
        view.UpdateClimate(new ClimateData("r2", 100, 25.0, 0.6, 1000.0, false, "Cfa"));

        // Act
        var result = await view.GetRegionsInDroughtAsync(100);

        // Assert
        Assert.Single(result);
        Assert.Equal("r1", result[0]);
    }

    [Fact]
    public async Task GetRegionsWithExtremeTempsAsync_ReturnsRegions_WhenBelowMinTemp()
    {
        // Arrange
        var view = new InMemoryClimateView();
        view.UpdateClimate(new ClimateData("r1", 100, -30.0, 0.3, 500.0, false, "Dfc"));
        view.UpdateClimate(new ClimateData("r2", 100, 25.0, 0.6, 1000.0, false, "Cfa"));

        // Act
        var result = await view.GetRegionsWithExtremeTempsAsync(100, minTemp: -20.0, maxTemp: null);

        // Assert
        Assert.Single(result);
        Assert.Equal("r1", result[0]);
    }

    [Fact]
    public async Task GetRegionsWithExtremeTempsAsync_ReturnsRegions_WhenAboveMaxTemp()
    {
        // Arrange
        var view = new InMemoryClimateView();
        view.UpdateClimate(new ClimateData("r1", 100, 45.0, 0.1, 100.0, true, "BWh"));
        view.UpdateClimate(new ClimateData("r2", 100, 25.0, 0.6, 1000.0, false, "Cfa"));

        // Act
        var result = await view.GetRegionsWithExtremeTempsAsync(100, minTemp: null, maxTemp: 40.0);

        // Assert
        Assert.Single(result);
        Assert.Equal("r1", result[0]);
    }

    [Fact]
    public void UpdateClimate_BatchUpdate_WorksCorrectly()
    {
        // Arrange
        var view = new InMemoryClimateView();
        var climateData = new[]
        {
            new ClimateData("r1", 100, 25.0, 0.6, 1000.0, false, "Cfa"),
            new ClimateData("r2", 100, 30.0, 0.4, 800.0, false, "Cwa"),
            new ClimateData("r3", 100, 15.0, 0.7, 1200.0, false, "Cfb")
        };

        // Act
        view.UpdateClimate(climateData);

        // Assert
        Assert.Equal(3, view.Count);
        Assert.Equal(100, view.LatestTick);
    }

    [Fact]
    public void PruneOldData_RemovesDataOlderThanThreshold()
    {
        // Arrange
        var view = new InMemoryClimateView();
        view.UpdateClimate(new ClimateData("r1", 50, 20.0, 0.5, 900.0, false, "Cfb"));
        view.UpdateClimate(new ClimateData("r1", 100, 25.0, 0.6, 1000.0, false, "Cfa"));
        view.UpdateClimate(new ClimateData("r1", 150, 28.0, 0.5, 950.0, false, "Cfa"));

        // Act
        var removed = view.PruneOldData(100);

        // Assert
        Assert.Equal(1, removed);
        Assert.Equal(2, view.Count);
    }

    [Fact]
    public void Clear_RemovesAllData()
    {
        // Arrange
        var view = new InMemoryClimateView();
        view.UpdateClimate(new ClimateData("r1", 100, 25.0, 0.6, 1000.0, false, "Cfa"));
        view.UpdateClimate(new ClimateData("r2", 100, 30.0, 0.4, 800.0, false, "Cwa"));

        // Act
        view.Clear();

        // Assert
        Assert.Equal(0, view.Count);
        Assert.Equal(0, view.LatestTick);
    }

    [Fact]
    public void LatestTick_TracksHighestTick()
    {
        // Arrange
        var view = new InMemoryClimateView();

        // Act
        view.UpdateClimate(new ClimateData("r1", 100, 25.0, 0.6, 1000.0, false, "Cfa"));
        view.UpdateClimate(new ClimateData("r2", 50, 20.0, 0.5, 900.0, false, "Cfb"));
        view.UpdateClimate(new ClimateData("r3", 200, 30.0, 0.4, 800.0, false, "Cwa"));

        // Assert
        Assert.Equal(200, view.LatestTick);
    }

    [Fact]
    public async Task DroughtTracking_UpdatesCorrectly_WhenClimateChanges()
    {
        // Arrange
        var view = new InMemoryClimateView();

        // Initially not in drought
        view.UpdateClimate(new ClimateData("r1", 100, 25.0, 0.6, 1000.0, false, "Cfa"));
        var initialDroughts = await view.GetRegionsInDroughtAsync(100);
        Assert.Empty(initialDroughts);

        // Update to drought condition
        view.UpdateClimate(new ClimateData("r1", 100, 35.0, 0.1, 200.0, true, "BWh"));
        var droughts = await view.GetRegionsInDroughtAsync(100);
        Assert.Single(droughts);

        // Recovery from drought
        view.UpdateClimate(new ClimateData("r1", 100, 25.0, 0.6, 1000.0, false, "Cfa"));
        var recoveredDroughts = await view.GetRegionsInDroughtAsync(100);
        Assert.Empty(recoveredDroughts);
    }
}
