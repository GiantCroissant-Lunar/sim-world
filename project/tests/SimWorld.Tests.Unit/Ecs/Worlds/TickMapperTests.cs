using SimWorld.Abstractions.Ecs;
using SimWorld.Ecs.Worlds;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs.Worlds;

/// <summary>
/// Tests for <see cref="TickMapper"/>.
/// </summary>
public class TickMapperTests
{
    [Fact]
    public void DefaultConstructor_SetsDefaultRatios()
    {
        // Arrange & Act
        var mapper = new TickMapper();

        // Assert
        Assert.Equal(10.0, mapper.GetTickRatio(PhysicalWorld.Domain));
        Assert.Equal(1.0, mapper.GetTickRatio(EcoWorld.Domain));
        Assert.Equal(0.1, mapper.GetTickRatio(SocioCulturalWorld.Domain));
    }

    [Fact]
    public void CustomRatios_AreRespected()
    {
        // Arrange
        var mapper = new TickMapper(5.0, 2.0, 0.5);

        // Assert
        Assert.Equal(5.0, mapper.GetTickRatio(PhysicalWorld.Domain));
        Assert.Equal(2.0, mapper.GetTickRatio(EcoWorld.Domain));
        Assert.Equal(0.5, mapper.GetTickRatio(SocioCulturalWorld.Domain));
    }

    [Fact]
    public void UnknownDomain_ReturnsDefaultRatio()
    {
        // Arrange
        var mapper = new TickMapper();

        // Act
        var ratio = mapper.GetTickRatio("Unknown");

        // Assert
        Assert.Equal(1.0, ratio);
    }

    [Fact]
    public void ToGlobalTick_ConvertsCorrectly()
    {
        // Arrange
        var mapper = new TickMapper(10.0, 1.0, 0.1);

        // Act & Assert
        // Physical: 100 world ticks / 10 ratio = 10 global ticks
        Assert.Equal(10, mapper.ToGlobalTick(PhysicalWorld.Domain, 100));

        // Eco: 100 world ticks / 1 ratio = 100 global ticks
        Assert.Equal(100, mapper.ToGlobalTick(EcoWorld.Domain, 100));

        // SocioCultural: 10 world ticks / 0.1 ratio = 100 global ticks
        Assert.Equal(100, mapper.ToGlobalTick(SocioCulturalWorld.Domain, 10));
    }

    [Fact]
    public void ToWorldTick_ConvertsCorrectly()
    {
        // Arrange
        var mapper = new TickMapper(10.0, 1.0, 0.1);

        // Act & Assert
        // Physical: 10 global ticks * 10 ratio = 100 world ticks
        Assert.Equal(100, mapper.ToWorldTick(PhysicalWorld.Domain, 10));

        // Eco: 100 global ticks * 1 ratio = 100 world ticks
        Assert.Equal(100, mapper.ToWorldTick(EcoWorld.Domain, 100));

        // SocioCultural: 100 global ticks * 0.1 ratio = 10 world ticks
        Assert.Equal(10, mapper.ToWorldTick(SocioCulturalWorld.Domain, 100));
    }

    [Fact]
    public void SetTickRatio_UpdatesRatio()
    {
        // Arrange
        var mapper = new TickMapper();

        // Act
        mapper.SetTickRatio(PhysicalWorld.Domain, 20.0);

        // Assert
        Assert.Equal(20.0, mapper.GetTickRatio(PhysicalWorld.Domain));
    }

    [Fact]
    public void SetTickRatio_WithZeroOrNegative_Throws()
    {
        // Arrange
        var mapper = new TickMapper();

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => mapper.SetTickRatio("Test", 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => mapper.SetTickRatio("Test", -1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.5)]
    public void Constructor_WithInvalidRatios_Throws(double invalidRatio)
    {
        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => new TickMapper(invalidRatio, 1.0, 1.0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TickMapper(1.0, invalidRatio, 1.0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TickMapper(1.0, 1.0, invalidRatio));
    }
}
