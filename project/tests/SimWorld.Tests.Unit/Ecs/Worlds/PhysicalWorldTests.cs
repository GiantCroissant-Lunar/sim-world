using SimWorld.Ecs.Worlds;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs.Worlds;

/// <summary>
/// Tests for <see cref="PhysicalWorld"/>.
/// </summary>
public class PhysicalWorldTests
{
    [Fact]
    public void Constructor_SetsDomainName()
    {
        // Arrange & Act
        using var world = new PhysicalWorld("test-world");

        // Assert
        Assert.Equal(PhysicalWorld.Domain, world.DomainName);
    }

    [Fact]
    public void Constructor_InitializesTickToZero()
    {
        // Arrange & Act
        using var world = new PhysicalWorld("test-world");

        // Assert
        Assert.Equal(0, world.CurrentTick);
    }

    [Fact]
    public void Constructor_IsEnabledByDefault()
    {
        // Arrange & Act
        using var world = new PhysicalWorld("test-world");

        // Assert
        Assert.True(world.IsEnabled);
    }

    [Fact]
    public async Task StepAsync_IncrementsTickWhenEnabled()
    {
        // Arrange
        using var world = new PhysicalWorld("test-world");

        // Act
        await world.StepAsync();

        // Assert
        Assert.Equal(1, world.CurrentTick);
    }

    [Fact]
    public async Task StepAsync_DoesNotIncrementTickWhenDisabled()
    {
        // Arrange
        using var world = new PhysicalWorld("test-world");
        world.SetEnabled(false);

        // Act
        await world.StepAsync();

        // Assert
        Assert.Equal(0, world.CurrentTick);
    }

    [Fact]
    public async Task StepAsync_ReturnsEmptyEventsWhenDisabled()
    {
        // Arrange
        using var world = new PhysicalWorld("test-world");
        world.SetEnabled(false);

        // Act
        var events = await world.StepAsync();

        // Assert
        Assert.Empty(events);
    }

    [Fact]
    public async Task Reset_SetsTickToZero()
    {
        // Arrange
        using var world = new PhysicalWorld("test-world");

        // Act - step a few times then reset
        for (int i = 0; i < 5; i++)
        {
            await world.StepAsync();
        }
        world.Reset();

        // Assert
        Assert.Equal(0, world.CurrentTick);
    }

    [Fact]
    public void SetEnabled_ChangesEnabledState()
    {
        // Arrange
        using var world = new PhysicalWorld("test-world");

        // Act
        world.SetEnabled(false);

        // Assert
        Assert.False(world.IsEnabled);

        // Act
        world.SetEnabled(true);

        // Assert
        Assert.True(world.IsEnabled);
    }

    [Fact]
    public void Constructor_WithNullWorldId_Throws()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new PhysicalWorld(null!));
    }

    [Fact]
    public void DefaultEpochsPerCycle_IsTen()
    {
        // Arrange & Act
        using var world = new PhysicalWorld("test-world");

        // Assert
        Assert.Equal(10, world.EpochsPerCycle);
    }
}
