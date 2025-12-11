using System;
using SimWorld.Abstractions.Space;
using Xunit;

namespace SimWorld.Tests.Unit.Space;

public class Point2Tests
{
    private const double Epsilon = 1e-9;

    [Fact]
    public void Origin_ReturnsZeroPoint()
    {
        var origin = Point2.Origin;

        Assert.Equal(0, origin.X);
        Assert.Equal(0, origin.Y);
    }

    [Fact]
    public void AddOperator_AddsComponents()
    {
        var a = new Point2(3, 4);
        var b = new Point2(1, 2);

        var result = a + b;

        Assert.Equal(4, result.X);
        Assert.Equal(6, result.Y);
    }

    [Fact]
    public void SubtractOperator_SubtractsComponents()
    {
        var a = new Point2(5, 7);
        var b = new Point2(2, 3);

        var result = a - b;

        Assert.Equal(3, result.X);
        Assert.Equal(4, result.Y);
    }

    [Fact]
    public void MultiplyOperator_ScalesPoint()
    {
        var p = new Point2(3, 4);

        var result = p * 2;

        Assert.Equal(6, result.X);
        Assert.Equal(8, result.Y);
    }

    [Fact]
    public void MultiplyOperator_ScalarOnLeft_ScalesPoint()
    {
        var p = new Point2(3, 4);

        var result = 2 * p;

        Assert.Equal(6, result.X);
        Assert.Equal(8, result.Y);
    }

    [Fact]
    public void Length_ReturnsCorrectMagnitude()
    {
        var p = new Point2(3, 4);

        Assert.Equal(5, p.Length, 5);
    }

    [Fact]
    public void Length_ReturnsZeroForOrigin()
    {
        Assert.Equal(0, Point2.Origin.Length);
    }

    [Fact]
    public void Normalized_ReturnsUnitVector()
    {
        var p = new Point2(3, 4);

        var normalized = p.Normalized;

        Assert.Equal(1.0, normalized.Length, 5);
        Assert.Equal(0.6, normalized.X, 5);
        Assert.Equal(0.8, normalized.Y, 5);
    }

    [Fact]
    public void Normalized_ReturnsOriginForZeroVector()
    {
        var normalized = Point2.Origin.Normalized;

        Assert.Equal(Point2.Origin, normalized);
    }

    [Fact]
    public void Dot_ComputesDotProduct()
    {
        var a = new Point2(1, 2);
        var b = new Point2(3, 4);

        var dot = Point2.Dot(a, b);

        Assert.Equal(11, dot); // 1*3 + 2*4 = 11
    }

    [Fact]
    public void Cross_ComputesCrossProduct()
    {
        var a = new Point2(1, 0);
        var b = new Point2(0, 1);

        var cross = Point2.Cross(a, b);

        Assert.Equal(1, cross); // 1*1 - 0*0 = 1
    }

    [Fact]
    public void Distance_ComputesDistanceBetweenPoints()
    {
        var a = new Point2(0, 0);
        var b = new Point2(3, 4);

        var dist = Point2.Distance(a, b);

        Assert.Equal(5, dist, 5);
    }

    [Fact]
    public void Distance_ReturnsZeroForSamePoint()
    {
        var p = new Point2(5, 5);

        Assert.Equal(0, Point2.Distance(p, p));
    }
}
