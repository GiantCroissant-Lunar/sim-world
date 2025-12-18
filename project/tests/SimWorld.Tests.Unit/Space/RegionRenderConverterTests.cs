using System;
using SimWorld.Abstractions;
using SimWorld.Spatial.Abstractions;
using Xunit;

namespace SimWorld.Tests.Unit.Space;

public class RegionRenderConverterTests
{
    [Fact]
    public void ToRenderCoords_ConvertsCanonicalToViewport()
    {
        var extent = new CanonicalExtent(0, 0, 100, 100);
        var vertices = new[]
        {
            new Point2(0, 0),
            new Point2(100, 0),
            new Point2(100, 100),
            new Point2(0, 100)
        };

        var rendered = RegionRenderConverter.ToRenderCoords(vertices, extent, 800, 600);

        Assert.Equal(4, rendered.Count);
        // (0, 0) canonical -> (0, 600) viewport (Y flipped)
        Assert.Equal(0, rendered[0].X, 1);
        Assert.Equal(600, rendered[0].Y, 1);
        // (100, 0) canonical -> (800, 600) viewport
        Assert.Equal(800, rendered[1].X, 1);
        Assert.Equal(600, rendered[1].Y, 1);
        // (100, 100) canonical -> (800, 0) viewport
        Assert.Equal(800, rendered[2].X, 1);
        Assert.Equal(0, rendered[2].Y, 1);
        // (0, 100) canonical -> (0, 0) viewport
        Assert.Equal(0, rendered[3].X, 1);
        Assert.Equal(0, rendered[3].Y, 1);
    }

    [Fact]
    public void ToRenderCoords_HandlesCenteredExtent()
    {
        var extent = CanonicalExtent.Centered(100); // -100 to 100 (radius 100)
        var vertices = new[]
        {
            new Point2(-100, -100),
            new Point2(100, -100),
            new Point2(0, 100)
        };

        var rendered = RegionRenderConverter.ToRenderCoords(vertices, extent, 100, 100);

        Assert.Equal(3, rendered.Count);
        // (-100, -100) -> (0, 100) in viewport coords
        Assert.Equal(0, rendered[0].X, 1);
        Assert.Equal(100, rendered[0].Y, 1);
        // (100, -100) -> (100, 100)
        Assert.Equal(100, rendered[1].X, 1);
        Assert.Equal(100, rendered[1].Y, 1);
        // (0, 100) -> (50, 0)
        Assert.Equal(50, rendered[2].X, 1);
        Assert.Equal(0, rendered[2].Y, 1);
    }

    [Fact]
    public void ToNormalizedCoords_ReturnsZeroToOneRange()
    {
        var extent = new CanonicalExtent(0, 0, 100, 100);
        var vertices = new[]
        {
            new Point2(0, 0),
            new Point2(50, 50),
            new Point2(100, 100)
        };

        var normalized = RegionRenderConverter.ToNormalizedCoords(vertices, extent);

        Assert.Equal(3, normalized.Count);
        Assert.Equal((0, 0), normalized[0]);
        Assert.Equal((0.5, 0.5), normalized[1]);
        Assert.Equal((1, 1), normalized[2]);
    }

    [Fact]
    public void FromRenderCoords_InvertsToRenderCoords()
    {
        var extent = new CanonicalExtent(0, 0, 100, 100);
        var original = new Point2(25, 75);

        var rendered = RegionRenderConverter.ToRenderCoords(new[] { original }, extent, 800, 600);
        var roundTrip = RegionRenderConverter.FromRenderCoords(
            rendered[0].X, rendered[0].Y, extent, 800, 600);

        Assert.Equal(original.X, roundTrip.X, 5);
        Assert.Equal(original.Y, roundTrip.Y, 5);
    }

    [Fact]
    public void ComputeRenderBounds_ReturnsBoundingBox()
    {
        var vertices = new[]
        {
            (10f, 20f),
            (50f, 10f),
            (40f, 60f),
            (5f, 40f)
        };

        var bounds = RegionRenderConverter.ComputeRenderBounds(vertices);

        Assert.Equal(5, bounds.MinX);
        Assert.Equal(10, bounds.MinY);
        Assert.Equal(50, bounds.MaxX);
        Assert.Equal(60, bounds.MaxY);
    }

    [Fact]
    public void ComputeRenderBounds_ReturnsZeroForEmpty()
    {
        var bounds = RegionRenderConverter.ComputeRenderBounds(Array.Empty<(float, float)>());

        Assert.Equal((0, 0, 0, 0), bounds);
    }

    [Fact]
    public void ComputeRenderCentroid_ReturnsAveragePoint()
    {
        var vertices = new[]
        {
            (0f, 0f),
            (10f, 0f),
            (10f, 10f),
            (0f, 10f)
        };

        var centroid = RegionRenderConverter.ComputeRenderCentroid(vertices);

        Assert.Equal(5, centroid.X);
        Assert.Equal(5, centroid.Y);
    }

    [Fact]
    public void ToRenderCoords_ThrowsOnNullVertices()
    {
        var extent = new CanonicalExtent(0, 0, 100, 100);

        Assert.Throws<ArgumentNullException>(() =>
            RegionRenderConverter.ToRenderCoords(null!, extent, 800, 600));
    }

}
