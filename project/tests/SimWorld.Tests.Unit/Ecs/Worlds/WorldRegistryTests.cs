using SimWorld.Abstractions.Ecs;
using SimWorld.Ecs.Worlds;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs.Worlds;

/// <summary>
/// Tests for <see cref="WorldRegistry"/>.
/// </summary>
public class WorldRegistryTests
{
    [Fact]
    public void Constructor_RegistersAllWorlds()
    {
        // Arrange
        using var physical = new PhysicalWorld("test-world");
        using var eco = new EcoWorld("test-world");
        using var socioCultural = new SocioCulturalWorld("test-world");

        // Act
        using var registry = new WorldRegistry(physical, eco, socioCultural);

        // Assert
        Assert.Same(physical, registry.Physical);
        Assert.Same(eco, registry.Eco);
        Assert.Same(socioCultural, registry.SocioCultural);
    }

    [Fact]
    public void AllWorlds_ReturnsAllThreeWorlds()
    {
        // Arrange
        using var physical = new PhysicalWorld("test-world");
        using var eco = new EcoWorld("test-world");
        using var socioCultural = new SocioCulturalWorld("test-world");
        using var registry = new WorldRegistry(physical, eco, socioCultural);

        // Act
        var allWorlds = registry.AllWorlds.ToList();

        // Assert
        Assert.Equal(3, allWorlds.Count);
        Assert.Contains(physical, allWorlds);
        Assert.Contains(eco, allWorlds);
        Assert.Contains(socioCultural, allWorlds);
    }

    [Fact]
    public void GetWorld_ReturnsCorrectWorld()
    {
        // Arrange
        using var physical = new PhysicalWorld("test-world");
        using var eco = new EcoWorld("test-world");
        using var socioCultural = new SocioCulturalWorld("test-world");
        using var registry = new WorldRegistry(physical, eco, socioCultural);

        // Act & Assert
        Assert.Same(physical, registry.GetWorld(PhysicalWorld.Domain));
        Assert.Same(eco, registry.GetWorld(EcoWorld.Domain));
        Assert.Same(socioCultural, registry.GetWorld(SocioCulturalWorld.Domain));
    }

    [Fact]
    public void GetWorld_WithUnknownDomain_ReturnsNull()
    {
        // Arrange
        using var physical = new PhysicalWorld("test-world");
        using var eco = new EcoWorld("test-world");
        using var socioCultural = new SocioCulturalWorld("test-world");
        using var registry = new WorldRegistry(physical, eco, socioCultural);

        // Act
        var result = registry.GetWorld("Unknown");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void GetWorld_IsCaseInsensitive()
    {
        // Arrange
        using var physical = new PhysicalWorld("test-world");
        using var eco = new EcoWorld("test-world");
        using var socioCultural = new SocioCulturalWorld("test-world");
        using var registry = new WorldRegistry(physical, eco, socioCultural);

        // Act & Assert
        Assert.Same(physical, registry.GetWorld("physical"));
        Assert.Same(physical, registry.GetWorld("PHYSICAL"));
        Assert.Same(eco, registry.GetWorld("eco"));
        Assert.Same(socioCultural, registry.GetWorld("sociocultural"));
    }

    [Fact]
    public void Constructor_WithNullPhysical_Throws()
    {
        // Arrange
        using var eco = new EcoWorld("test-world");
        using var socioCultural = new SocioCulturalWorld("test-world");

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new WorldRegistry(null!, eco, socioCultural));
    }

    [Fact]
    public void Constructor_WithNullEco_Throws()
    {
        // Arrange
        using var physical = new PhysicalWorld("test-world");
        using var socioCultural = new SocioCulturalWorld("test-world");

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new WorldRegistry(physical, null!, socioCultural));
    }

    [Fact]
    public void Constructor_WithNullSocioCultural_Throws()
    {
        // Arrange
        using var physical = new PhysicalWorld("test-world");
        using var eco = new EcoWorld("test-world");

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new WorldRegistry(physical, eco, null!));
    }
}
