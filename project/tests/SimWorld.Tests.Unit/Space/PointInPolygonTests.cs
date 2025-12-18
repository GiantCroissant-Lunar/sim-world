using System.Collections.Generic;
using SimWorld.Spatial.Abstractions;
using Xunit;

namespace SimWorld.Tests.Unit.Space;

/// <summary>
/// Unit tests for PointInPolygon utilities.
/// Tests RFC-008 spatial query requirements.
/// </summary>
public class PointInPolygonTests
{
    private static readonly List<Point2> Square = new()
    {
        new(0, 0),
        new(100, 0),
        new(100, 100),
        new(0, 100)
    };

    private static readonly List<Point2> Triangle = new()
    {
        new(0, 0),
        new(100, 0),
        new(50, 100)
    };

    private static readonly List<Point2> LShape = new()
    {
        new(0, 0),
        new(100, 0),
        new(100, 50),
        new(50, 50),
        new(50, 100),
        new(0, 100)
    };

    [Fact]
    public void IsInside_PointInsideSquare_ReturnsTrue()
    {
        Assert.True(PointInPolygon.IsInside(new Point2(50, 50), Square));
        Assert.True(PointInPolygon.IsInside(new Point2(25, 25), Square));
        Assert.True(PointInPolygon.IsInside(new Point2(75, 75), Square));
    }

    [Fact]
    public void IsInside_PointOutsideSquare_ReturnsFalse()
    {
        Assert.False(PointInPolygon.IsInside(new Point2(-10, 50), Square));
        Assert.False(PointInPolygon.IsInside(new Point2(110, 50), Square));
        Assert.False(PointInPolygon.IsInside(new Point2(50, -10), Square));
        Assert.False(PointInPolygon.IsInside(new Point2(50, 110), Square));
    }

    [Fact]
    public void IsInside_PointInsideTriangle_ReturnsTrue()
    {
        Assert.True(PointInPolygon.IsInside(new Point2(50, 30), Triangle));
        Assert.True(PointInPolygon.IsInside(new Point2(50, 50), Triangle));
    }

    [Fact]
    public void IsInside_PointOutsideTriangle_ReturnsFalse()
    {
        Assert.False(PointInPolygon.IsInside(new Point2(10, 80), Triangle));
        Assert.False(PointInPolygon.IsInside(new Point2(90, 80), Triangle));
    }

    [Fact]
    public void IsInside_PointInsideLShape_ReturnsTrue()
    {
        Assert.True(PointInPolygon.IsInside(new Point2(25, 25), LShape));
        Assert.True(PointInPolygon.IsInside(new Point2(25, 75), LShape));
        Assert.True(PointInPolygon.IsInside(new Point2(75, 25), LShape));
    }

    [Fact]
    public void IsInside_PointOutsideLShape_ReturnsFalse()
    {
        // The concave part of the L
        Assert.False(PointInPolygon.IsInside(new Point2(75, 75), LShape));
    }

    [Fact]
    public void IsInside_NullPolygon_ReturnsFalse()
    {
        Assert.False(PointInPolygon.IsInside(new Point2(0, 0), null!));
    }

    [Fact]
    public void IsInside_DegeneratePolygon_ReturnsFalse()
    {
        var twoPoints = new List<Point2> { new(0, 0), new(100, 100) };
        Assert.False(PointInPolygon.IsInside(new Point2(50, 50), twoPoints));
    }

    [Fact]
    public void IsOnBoundary_PointOnEdge_ReturnsTrue()
    {
        Assert.True(PointInPolygon.IsOnBoundary(new Point2(50, 0), Square));
        Assert.True(PointInPolygon.IsOnBoundary(new Point2(100, 50), Square));
        Assert.True(PointInPolygon.IsOnBoundary(new Point2(50, 100), Square));
        Assert.True(PointInPolygon.IsOnBoundary(new Point2(0, 50), Square));
    }

    [Fact]
    public void IsOnBoundary_PointOnVertex_ReturnsTrue()
    {
        Assert.True(PointInPolygon.IsOnBoundary(new Point2(0, 0), Square));
        Assert.True(PointInPolygon.IsOnBoundary(new Point2(100, 0), Square));
        Assert.True(PointInPolygon.IsOnBoundary(new Point2(100, 100), Square));
        Assert.True(PointInPolygon.IsOnBoundary(new Point2(0, 100), Square));
    }

    [Fact]
    public void IsOnBoundary_PointInside_ReturnsFalse()
    {
        Assert.False(PointInPolygon.IsOnBoundary(new Point2(50, 50), Square));
    }

    [Fact]
    public void IsOnBoundary_PointOutside_ReturnsFalse()
    {
        Assert.False(PointInPolygon.IsOnBoundary(new Point2(150, 50), Square));
    }

    [Fact]
    public void SignedDistanceToPolygon_PointInside_ReturnsNegative()
    {
        var distance = PointInPolygon.SignedDistanceToPolygon(new Point2(50, 50), Square);
        Assert.True(distance < 0);
    }

    [Fact]
    public void SignedDistanceToPolygon_PointOutside_ReturnsPositive()
    {
        var distance = PointInPolygon.SignedDistanceToPolygon(new Point2(150, 50), Square);
        Assert.True(distance > 0);
        Assert.Equal(50, distance, precision: 6);
    }

    [Fact]
    public void SignedDistanceToPolygon_PointOnBoundary_ReturnsZeroOrNearZero()
    {
        var distance = PointInPolygon.SignedDistanceToPolygon(new Point2(50, 0), Square);
        Assert.True(System.Math.Abs(distance) < 1e-6);
    }

    [Fact]
    public void SignedDistanceToPolygon_PointAtCorner_CorrectDistance()
    {
        // Point at (150, 150) should be sqrt((50)^2 + (50)^2) = ~70.7 from nearest corner
        var distance = PointInPolygon.SignedDistanceToPolygon(new Point2(150, 150), Square);
        Assert.True(distance > 0);
        Assert.Equal(System.Math.Sqrt(50 * 50 + 50 * 50), distance, precision: 3);
    }
}
