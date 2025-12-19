using System;
using Plate.TimeDete.Time.Primitives;
using Xunit;

namespace SimWorld.Tests.Unit.Time;

/// <summary>
/// Unit tests for CanonicalTick value type.
/// </summary>
public class CanonicalTickTests
{
    [Fact]
    public void Genesis_ShouldBeZero()
    {
        // Arrange & Act
        var genesis = CanonicalTick.Genesis;

        // Assert
        Assert.Equal(0, genesis.Value);
    }

    [Fact]
    public void Next_ShouldIncrementByOne()
    {
        // Arrange
        var tick = new CanonicalTick(100);

        // Act
        var next = tick.Next();

        // Assert
        Assert.Equal(101, next.Value);
    }

    [Fact]
    public void Add_WithPositiveDelta_ShouldAddCorrectly()
    {
        // Arrange
        var tick = new CanonicalTick(50);

        // Act
        var result = tick.Add(100);

        // Assert
        Assert.Equal(150, result.Value);
    }

    [Fact]
    public void Add_WithNegativeDelta_ShouldThrow()
    {
        // Arrange
        var tick = new CanonicalTick(100);

        // Act & Assert - Per RFC-004, delta must be non-negative; use Subtract instead
        Assert.Throws<ArgumentOutOfRangeException>(() => tick.Add(-30));
    }

    [Fact]
    public void Subtract_ShouldSubtractCorrectly()
    {
        // Arrange
        var tick = new CanonicalTick(200);

        // Act
        var result = tick.Subtract(75);

        // Assert
        Assert.Equal(125, result.Value);
    }

    [Fact]
    public void LessThan_WhenLeftIsSmaller_ShouldReturnTrue()
    {
        // Arrange
        var tick1 = new CanonicalTick(10);
        var tick2 = new CanonicalTick(20);

        // Act & Assert
        Assert.True(tick1 < tick2);
    }

    [Fact]
    public void LessThan_WhenLeftIsGreater_ShouldReturnFalse()
    {
        // Arrange
        var tick1 = new CanonicalTick(30);
        var tick2 = new CanonicalTick(20);

        // Act & Assert
        Assert.False(tick1 < tick2);
    }

    [Fact]
    public void GreaterThan_WhenLeftIsGreater_ShouldReturnTrue()
    {
        // Arrange
        var tick1 = new CanonicalTick(50);
        var tick2 = new CanonicalTick(30);

        // Act & Assert
        Assert.True(tick1 > tick2);
    }

    [Fact]
    public void LessThanOrEqual_WhenEqual_ShouldReturnTrue()
    {
        // Arrange
        var tick1 = new CanonicalTick(100);
        var tick2 = new CanonicalTick(100);

        // Act & Assert
        Assert.True(tick1 <= tick2);
    }

    [Fact]
    public void GreaterThanOrEqual_WhenEqual_ShouldReturnTrue()
    {
        // Arrange
        var tick1 = new CanonicalTick(100);
        var tick2 = new CanonicalTick(100);

        // Act & Assert
        Assert.True(tick1 >= tick2);
    }

    [Fact]
    public void Equality_WithSameValue_ShouldBeEqual()
    {
        // Arrange
        var tick1 = new CanonicalTick(42);
        var tick2 = new CanonicalTick(42);

        // Act & Assert
        Assert.Equal(tick1, tick2);
        Assert.True(tick1 == tick2);
    }

    [Fact]
    public void Equality_WithDifferentValues_ShouldNotBeEqual()
    {
        // Arrange
        var tick1 = new CanonicalTick(42);
        var tick2 = new CanonicalTick(43);

        // Act & Assert
        Assert.NotEqual(tick1, tick2);
        Assert.True(tick1 != tick2);
    }

    [Fact]
    public void CompareTo_WithSmallerTick_ShouldReturnNegative()
    {
        // Arrange
        var tick1 = new CanonicalTick(10);
        var tick2 = new CanonicalTick(20);

        // Act
        var result = tick1.CompareTo(tick2);

        // Assert
        Assert.True(result < 0);
    }

    [Fact]
    public void CompareTo_WithEqualTick_ShouldReturnZero()
    {
        // Arrange
        var tick1 = new CanonicalTick(50);
        var tick2 = new CanonicalTick(50);

        // Act
        var result = tick1.CompareTo(tick2);

        // Assert
        Assert.Equal(0, result);
    }

    [Fact]
    public void CompareTo_WithLargerTick_ShouldReturnPositive()
    {
        // Arrange
        var tick1 = new CanonicalTick(100);
        var tick2 = new CanonicalTick(50);

        // Act
        var result = tick1.CompareTo(tick2);

        // Assert
        Assert.True(result > 0);
    }

    [Fact]
    public void ToString_ShouldReturnFormattedString()
    {
        // Arrange
        var tick = new CanonicalTick(12345);

        // Act
        var result = tick.ToString();

        // Assert
        Assert.Equal("Tick 12345", result);
    }

    [Fact]
    public void AdditionOperator_ShouldAddDelta()
    {
        // Arrange
        var tick = new CanonicalTick(100);

        // Act
        var result = tick + 50;

        // Assert
        Assert.Equal(150, result.Value);
    }

    [Fact]
    public void SubtractionOperator_WithDelta_ShouldSubtractDelta()
    {
        // Arrange
        var tick = new CanonicalTick(200);

        // Act
        var result = tick - 75;

        // Assert
        Assert.Equal(125, result.Value);
    }

    [Fact]
    public void SubtractionOperator_WithTick_ShouldReturnDifference()
    {
        // Arrange
        var tick1 = new CanonicalTick(200);
        var tick2 = new CanonicalTick(150);

        // Act
        var difference = tick1 - tick2;

        // Assert
        Assert.Equal(50, difference);
    }

    [Fact]
    public void Genesis_ShouldBeUsableInCalculations()
    {
        // Arrange & Act
        var tick = CanonicalTick.Genesis.Add(1000);

        // Assert
        Assert.Equal(1000, tick.Value);
    }

    [Fact]
    public void ChainedOperations_ShouldWorkCorrectly()
    {
        // Arrange
        var tick = CanonicalTick.Genesis;

        // Act
        var result = tick.Next().Next().Add(10).Subtract(3);

        // Assert
        Assert.Equal(9, result.Value);
    }
}
