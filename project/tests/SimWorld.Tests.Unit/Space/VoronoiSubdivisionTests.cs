using System;
using System.Collections.Generic;
using System.Linq;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Core.Services.RegionSplitters;
using Xunit;

namespace SimWorld.Tests.Unit.Space;

/// <summary>
/// Unit tests for Voronoi subdivision implementations.
/// Tests RFC-008 hierarchical subdivision requirements.
/// </summary>
public class VoronoiSubdivisionTests
{
    private static readonly CanonicalTick TestTick = new(1000);

    private static Region CreateSquareRegion(string worldId, double size = 1000.0)
    {
        var vertices = new List<Point2>
        {
            new(0, 0),
            new(size, 0),
            new(size, size),
            new(0, size)
        };

        return new Region
        {
            Id = RegionId.Create(worldId, 0),
            WorldId = worldId,
            Level = 0,
            ParentId = null,
            ChildIds = Array.Empty<RegionId>(),
            NeighborIds = Array.Empty<RegionId>(),
            Site = new Point2(size / 2, size / 2),
            Vertices = vertices,
            Area = new CanonicalArea(size * size),
            VoronoiCellIds = null,
            FormedTick = TestTick,
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = RegionType.TectonicPlate,
            Biome = null,
            SchemaVersion = 1
        };
    }

    private static Region CreateTriangleRegion(string worldId, double size = 1000.0)
    {
        var vertices = new List<Point2>
        {
            new(0, 0),
            new(size, 0),
            new(size / 2, size * Math.Sqrt(3) / 2)
        };

        var area = (size * size * Math.Sqrt(3)) / 4;

        return new Region
        {
            Id = RegionId.Create(worldId, 0),
            WorldId = worldId,
            Level = 0,
            ParentId = null,
            ChildIds = Array.Empty<RegionId>(),
            NeighborIds = Array.Empty<RegionId>(),
            Site = new Point2(size / 2, size * Math.Sqrt(3) / 6),
            Vertices = vertices,
            Area = new CanonicalArea(area),
            VoronoiCellIds = null,
            FormedTick = TestTick,
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = RegionType.TectonicPlate,
            Biome = null,
            SchemaVersion = 1
        };
    }

    [Fact]
    public void NetTopologySuiteSubdivider_SubdivideSquare_CreatesValidChildren()
    {
        // Arrange
        var subdivider = new NetTopologySuiteVoronoiSubdivider();
        var parent = CreateSquareRegion("test_world");
        var targetChildCount = 4;
        var parameters = new SubdivisionParams
        {
            MinChildArea = 100.0,
            UseLloydRelaxation = false,
            LloydIterations = 0
        };
        var rng = new Random(42);

        // Act
        var result = subdivider.Subdivide(parent, targetChildCount, parameters, rng);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result.ChildRegions);
        Assert.True(result.ChildRegions.Count >= 1, "Should create at least one child region");

        foreach (var child in result.ChildRegions)
        {
            Assert.Equal(parent.WorldId, child.WorldId);
            Assert.Equal(parent.Level + 1, child.Level);
            Assert.Equal(parent.Id, child.ParentId);
            Assert.Equal(RegionStatus.Active, child.Status);
            Assert.True(child.Vertices.Count >= 3, "Child should have at least 3 vertices");
            Assert.True(child.Area.Value > 0, "Child area should be positive");

            // Validate polygon is CCW
            Assert.True(RegionPolygonValidator.IsCounterClockwise(child.Vertices),
                "Child polygon should be counter-clockwise");
        }

        // Verify parent was updated
        Assert.Equal(RegionStatus.Split, result.UpdatedParent.Status);
        Assert.NotEmpty(result.UpdatedParent.ChildIds);
    }

    [Fact]
    public void SpadeSubdivider_SubdivideSquare_CreatesValidChildren()
    {
        // Arrange
        var subdivider = new SpadeVoronoiSubdivider();
        var parent = CreateSquareRegion("test_world");
        var targetChildCount = 4;
        var parameters = new SubdivisionParams
        {
            MinChildArea = 100.0,
            UseLloydRelaxation = true,
            LloydIterations = 2
        };
        var rng = new Random(42);

        // Act
        var result = subdivider.Subdivide(parent, targetChildCount, parameters, rng);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result.ChildRegions);

        foreach (var child in result.ChildRegions)
        {
            Assert.Equal(parent.WorldId, child.WorldId);
            Assert.Equal(parent.Level + 1, child.Level);
            Assert.True(child.Vertices.Count >= 3);

            // Validate polygon meets RFC-008 invariants
            Assert.True(RegionPolygonValidator.IsCounterClockwise(child.Vertices));
        }
    }

    [Fact]
    public void Subdivider_RespectsMinChildArea()
    {
        // Arrange
        var subdivider = new NetTopologySuiteVoronoiSubdivider();
        var parent = CreateSquareRegion("test_world", 500.0); // 250,000 CLU² area
        var targetChildCount = 10;
        var minArea = 20000.0; // Each child should be at least 20,000 CLU²
        var parameters = new SubdivisionParams
        {
            MinChildArea = minArea,
            UseLloydRelaxation = false
        };
        var rng = new Random(42);

        // Act
        var result = subdivider.Subdivide(parent, targetChildCount, parameters, rng);

        // Assert
        foreach (var child in result.ChildRegions)
        {
            Assert.True(child.Area.Value >= minArea,
                $"Child area {child.Area.Value} should be at least {minArea}");
        }
    }

    [Fact]
    public void Subdivider_ChildrenCoverParentArea()
    {
        // Arrange
        var subdivider = new NetTopologySuiteVoronoiSubdivider();
        var parent = CreateSquareRegion("test_world", 1000.0);
        var targetChildCount = 4;
        var parameters = new SubdivisionParams
        {
            MinChildArea = 10.0, // Low threshold to avoid filtering
            UseLloydRelaxation = false
        };
        var rng = new Random(42);

        // Act
        var result = subdivider.Subdivide(parent, targetChildCount, parameters, rng);

        // Assert
        var totalChildArea = result.ChildRegions.Sum(c => c.Area.Value);

        // Children should cover most of parent area (allowing for some loss at edges)
        var parentArea = parent.Area.Value;
        var coverageRatio = totalChildArea / parentArea;

        Assert.True(coverageRatio >= 0.9,
            $"Children should cover at least 90% of parent area. Actual: {coverageRatio:P2}");
    }

    [Fact]
    public void Subdivider_CreatesVoronoiMappings()
    {
        // Arrange
        var subdivider = new NetTopologySuiteVoronoiSubdivider();
        var parent = CreateSquareRegion("test_world");
        var targetChildCount = 4;
        var parameters = new SubdivisionParams();
        var rng = new Random(42);

        // Act
        var result = subdivider.Subdivide(parent, targetChildCount, parameters, rng);

        // Assert
        Assert.NotNull(result.VoronoiMappings);
        Assert.Equal(result.ChildRegions.Count, result.VoronoiMappings.Count);

        foreach (var mapping in result.VoronoiMappings)
        {
            Assert.NotEmpty(mapping.VoronoiCellIds);
            Assert.Equal(parent.FormedTick, mapping.VersionTick);
        }
    }

    [Fact]
    public void Subdivider_DeterminesCorrectChildType()
    {
        // Arrange
        var subdivider = new NetTopologySuiteVoronoiSubdivider();
        var parameters = new SubdivisionParams();
        var rng = new Random(42);

        // Test L0 -> L1 (TectonicPlate -> Realm)
        var l0Parent = CreateSquareRegion("test_world") with { Type = RegionType.TectonicPlate };
        var l0Result = subdivider.Subdivide(l0Parent, 2, parameters, rng);
        Assert.All(l0Result.ChildRegions, c => Assert.Equal(RegionType.Realm, c.Type));

        // Test L1 -> L2 (Realm -> Province)
        var l1Parent = CreateSquareRegion("test_world") with
        {
            Level = 1,
            Type = RegionType.Realm
        };
        var l1Result = subdivider.Subdivide(l1Parent, 2, parameters, rng);
        Assert.All(l1Result.ChildRegions, c => Assert.Equal(RegionType.Province, c.Type));
    }

    [Fact]
    public void Subdivider_ThrowsOnNullParent()
    {
        var subdivider = new NetTopologySuiteVoronoiSubdivider();
        var parameters = new SubdivisionParams();
        var rng = new Random(42);

        Assert.Throws<ArgumentNullException>(() =>
            subdivider.Subdivide(null!, 4, parameters, rng));
    }

    [Fact]
    public void Subdivider_ThrowsOnInvalidChildCount()
    {
        var subdivider = new NetTopologySuiteVoronoiSubdivider();
        var parent = CreateSquareRegion("test_world");
        var parameters = new SubdivisionParams();
        var rng = new Random(42);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            subdivider.Subdivide(parent, 0, parameters, rng));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            subdivider.Subdivide(parent, -1, parameters, rng));
    }

    [Fact]
    public void Subdivider_ThrowsOnDegeneratePolygon()
    {
        var subdivider = new NetTopologySuiteVoronoiSubdivider();
        var parameters = new SubdivisionParams();
        var rng = new Random(42);

        // Create region with only 2 vertices (degenerate)
        var degenerateRegion = new Region
        {
            Id = RegionId.Create("test", 0),
            WorldId = "test",
            Level = 0,
            ParentId = null,
            Site = new Point2(0, 0),
            Vertices = new List<Point2> { new(0, 0), new(1, 1) }, // Only 2 vertices
            Area = new CanonicalArea(0),
            FormedTick = TestTick,
            Status = RegionStatus.Active,
            Type = RegionType.TectonicPlate,
            SchemaVersion = 1
        };

        Assert.Throws<InvalidOperationException>(() =>
            subdivider.Subdivide(degenerateRegion, 4, parameters, rng));
    }

    [Fact]
    public void Subdivider_HandlesTriangularRegion()
    {
        // Arrange
        var subdivider = new NetTopologySuiteVoronoiSubdivider();
        var parent = CreateTriangleRegion("test_world", 1000.0);
        var targetChildCount = 3;
        var parameters = new SubdivisionParams
        {
            MinChildArea = 10.0
        };
        var rng = new Random(42);

        // Act
        var result = subdivider.Subdivide(parent, targetChildCount, parameters, rng);

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result.ChildRegions);

        foreach (var child in result.ChildRegions)
        {
            Assert.True(RegionPolygonValidator.IsCounterClockwise(child.Vertices));
        }
    }

    [Fact]
    public void Subdivider_IsReproducibleWithSameSeed()
    {
        // Arrange
        var subdivider = new NetTopologySuiteVoronoiSubdivider();
        var parent = CreateSquareRegion("test_world");
        var targetChildCount = 4;
        var parameters = new SubdivisionParams();

        // Act - subdivide twice with same seed
        var result1 = subdivider.Subdivide(parent, targetChildCount, parameters, new Random(12345));
        var result2 = subdivider.Subdivide(parent, targetChildCount, parameters, new Random(12345));

        // Assert - results should be identical
        Assert.Equal(result1.ChildRegions.Count, result2.ChildRegions.Count);

        for (int i = 0; i < result1.ChildRegions.Count; i++)
        {
            var c1 = result1.ChildRegions[i];
            var c2 = result2.ChildRegions[i];

            Assert.Equal(c1.Site.X, c2.Site.X, precision: 6);
            Assert.Equal(c1.Site.Y, c2.Site.Y, precision: 6);
            Assert.Equal(c1.Area.Value, c2.Area.Value, precision: 1);
        }
    }
}
