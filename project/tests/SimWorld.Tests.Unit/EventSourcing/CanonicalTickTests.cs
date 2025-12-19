using System;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Unit.EventSourcing;

public class CanonicalTickTests
{
    [Fact]
    public void Ctor_NegativeValue_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CanonicalTick(-1));
    }

    [Fact]
    public void FromLong_NonNegative_Succeeds()
    {
        var tick = CanonicalTick.FromLong(10);
        Assert.Equal(10, tick.Value);
    }

    [Fact]
    public void Addition_NegativeDelta_Throws()
    {
        var tick = new CanonicalTick(5);
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = tick + (-1));
    }

    [Fact]
    public void Addition_IncreasesValue()
    {
        var tick = new CanonicalTick(5);
        var result = tick + 3;
        Assert.Equal(8, result.Value);
    }

    [Fact]
    public void Subtraction_NegativeDelta_Throws()
    {
        var tick = new CanonicalTick(5);
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = tick - (-1));
    }

    [Fact]
    public void Subtraction_ResultingNegative_Throws()
    {
        var tick = new CanonicalTick(5);
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = tick - 10);
    }

    [Fact]
    public void Subtraction_DecreasesValue()
    {
        var tick = new CanonicalTick(5);
        var result = tick - 3;
        Assert.Equal(2, result.Value);
    }

    [Fact]
    public void DifferenceBetweenTicks_IsSigned()
    {
        var t1 = new CanonicalTick(10);
        var t2 = new CanonicalTick(4);

        Assert.Equal(6, t1 - t2);
        Assert.Equal(-6, t2 - t1);
    }

    [Fact]
    public void ComparisonOperators_WorkAsExpected()
    {
        var smaller = new CanonicalTick(1);
        var larger = new CanonicalTick(2);

        Assert.True(smaller < larger);
        Assert.True(larger > smaller);
        Assert.True(smaller <= larger);
        Assert.True(larger >= smaller);
        Assert.True(smaller == new CanonicalTick(1));
        Assert.True(smaller != larger);
    }
}
