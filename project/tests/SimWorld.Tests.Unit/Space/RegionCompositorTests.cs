using System;
using SimWorld.Abstractions;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using Xunit;

namespace SimWorld.Tests.Unit.Space;

public class RegionCompositorTests
{
    [Fact]
    public void IsHoleType_ReturnsTrueForWatershed()
    {
        Assert.True(RegionCompositor.IsHoleType(RegionType.Watershed));
    }

    [Fact]
    public void IsHoleType_ReturnsFalseForNonHoleTypes()
    {
        Assert.False(RegionCompositor.IsHoleType(RegionType.Realm));
        Assert.False(RegionCompositor.IsHoleType(RegionType.Province));
        Assert.False(RegionCompositor.IsHoleType(RegionType.TectonicPlate));
        Assert.False(RegionCompositor.IsHoleType(RegionType.VoronoiCell));
    }

    [Fact]
    public void GetHoleVerticesForRendering_ReversesCcwPolygon()
    {
        var ccwVertices = new[]
        {
            new Point2(0, 0),
            new Point2(10, 0),
            new Point2(10, 10),
            new Point2(0, 10)
        };

        var holeRegion = CreateRegion("hole_1", ccwVertices, RegionType.Watershed);

        var holeVertices = RegionCompositor.GetHoleVerticesForRendering(holeRegion);

        // Should be reversed (CW) for hole rendering
        Assert.Equal(4, holeVertices.Count);
        Assert.Equal(new Point2(0, 10), holeVertices[0]);
        Assert.Equal(new Point2(10, 10), holeVertices[1]);
        Assert.Equal(new Point2(10, 0), holeVertices[2]);
        Assert.Equal(new Point2(0, 0), holeVertices[3]);
    }

    [Fact]
    public void GetHoleVerticesForRendering_PreservesCwPolygon()
    {
        // Already CW (clockwise) polygon
        var cwVertices = new[]
        {
            new Point2(0, 0),
            new Point2(0, 10),
            new Point2(10, 10),
            new Point2(10, 0)
        };

        var holeRegion = CreateRegion("hole_1", cwVertices, RegionType.Watershed);

        var holeVertices = RegionCompositor.GetHoleVerticesForRendering(holeRegion);

        // Should preserve CW order
        Assert.Equal(cwVertices, holeVertices);
    }

    [Fact]
    public void GetHoleVerticesForRendering_ThrowsOnNull()
    {
        Assert.Throws<ArgumentNullException>(() => RegionCompositor.GetHoleVerticesForRendering(null!));
    }

    private static Region CreateRegion(string id, Point2[] vertices, RegionType type)
    {
        return new Region
        {
            Id = new RegionId(id),
            WorldId = "test_world",
            Level = 0,
            ParentId = null,
            ChildIds = Array.Empty<RegionId>(),
            NeighborIds = Array.Empty<RegionId>(),
            Site = new Point2(5, 5),
            Vertices = vertices,
            Area = new CanonicalArea(100),
            VoronoiCellIds = null,
            FormedTick = new CanonicalTick(0),
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = type,
            Biome = null,
            SchemaVersion = 1
        };
    }
}
