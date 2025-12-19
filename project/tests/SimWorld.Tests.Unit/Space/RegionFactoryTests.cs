using System;
using System.Collections.Generic;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Core.Services;
using Xunit;

namespace SimWorld.Tests.Unit.Space;

/// <summary>
/// Unit tests for RegionFactory.
/// Tests RFC-008 §10.4 workflow for importing hierarchical Voronoi cells.
/// </summary>
public class RegionFactoryTests
{
    private static readonly CanonicalTick TestTick = new(1000);
    private readonly RegionFactory _factory = new();

    [Fact]
    public void CreateFromVoronoiCell_CreatesValidRegion()
    {
        // Arrange
        var worldId = "test_world";
        var hierarchicalId = "0.3.2";
        var site = new Point2(500, 500);
        var vertices = new List<Point2>
        {
            new(0, 0),
            new(1000, 0),
            new(1000, 1000),
            new(0, 1000)
        };

        // Act
        var region = _factory.CreateFromVoronoiCell(
            worldId, hierarchicalId, site, vertices, null, TestTick);

        // Assert
        Assert.Equal(worldId, region.WorldId);
        Assert.Equal(2, region.Level); // "0.3.2" has 3 parts, so level 2
        Assert.Equal(site, region.Site);
        Assert.Equal(RegionStatus.Active, region.Status);
        Assert.Equal(RegionType.Province, region.Type); // Level 2 = Province
        Assert.True(region.Area.Value > 0);
    }

    [Fact]
    public void CreateFromVoronoiCell_EnsuresCounterClockwise()
    {
        // Arrange - clockwise vertices
        var vertices = new List<Point2>
        {
            new(0, 0),
            new(0, 1000),
            new(1000, 1000),
            new(1000, 0)
        };

        // Act
        var region = _factory.CreateFromVoronoiCell(
            "test", "0", new Point2(500, 500), vertices, null, TestTick);

        // Assert - should be converted to CCW
        Assert.True(RegionPolygonValidator.IsCounterClockwise(region.Vertices));
    }

    [Fact]
    public void CreateFromVoronoiCell_SetsCorrectRegionType()
    {
        var testCases = new[]
        {
            ("0", RegionType.TectonicPlate),      // Level 0
            ("0.1", RegionType.Realm),            // Level 1
            ("0.1.2", RegionType.Province),       // Level 2
            ("0.1.2.3", RegionType.District),     // Level 3+
            ("0.1.2.3.4", RegionType.District)    // Level 4+
        };

        var vertices = new List<Point2>
        {
            new(0, 0), new(1000, 0), new(1000, 1000), new(0, 1000)
        };

        foreach (var (hierarchicalId, expectedType) in testCases)
        {
            var region = _factory.CreateFromVoronoiCell(
                "test", hierarchicalId, new Point2(500, 500), vertices, null, TestTick);

            Assert.Equal(expectedType, region.Type);
        }
    }

    [Fact]
    public void CreateFromVoronoiCell_ThrowsOnInvalidInput()
    {
        var vertices = new List<Point2>
        {
            new(0, 0), new(1000, 0), new(1000, 1000), new(0, 1000)
        };

        // Null world ID
        Assert.Throws<ArgumentException>(() =>
            _factory.CreateFromVoronoiCell(null!, "0", new Point2(0, 0), vertices, null, TestTick));

        // Empty world ID
        Assert.Throws<ArgumentException>(() =>
            _factory.CreateFromVoronoiCell("", "0", new Point2(0, 0), vertices, null, TestTick));

        // Null hierarchical ID
        Assert.Throws<ArgumentException>(() =>
            _factory.CreateFromVoronoiCell("test", null!, new Point2(0, 0), vertices, null, TestTick));

        // Too few vertices
        Assert.Throws<ArgumentException>(() =>
            _factory.CreateFromVoronoiCell("test", "0", new Point2(0, 0),
                new List<Point2> { new(0, 0), new(1, 1) }, null, TestTick));
    }

    [Fact]
    public void ImportLevel_ImportsMultipleCells()
    {
        // Arrange
        var cells = new List<HierarchicalVoronoiCell>
        {
            new()
            {
                HierarchicalId = "0",
                Level = 0,
                Site = new Point2(250, 500),
                Vertices = new List<Point2>
                {
                    new(0, 0), new(500, 0), new(500, 1000), new(0, 1000)
                }
            },
            new()
            {
                HierarchicalId = "1",
                Level = 0,
                Site = new Point2(750, 500),
                Vertices = new List<Point2>
                {
                    new(500, 0), new(1000, 0), new(1000, 1000), new(500, 1000)
                }
            }
        };

        // Act
        var regions = _factory.ImportLevel("test_world", 0, cells, TestTick);

        // Assert
        Assert.Equal(2, regions.Count);
        Assert.All(regions, r => Assert.Equal(0, r.Level));
        Assert.All(regions, r => Assert.Equal(RegionType.TectonicPlate, r.Type));
    }

    [Fact]
    public void ImportLevel_BuildsNeighborRelationships()
    {
        // Arrange - two adjacent regions sharing an edge
        var cells = new List<HierarchicalVoronoiCell>
        {
            new()
            {
                HierarchicalId = "0",
                Level = 0,
                Site = new Point2(250, 500),
                Vertices = new List<Point2>
                {
                    new(0, 0), new(500, 0), new(500, 1000), new(0, 1000)
                }
            },
            new()
            {
                HierarchicalId = "1",
                Level = 0,
                Site = new Point2(750, 500),
                Vertices = new List<Point2>
                {
                    new(500, 0), new(1000, 0), new(1000, 1000), new(500, 1000)
                }
            }
        };

        // Act
        var regions = _factory.ImportLevel("test_world", 0, cells, TestTick);

        // Assert - regions should be neighbors (they share edge at x=500)
        Assert.Equal(2, regions.Count);

        var region0 = regions[0];
        var region1 = regions[1];

        Assert.Contains(region1.Id, region0.NeighborIds);
        Assert.Contains(region0.Id, region1.NeighborIds);
    }

    [Fact]
    public void ImportLevel_FiltersWrongLevel()
    {
        // Arrange - mix of levels
        var cells = new List<HierarchicalVoronoiCell>
        {
            new()
            {
                HierarchicalId = "0",
                Level = 0,
                Site = new Point2(500, 500),
                Vertices = new List<Point2>
                {
                    new(0, 0), new(1000, 0), new(1000, 1000), new(0, 1000)
                }
            },
            new()
            {
                HierarchicalId = "0.1",
                Level = 1,
                Site = new Point2(500, 500),
                Vertices = new List<Point2>
                {
                    new(0, 0), new(1000, 0), new(1000, 1000), new(0, 1000)
                }
            }
        };

        // Act - import only level 0
        var regions = _factory.ImportLevel("test_world", 0, cells, TestTick);

        // Assert
        Assert.Single(regions);
        Assert.Equal(0, regions[0].Level);
    }

    [Fact]
    public void CreateGridCell_CreatesValidGridCell()
    {
        // Arrange
        var worldId = "test_world";
        var gridCoord = (X: 5, Y: 10);
        var containingRegionId = RegionId.Create(worldId, 0);
        var cellSize = 10.0;

        // Act
        var gridCell = _factory.CreateGridCell(
            worldId, gridCoord, containingRegionId, cellSize, TestTick);

        // Assert
        Assert.Equal(worldId, gridCell.WorldId);
        Assert.Equal(3, gridCell.Level); // Grid cells are L3
        Assert.Equal(containingRegionId, gridCell.ParentId);
        Assert.Equal(RegionType.GridCell, gridCell.Type);
        Assert.Equal(RegionStatus.Active, gridCell.Status);

        // Check geometry
        Assert.Equal(4, gridCell.Vertices.Count);
        Assert.Equal(cellSize * cellSize, gridCell.Area.Value);

        // Check center
        Assert.Equal(55, gridCell.Site.X); // 5 * 10 + 5
        Assert.Equal(105, gridCell.Site.Y); // 10 * 10 + 5
    }

    [Fact]
    public void CreateGridCell_ThrowsOnInvalidInput()
    {
        var containingRegionId = RegionId.Create("test", 0);

        // Null world ID
        Assert.Throws<ArgumentException>(() =>
            _factory.CreateGridCell(null!, (0, 0), containingRegionId, 10.0, TestTick));

        // Zero cell size
        Assert.Throws<ArgumentException>(() =>
            _factory.CreateGridCell("test", (0, 0), containingRegionId, 0, TestTick));

        // Negative cell size
        Assert.Throws<ArgumentException>(() =>
            _factory.CreateGridCell("test", (0, 0), containingRegionId, -10, TestTick));
    }

    [Fact]
    public void CreateFromVoronoiCell_Throws_WhenPolygonBelowMinArea()
    {
        var vertices = new List<Point2>
        {
            new(0, 0),
            new(5, 0),
            new(5, 5),
            new(0, 5)
        };

        var ex = Assert.Throws<ArgumentException>(() =>
            _factory.CreateFromVoronoiCell("test", "0", new Point2(2.5, 2.5), vertices, null, TestTick));

        Assert.Contains("Polygon area", ex.Message);
    }
}
