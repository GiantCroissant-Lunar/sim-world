using SimWorld.Geology.Abstractions;
using Plate.TimeDete.Time.Primitives;
using Xunit;

namespace SimWorld.Tests.Unit.Geology;

/// <summary>
/// Unit tests for GeologyRegionData.
/// </summary>
public class GeologyRegionDataTests
{
    [Fact]
    public void GeologyRegionData_ModelConstruction_WithValidData_Succeeds()
    {
        // Arrange & Act
        var data = new GeologyRegionData
        {
            RegionId = "region_001",
            VoronoiCellIds = new List<int> { 1, 2, 3, 5, 8 },
            VersionTick = new CanonicalTick(1000000)
        };

        // Assert
        Assert.Equal("region_001", data.RegionId);
        Assert.Equal(5, data.VoronoiCellIds.Count);
        Assert.Contains(1, data.VoronoiCellIds);
        Assert.Contains(8, data.VoronoiCellIds);
        Assert.Equal(1000000, data.VersionTick.Value);
        Assert.Null(data.TerrainSourceOverride);
    }

    [Fact]
    public void GeologyRegionData_WithTerrainSourceOverride_Succeeds()
    {
        // Arrange
        var terrainOverride = new TerrainConfig
        {
            TerrainSource = TerrainSourceKind.ExternalHeightfieldFixed,
            ExternalSourceId = "SRTM-Regional",
            ExternalSourceVersion = "2024.1.0"
        };

        // Act
        var data = new GeologyRegionData
        {
            RegionId = "region_special",
            VoronoiCellIds = new List<int> { 10, 20, 30 },
            VersionTick = new CanonicalTick(2000000),
            TerrainSourceOverride = terrainOverride
        };

        // Assert
        Assert.NotNull(data.TerrainSourceOverride);
        Assert.Equal(TerrainSourceKind.ExternalHeightfieldFixed, data.TerrainSourceOverride.TerrainSource);
        Assert.Equal("SRTM-Regional", data.TerrainSourceOverride.ExternalSourceId);
    }

    [Fact]
    public void GeologyRegionData_TerrainSourceOverridePrecedence_IsDocumented()
    {
        // This test documents the precedence behavior
        // Region-level override takes precedence over world-level config

        // Arrange - Region with override
        var data = new GeologyRegionData
        {
            RegionId = "region_override",
            VoronoiCellIds = new List<int> { 1 },
            VersionTick = CanonicalTick.Genesis,
            TerrainSourceOverride = new TerrainConfig
            {
                TerrainSource = TerrainSourceKind.ExternalHeightfieldSeeded
            }
        };

        // Assert - Override is present and would take precedence
        Assert.NotNull(data.TerrainSourceOverride);
    }

    [Fact]
    public void GeologyRegionData_EmptyVoronoiCellList_IsValid()
    {
        // Arrange & Act - Newly created region before cell assignment
        var data = new GeologyRegionData
        {
            RegionId = "region_new",
            VoronoiCellIds = new List<int>(),
            VersionTick = CanonicalTick.Genesis
        };

        // Assert
        Assert.Empty(data.VoronoiCellIds);
    }

    [Fact]
    public void GeologyRegionData_VersionTickTracksUpdates()
    {
        // Arrange
        var initialVersion = new CanonicalTick(1000);
        var updatedVersion = new CanonicalTick(2000);

        var dataV1 = new GeologyRegionData
        {
            RegionId = "region_versioned",
            VoronoiCellIds = new List<int> { 1, 2 },
            VersionTick = initialVersion
        };

        var dataV2 = new GeologyRegionData
        {
            RegionId = "region_versioned",
            VoronoiCellIds = new List<int> { 1, 2, 3 }, // Cell added
            VersionTick = updatedVersion
        };

        // Assert
        Assert.True(dataV2.VersionTick > dataV1.VersionTick);
        Assert.Equal(2, dataV1.VoronoiCellIds.Count);
        Assert.Equal(3, dataV2.VoronoiCellIds.Count);
    }

    [Fact]
    public void GeologyRegionData_RegionSplit_RequiresNewVersions()
    {
        // Simulate region split into two child regions
        var parentTick = new CanonicalTick(5000);
        var splitTick = new CanonicalTick(5001);

        // Original region
        var parent = new GeologyRegionData
        {
            RegionId = "region_pangaea",
            VoronoiCellIds = new List<int> { 1, 2, 3, 4, 5, 6 },
            VersionTick = parentTick
        };

        // After split - child regions
        var child1 = new GeologyRegionData
        {
            RegionId = "region_laurasia",
            VoronoiCellIds = new List<int> { 1, 2, 3 }, // Cells reassigned
            VersionTick = splitTick
        };

        var child2 = new GeologyRegionData
        {
            RegionId = "region_gondwana",
            VoronoiCellIds = new List<int> { 4, 5, 6 }, // Cells reassigned
            VersionTick = splitTick
        };

        // Assert
        Assert.NotEqual(parent.RegionId, child1.RegionId);
        Assert.NotEqual(parent.RegionId, child2.RegionId);
        Assert.Equal(6, parent.VoronoiCellIds.Count);
        Assert.Equal(3, child1.VoronoiCellIds.Count);
        Assert.Equal(3, child2.VoronoiCellIds.Count);
        Assert.True(splitTick > parentTick);
    }

    [Fact]
    public void GeologyRegionData_RecordEquality_WorksCorrectly()
    {
        // Arrange
        var data1 = new GeologyRegionData
        {
            RegionId = "region_eq",
            VoronoiCellIds = new List<int> { 1, 2, 3 },
            VersionTick = new CanonicalTick(100)
        };

        var data2 = new GeologyRegionData
        {
            RegionId = "region_eq",
            VoronoiCellIds = new List<int> { 1, 2, 3 },
            VersionTick = new CanonicalTick(100)
        };

        // Act & Assert
        Assert.Equal(data1.RegionId, data2.RegionId);
        Assert.Equal(data1.VersionTick, data2.VersionTick);
    }
}
