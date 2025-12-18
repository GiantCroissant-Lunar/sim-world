using SimWorld.Abstractions.Ecs;
using SimWorld.Ecs.Views;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs.Views;

/// <summary>
/// Tests for InMemoryRegionTopologyView.
/// </summary>
public sealed class InMemoryRegionTopologyViewTests
{
    [Fact]
    public async Task GetRegionAsync_ReturnsNull_WhenRegionNotFound()
    {
        // Arrange
        var view = new InMemoryRegionTopologyView();

        // Act
        var result = await view.GetRegionAsync("nonexistent");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetRegionAsync_ReturnsRegion_WhenExists()
    {
        // Arrange
        var view = new InMemoryRegionTopologyView();
        var region = new RegionView("r1", "Test Region", "Forest", 500.0, 1000.0, 45.0, -122.0, null);
        view.UpsertRegion(region);

        // Act
        var result = await view.GetRegionAsync("r1");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("r1", result.Id);
        Assert.Equal("Test Region", result.Name);
        Assert.Equal("Forest", result.Biome);
    }

    [Fact]
    public async Task GetNeighborsAsync_ReturnsEmptyList_WhenNoNeighbors()
    {
        // Arrange
        var view = new InMemoryRegionTopologyView();
        view.UpsertRegion(new RegionView("r1", "Region 1", "Forest", 500, 1000, 45, -122, null));

        // Act
        var result = await view.GetNeighborsAsync("r1");

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetNeighborsAsync_ReturnsNeighbors_WhenSet()
    {
        // Arrange
        var view = new InMemoryRegionTopologyView();
        view.UpsertRegion(new RegionView("r1", "Region 1", "Forest", 500, 1000, 45, -122, null));
        view.UpsertRegion(new RegionView("r2", "Region 2", "Desert", 300, 1500, 44, -121, null));
        view.UpsertRegion(new RegionView("r3", "Region 3", "Mountain", 2000, 800, 46, -123, null));
        view.SetNeighbors("r1", new[] { "r2", "r3" });

        // Act
        var result = await view.GetNeighborsAsync("r1");

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Contains(result, r => r.Id == "r2");
        Assert.Contains(result, r => r.Id == "r3");
    }

    [Fact]
    public async Task GetRegionsByBiomeAsync_ReturnsEmptyList_WhenNoBiomeMatch()
    {
        // Arrange
        var view = new InMemoryRegionTopologyView();
        view.UpsertRegion(new RegionView("r1", "Region 1", "Forest", 500, 1000, 45, -122, null));

        // Act
        var result = await view.GetRegionsByBiomeAsync("Desert");

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetRegionsByBiomeAsync_ReturnsRegions_WhenBiomeMatches()
    {
        // Arrange
        var view = new InMemoryRegionTopologyView();
        view.UpsertRegion(new RegionView("r1", "Region 1", "Forest", 500, 1000, 45, -122, null));
        view.UpsertRegion(new RegionView("r2", "Region 2", "Forest", 600, 1200, 44, -121, null));
        view.UpsertRegion(new RegionView("r3", "Region 3", "Desert", 300, 1500, 43, -120, null));

        // Act
        var result = await view.GetRegionsByBiomeAsync("Forest");

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Contains(result, r => r.Id == "r1");
        Assert.Contains(result, r => r.Id == "r2");
    }

    [Fact]
    public async Task GetAllRegionsAsync_ReturnsAllRegions()
    {
        // Arrange
        var view = new InMemoryRegionTopologyView();
        view.UpsertRegion(new RegionView("r1", "Region 1", "Forest", 500, 1000, 45, -122, null));
        view.UpsertRegion(new RegionView("r2", "Region 2", "Desert", 300, 1500, 44, -121, null));
        view.UpsertRegion(new RegionView("r3", "Region 3", "Mountain", 2000, 800, 46, -123, null));

        // Act
        var result = await view.GetAllRegionsAsync();

        // Assert
        Assert.Equal(3, result.Count);
    }

    [Fact]
    public void UpsertRegion_UpdatesExistingRegion()
    {
        // Arrange
        var view = new InMemoryRegionTopologyView();
        view.UpsertRegion(new RegionView("r1", "Region 1", "Forest", 500, 1000, 45, -122, null));

        // Act
        view.UpsertRegion(new RegionView("r1", "Updated Region", "Desert", 300, 1500, 44, -121, null));

        // Assert
        Assert.Equal(1, view.Count);
    }

    [Fact]
    public async Task UpsertRegion_UpdatesBiomeIndex_WhenBiomeChanges()
    {
        // Arrange
        var view = new InMemoryRegionTopologyView();
        view.UpsertRegion(new RegionView("r1", "Region 1", "Forest", 500, 1000, 45, -122, null));

        // Act
        view.UpsertRegion(new RegionView("r1", "Region 1", "Desert", 500, 1000, 45, -122, null));

        // Assert
        var forestRegions = await view.GetRegionsByBiomeAsync("Forest");
        var desertRegions = await view.GetRegionsByBiomeAsync("Desert");

        Assert.Empty(forestRegions);
        Assert.Single(desertRegions);
    }

    [Fact]
    public void RemoveRegion_ReturnsTrue_WhenRegionExists()
    {
        // Arrange
        var view = new InMemoryRegionTopologyView();
        view.UpsertRegion(new RegionView("r1", "Region 1", "Forest", 500, 1000, 45, -122, null));

        // Act
        var result = view.RemoveRegion("r1");

        // Assert
        Assert.True(result);
        Assert.Equal(0, view.Count);
    }

    [Fact]
    public void RemoveRegion_ReturnsFalse_WhenRegionNotFound()
    {
        // Arrange
        var view = new InMemoryRegionTopologyView();

        // Act
        var result = view.RemoveRegion("nonexistent");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task AddNeighborRelationship_CreatessBidirectionalRelationship()
    {
        // Arrange
        var view = new InMemoryRegionTopologyView();
        view.UpsertRegion(new RegionView("r1", "Region 1", "Forest", 500, 1000, 45, -122, null));
        view.UpsertRegion(new RegionView("r2", "Region 2", "Desert", 300, 1500, 44, -121, null));

        // Act
        view.AddNeighborRelationship("r1", "r2");

        // Assert - Both directions work
        var r1Neighbors = await view.GetNeighborsAsync("r1");
        var r2Neighbors = await view.GetNeighborsAsync("r2");

        Assert.Single(r1Neighbors);
        Assert.Single(r2Neighbors);
        Assert.Equal("r2", r1Neighbors[0].Id);
        Assert.Equal("r1", r2Neighbors[0].Id);
    }

    [Fact]
    public void Clear_RemovesAllData()
    {
        // Arrange
        var view = new InMemoryRegionTopologyView();
        view.UpsertRegion(new RegionView("r1", "Region 1", "Forest", 500, 1000, 45, -122, null));
        view.UpsertRegion(new RegionView("r2", "Region 2", "Desert", 300, 1500, 44, -121, null));
        view.AddNeighborRelationship("r1", "r2");

        // Act
        view.Clear();

        // Assert
        Assert.Equal(0, view.Count);
    }
}
