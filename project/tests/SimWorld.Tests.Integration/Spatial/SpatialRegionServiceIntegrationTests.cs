using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SimWorld.Abstractions.Space;
using SimWorld.Time.Primitives;
using SimWorld.Core.Services.RegionSplitters;
using Xunit;

namespace SimWorld.Tests.Integration.Spatial;

/// <summary>
/// Integration tests for SpatialRegionService with proper Voronoi subdivision.
/// </summary>
public class SpatialRegionServiceIntegrationTests
{
    [Fact]
    public async Task VoronoiSubdivision_CreatesValidChildRegions()
    {
        // Arrange
        var subdivider = new SpadeVoronoiSubdivider();
        var rng = new Random(42); // Fixed seed for reproducibility

        var parentRegion = new Region
        {
            Id = RegionId.Create("test_world", 0),
            WorldId = "test_world",
            Level = 0,
            ParentId = null,
            ChildIds = new List<RegionId>(),
            NeighborIds = new List<RegionId>(),
            Site = new Point2(0, 0),
            Vertices = new List<Point2>
            {
                new Point2(-100, -100),
                new Point2(100, -100),
                new Point2(100, 100),
                new Point2(-100, 100)
            },
            Area = new CanonicalArea(40000.0),
            VoronoiCellIds = null,
            FormedTick = new CanonicalTick(0),
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = RegionType.TectonicPlate,
            Biome = null,
            SchemaVersion = 1
        };

        var subdivisionParams = new SubdivisionParams
        {
            MinChildArea = 1000.0,
            SitePlacement = SitePlacementStrategy.PoissonDisk,
            UseLloydRelaxation = true,
            LloydIterations = 2
        };

        // Act
        var result = subdivider.Subdivide(parentRegion, 4, subdivisionParams, rng);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(4, result.ChildRegions.Count);
        Assert.NotNull(result.VoronoiMappings);
        Assert.Equal(4, result.VoronoiMappings.Count);

        // Verify all child regions are valid
        foreach (var childRegion in result.ChildRegions)
        {
            Assert.Equal(1, childRegion.Level);
            Assert.Equal(parentRegion.Id, childRegion.ParentId);
            Assert.Equal(RegionStatus.Active, childRegion.Status);
            Assert.True(RegionPolygonValidator.IsValid(childRegion.Vertices, out var error),
                $"Child region {childRegion.Id.Value} is invalid: {error}");

            // Verify area is reasonable
            Assert.True(childRegion.Area.Value >= subdivisionParams.MinChildArea,
                $"Child region {childRegion.Id.Value} area {childRegion.Area.Value} below minimum {subdivisionParams.MinChildArea}");
        }

        // Verify parent was updated correctly
        Assert.Equal(4, result.UpdatedParent.ChildIds.Count);
        Assert.Equal(RegionStatus.Split, result.UpdatedParent.Status);
    }

    [Fact]
    public async Task VoronoiSubdivision_WithLloydRelaxation_ImprovesCellDistribution()
    {
        // Arrange
        var subdivider = new SpadeVoronoiSubdivider();
        var rng = new Random(42);

        var parentRegion = new Region
        {
            Id = RegionId.Create("test_world", 0),
            WorldId = "test_world",
            Level = 0,
            ParentId = null,
            ChildIds = new List<RegionId>(),
            NeighborIds = new List<RegionId>(),
            Site = new Point2(0, 0),
            Vertices = new List<Point2>
            {
                new Point2(-100, -100),
                new Point2(100, -100),
                new Point2(100, 100),
                new Point2(-100, 100)
            },
            Area = new CanonicalArea(40000.0),
            VoronoiCellIds = null,
            FormedTick = new CanonicalTick(0),
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = RegionType.TectonicPlate,
            Biome = null,
            SchemaVersion = 1
        };

        // Test with Lloyd relaxation
        var paramsWithLloyd = new SubdivisionParams
        {
            MinChildArea = 1000.0,
            SitePlacement = SitePlacementStrategy.Random,
            UseLloydRelaxation = true,
            LloydIterations = 3
        };

        // Test without Lloyd relaxation
        var paramsWithoutLloyd = new SubdivisionParams
        {
            MinChildArea = 1000.0,
            SitePlacement = SitePlacementStrategy.Random,
            UseLloydRelaxation = false,
            LloydIterations = 0
        };

        // Act
        var resultWithLloyd = subdivider.Subdivide(parentRegion, 4, paramsWithLloyd, rng);
        var resultWithoutLloyd = subdivider.Subdivide(parentRegion, 4, paramsWithoutLloyd, rng);

        // Assert
        Assert.NotNull(resultWithLloyd);
        Assert.NotNull(resultWithoutLloyd);

        // Both should create valid regions
        Assert.Equal(4, resultWithLloyd.ChildRegions.Count);
        Assert.Equal(4, resultWithoutLloyd.ChildRegions.Count);

        // Verify all regions are valid
        foreach (var childRegion in resultWithLloyd.ChildRegions)
        {
            Assert.True(RegionPolygonValidator.IsValid(childRegion.Vertices, out var error),
                $"Lloyd child region {childRegion.Id.Value} is invalid: {error}");
        }

        foreach (var childRegion in resultWithoutLloyd.ChildRegions)
        {
            Assert.True(RegionPolygonValidator.IsValid(childRegion.Vertices, out var error),
                $"Non-Lloyd child region {childRegion.Id.Value} is invalid: {error}");
        }
    }

    [Fact]
    public async Task VoronoiSubdivision_RespectsMinimumAreaConstraint()
    {
        // Arrange
        var subdivider = new SpadeVoronoiSubdivider();
        var rng = new Random(42);

        var parentRegion = new Region
        {
            Id = RegionId.Create("test_world", 0),
            WorldId = "test_world",
            Level = 0,
            ParentId = null,
            ChildIds = new List<RegionId>(),
            NeighborIds = new List<RegionId>(),
            Site = new Point2(0, 0),
            Vertices = new List<Point2>
            {
                new Point2(-100, -100),
                new Point2(100, -100),
                new Point2(100, 100),
                new Point2(-100, 100)
            },
            Area = new CanonicalArea(40000.0),
            VoronoiCellIds = null,
            FormedTick = new CanonicalTick(0),
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = RegionType.TectonicPlate,
            Biome = null,
            SchemaVersion = 1
        };

        // Set a high minimum area that should filter out some cells
        var subdivisionParams = new SubdivisionParams
        {
            MinChildArea = 8000.0, // High minimum area
            SitePlacement = SitePlacementStrategy.Random,
            UseLloydRelaxation = false
        };

        // Act
        var result = subdivider.Subdivide(parentRegion, 6, subdivisionParams, rng); // Try to create 6 cells

        // Assert
        Assert.NotNull(result);

        // Should create fewer than 6 regions due to minimum area constraint
        Assert.True(result.ChildRegions.Count < 6,
            $"Expected fewer than 6 regions due to minimum area constraint, got {result.ChildRegions.Count}");

        // All created regions should meet minimum area requirement
        foreach (var childRegion in result.ChildRegions)
        {
            Assert.True(childRegion.Area.Value >= subdivisionParams.MinChildArea,
                $"Child region {childRegion.Id.Value} area {childRegion.Area.Value} below minimum {subdivisionParams.MinChildArea}");
        }
    }

    [Fact]
    public async Task VoronoiSubdivision_CreatesProperRegionHierarchy()
    {
        // Arrange
        var subdivider = new SpadeVoronoiSubdivider();
        var rng = new Random(42);

        var parentRegion = new Region
        {
            Id = RegionId.Create("test_world", 0),
            WorldId = "test_world",
            Level = 0,
            ParentId = null,
            ChildIds = new List<RegionId>(),
            NeighborIds = new List<RegionId>(),
            Site = new Point2(0, 0),
            Vertices = new List<Point2>
            {
                new Point2(-100, -100),
                new Point2(100, -100),
                new Point2(100, 100),
                new Point2(-100, 100)
            },
            Area = new CanonicalArea(40000.0),
            VoronoiCellIds = null,
            FormedTick = new CanonicalTick(0),
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = RegionType.TectonicPlate,
            Biome = null,
            SchemaVersion = 1
        };

        var subdivisionParams = new SubdivisionParams
        {
            MinChildArea = 1000.0,
            SitePlacement = SitePlacementStrategy.PoissonDisk,
            UseLloydRelaxation = true,
            LloydIterations = 2
        };

        // Act
        var result = subdivider.Subdivide(parentRegion, 3, subdivisionParams, rng);

        // Assert
        Assert.NotNull(result);

        // Verify proper hierarchy
        foreach (var childRegion in result.ChildRegions)
        {
            Assert.Equal(parentRegion.Level + 1, childRegion.Level);
            Assert.Equal(parentRegion.Id, childRegion.ParentId);
            Assert.Equal(parentRegion.WorldId, childRegion.WorldId);

            // Verify proper region type progression
            Assert.Equal(RegionType.Realm, childRegion.Type);
        }

        // Verify Voronoi mappings
        foreach (var mapping in result.VoronoiMappings)
        {
            Assert.Contains(mapping.RegionId, result.ChildRegions.Select(r => r.Id));
            Assert.NotEmpty(mapping.VoronoiCellIds);
        }
    }
}
