using System;
using System.Collections.Generic;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Core.Services;
using Xunit;

namespace SimWorld.Tests.Unit.Services;

public sealed class RegionMergerTests
{
    [Fact]
    public void Merge_Throws_WhenMergedPolygonBelowMinArea()
    {
        // Arrange: two tiny regions whose combined bounding box is below MinAreaClu2
        var smallVertices = new List<Point2>
        {
            new(0, 0),
            new(1, 0),
            new(1, 1),
            new(0, 1)
        };

        var region1 = new Region
        {
            Id = new RegionId("region_1"),
            WorldId = "world_1",
            Level = 0,
            ParentId = null,
            ChildIds = new List<RegionId>(),
            NeighborIds = new List<RegionId>(),
            Site = new Point2(0.5, 0.5),
            Vertices = smallVertices,
            Area = new CanonicalArea(1.0),
            VoronoiCellIds = null,
            FormedTick = new CanonicalTick(0),
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = RegionType.Province,
            Biome = null,
            SchemaVersion = 1
        };

        var region2 = region1 with { Id = new RegionId("region_2") };

        var merger = new RegionMerger();

        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(() =>
            merger.Merge(new List<Region> { region1, region2 }, new RegionId("merged"), "test"));

        Assert.Contains("invalid polygon", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
