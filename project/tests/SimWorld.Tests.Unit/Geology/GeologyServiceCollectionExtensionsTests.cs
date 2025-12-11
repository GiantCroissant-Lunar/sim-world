using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Geology.Abstractions;
using SimWorld.Geology.Ecs;
using SimWorld.Geology.Ecs.Geology;
using SimWorld.Geology.Ecs.Systems;
using SimWorld.Geology.Services;
using Xunit;

namespace SimWorld.Tests.Unit.Geology;

public class GeologyServiceCollectionExtensionsTests
{
    [Fact]
    public void AddGeologyServices_ShouldRegisterRequiredServices()
    {
        // Arrange
        var services = new ServiceCollection();

        // Mock external dependencies required by GeologySystem
        services.AddSingleton(Substitute.For<IGeologyRepository>());
        services.AddSingleton(Substitute.For<IEventStore>());

        // Act
        services.AddGeologyServices();
        var provider = services.BuildServiceProvider();

        // Assert
        // Core Engines
        Assert.NotNull(provider.GetService<TectonicEngine>());
        Assert.NotNull(provider.GetService<ErosionEngine>());
        Assert.NotNull(provider.GetService<HeightfieldSimulator>());

        // Terrain Management
        Assert.NotNull(provider.GetService<TerrainSourceManager>());
        Assert.NotNull(provider.GetService<ITerrainKeyframeService>());
        Assert.IsType<TerrainKeyframeService>(provider.GetService<ITerrainKeyframeService>());

        Assert.NotNull(provider.GetService<IHeightfieldKeyframeStore>());
        Assert.IsType<InMemoryHeightfieldKeyframeStore>(provider.GetService<IHeightfieldKeyframeStore>());

        // Systems
        Assert.NotNull(provider.GetService<IGeologySystem>());
        Assert.IsType<GeologySystem>(provider.GetService<IGeologySystem>());
    }
}
