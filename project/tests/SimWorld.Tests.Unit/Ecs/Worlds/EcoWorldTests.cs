using SimWorld.Ecs.Worlds;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs.Worlds;

/// <summary>
/// Tests for <see cref="EcoWorld"/>.
/// </summary>
public class EcoWorldTests
{
    [Fact]
    public void Constructor_SetsDomainName()
    {
        // Arrange & Act
        using var world = new EcoWorld("test-world");

        // Assert
        Assert.Equal(EcoWorld.Domain, world.DomainName);
    }

    [Fact]
    public void Constructor_InitializesTickToZero()
    {
        // Arrange & Act
        using var world = new EcoWorld("test-world");

        // Assert
        Assert.Equal(0, world.CurrentTick);
    }

    [Fact]
    public void Constructor_IsEnabledByDefault()
    {
        // Arrange & Act
        using var world = new EcoWorld("test-world");

        // Assert
        Assert.True(world.IsEnabled);
    }

    [Fact]
    public async Task StepAsync_IncrementsTickWhenEnabled()
    {
        // Arrange
        using var world = new EcoWorld("test-world");

        // Act
        await world.StepAsync();

        // Assert
        Assert.Equal(1, world.CurrentTick);
    }

    [Fact]
    public async Task StepAsync_DoesNotIncrementTickWhenDisabled()
    {
        // Arrange
        using var world = new EcoWorld("test-world");
        world.SetEnabled(false);

        // Act
        await world.StepAsync();

        // Assert
        Assert.Equal(0, world.CurrentTick);
    }

    [Fact]
    public void Reset_SetsTickToZero()
    {
        // Arrange
        using var world = new EcoWorld("test-world");

        // Step a few times then reset
        for (int i = 0; i < 5; i++)
        {
            world.StepAsync().Wait();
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
        Assert.Throws<ArgumentNullException>(() => new EcoWorld(null!));
    }

    [Fact]
    public void DefaultTicksPerCycle_IsOne()
    {
        // Arrange & Act
        using var world = new EcoWorld("test-world");

        // Assert
        Assert.Equal(1, world.TicksPerCycle);
    }
}
