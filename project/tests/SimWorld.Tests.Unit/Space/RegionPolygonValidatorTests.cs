using System;
using System.Text.Json;
using SimWorld.Abstractions;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using Xunit;

namespace SimWorld.Tests.Unit.Space;

public class RegionPolygonValidatorTests
{
    [Fact]
    public void IsValid_ReturnsTrue_ForSimpleCcwPolygonAboveAreaThreshold()
    {
        var vertices = new[]
        {
            new Point2(0, 0),
            new Point2(20, 0),
            new Point2(0, 20)
        };

        var result = RegionPolygonValidator.IsValid(vertices, out var error);

        Assert.True(result);
        Assert.Null(error);
    }

    [Fact]
    public void IsValid_Fails_ForPolygonBelowMinArea()
    {
        var vertices = new[]
        {
            new Point2(0, 0),
            new Point2(1, 0),
            new Point2(0, 1)
        };

        var result = RegionPolygonValidator.IsValid(vertices, out var error);

        Assert.False(result);
        Assert.NotNull(error);
    }

    [Fact]
    public void IsSliver_DetectsThinPolygon()
    {
        var vertices = new[]
        {
            new Point2(0, 0),
            new Point2(100, 0.001),
            new Point2(200, 0),
            new Point2(100, -0.001)
        };

        var isSliver = RegionPolygonValidator.IsSliver(vertices);

        Assert.True(isSliver);
    }

    [Fact]
    public void IsWithinExtent_ReturnsFalse_WhenVertexOutsideExtent()
    {
        var extent = new CanonicalExtent(-1, -1, 1, 1);
        var vertices = new[]
        {
            new Point2(0, 0),
            new Point2(2, 0),
            new Point2(0, 1)
        };

        var result = RegionPolygonValidator.IsWithinExtent(vertices, extent);

        Assert.False(result);
    }

    [Fact]
    public void RemoveCollinearPoints_RemovesRedundantPoint()
    {
        var vertices = new[]
        {
            new Point2(0, 0),
            new Point2(1, 0),
            new Point2(2, 0),
            new Point2(2, 1),
            new Point2(0, 1)
        };

        var simplified = RegionPolygonValidator.RemoveCollinearPoints(vertices);

        Assert.Equal(4, simplified.Count);
        Assert.DoesNotContain(new Point2(1, 0), simplified);
    }

    [Fact]
    public void ToGeoJsonFeature_ProducesFeatureWithPolygonGeometry()
    {
        var scale = WorldScalePresets.EarthLike;
        var region = new Region
        {
            Id = new RegionId("region_world_0"),
            WorldId = "world",
            Level = 0,
            ParentId = null,
            ChildIds = Array.Empty<RegionId>(),
            NeighborIds = Array.Empty<RegionId>(),
            Site = new Point2(0, 0),
            Vertices = new[]
            {
                new Point2(0, 0),
                new Point2(1, 0),
                new Point2(0, 1)
            },
            Area = new CanonicalArea(0.5),
            VoronoiCellIds = null,
            FormedTick = new CanonicalTick(0),
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = RegionType.Realm,
            Biome = null,
            SchemaVersion = 1
        };

        var json = RegionGeoJsonConverter.ToGeoJsonFeature(region, scale);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.Equal("Feature", root.GetProperty("type").GetString());
        var geometry = root.GetProperty("geometry");
        Assert.Equal("Polygon", geometry.GetProperty("type").GetString());
    }

    [Fact]
    public void FromGeoJsonPolygon_RemovesClosingCoordinate()
    {
        var scale = WorldScalePresets.EarthLike;
        var json = "{ \"type\": \"Polygon\", \"coordinates\": [[[0.0,0.0],[1.0,0.0],[0.0,1.0],[0.0,0.0]]] }";
        using var doc = JsonDocument.Parse(json);
        var vertices = RegionGeoJsonConverter.FromGeoJsonPolygon(doc.RootElement, scale);

        Assert.Equal(3, vertices.Count);
    }
}
