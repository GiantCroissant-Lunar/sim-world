using SimWorld.Ecs.Worlds;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs.Worlds;

/// <summary>
/// Tests for <see cref="SocioCulturalWorld"/>.
/// </summary>
public class SocioCulturalWorldTests
{
    [Fact]
    public void Constructor_SetsDomainName()
    {
        // Arrange & Act
        using var world = new SocioCulturalWorld("test-world");

        // Assert
        Assert.Equal(SocioCulturalWorld.Domain, world.DomainName);
    }

    [Fact]
    public void Constructor_InitializesTickToZero()
    {
        // Arrange & Act
        using var world = new SocioCulturalWorld("test-world");

        // Assert
        Assert.Equal(0, world.CurrentTick);
    }

    [Fact]
    public void Constructor_IsEnabledByDefault()
    {
        // Arrange & Act
        using var world = new SocioCulturalWorld("test-world");

        // Assert
        Assert.True(world.IsEnabled);
    }

    [Fact]
    public async Task StepAsync_IncrementsTickWhenEnabled()
    {
        // Arrange
        using var world = new SocioCulturalWorld("test-world");

        // Act
        await world.StepAsync();

        // Assert
        Assert.Equal(1, world.CurrentTick);
    }

    [Fact]
    public async Task StepAsync_DoesNotIncrementTickWhenDisabled()
    {
        // Arrange
        using var world = new SocioCulturalWorld("test-world");
        world.SetEnabled(false);

        // Act
        await world.StepAsync();

        // Assert
        Assert.Equal(0, world.CurrentTick);
    }

    [Fact]
    public async Task Reset_SetsTickToZero()
    {
        // Arrange
        using var world = new SocioCulturalWorld("test-world");

        // Step a few times then reset
        for (int i = 0; i < 5; i++)
        {
            await world.StepAsync();
        }

        // Act
        world.Reset();

        // Assert
        Assert.Equal(0, world.CurrentTick);
    }

    [Fact]
    public void Constructor_WithNullWorldId_Throws()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new SocioCulturalWorld(null!));
    }

    [Fact]
    public void DefaultTicksPerCycle_IsOne()
    {
        // Arrange & Act
        using var world = new SocioCulturalWorld("test-world");

        // Assert
        Assert.Equal(1, world.TicksPerCycle);
    }
}
