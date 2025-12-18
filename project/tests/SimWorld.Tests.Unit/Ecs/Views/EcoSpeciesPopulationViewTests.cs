using SimWorld.Abstractions.Ecs;
using SimWorld.Ecs.Components.Physical;
using SimWorld.Ecs.Views;
using SimWorld.Ecs.Worlds;
using SimWorld.Species.Ecs.Components;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs.Views;

public sealed class EcoSpeciesPopulationViewTests
{
    [Fact]
    public async Task GetPopulationsForRegionAsync_ReturnsMatchingPopulations()
    {
        using var ecoWorld = new EcoWorld("test_world");

        ecoWorld.EcsWorld.Create(
            new RegionRef("region-1"),
            new SpeciesPopulation("species-1", 100),
            new CarryingCapacity(200));

        ecoWorld.EcsWorld.Create(
            new RegionRef("region-2"),
            new SpeciesPopulation("species-1", 50),
            new CarryingCapacity(150));

        ecoWorld.EcsWorld.Create(
            new RegionRef("region-1"),
            new SpeciesPopulation("species-2", 25),
            new CarryingCapacity(75));

        ISpeciesPopulationView view = new EcoSpeciesPopulationView(ecoWorld);

        var results = await view.GetPopulationsForRegionAsync("region-1", CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.Contains(results, p => p.SpeciesId == "species-1" && p.RegionId == "region-1" && p.Population == 100 && p.Capacity == 200);
        Assert.Contains(results, p => p.SpeciesId == "species-2" && p.RegionId == "region-1" && p.Population == 25 && p.Capacity == 75);
    }

    [Fact]
    public async Task GetPopulationAsync_FiltersByRegionAndSpecies()
    {
        using var ecoWorld = new EcoWorld("test_world");

        ecoWorld.EcsWorld.Create(
            new RegionRef("region-1"),
            new SpeciesPopulation("species-1", 100),
            new CarryingCapacity(200));

        ecoWorld.EcsWorld.Create(
            new RegionRef("region-1"),
            new SpeciesPopulation("species-2", 25),
            new CarryingCapacity(75));

        ISpeciesPopulationView view = new EcoSpeciesPopulationView(ecoWorld);

        var result = await view.GetPopulationAsync("region-1", "species-2", CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("region-1", result.Value.RegionId);
        Assert.Equal("species-2", result.Value.SpeciesId);
        Assert.Equal(25, result.Value.Population);
        Assert.Equal(75, result.Value.Capacity);
    }

    [Fact]
    public async Task GetPopulationsForSpeciesAsync_ReturnsAcrossRegions()
    {
        using var ecoWorld = new EcoWorld("test_world");

        ecoWorld.EcsWorld.Create(
            new RegionRef("region-1"),
            new SpeciesPopulation("species-1", 100),
            new CarryingCapacity(200));

        ecoWorld.EcsWorld.Create(
            new RegionRef("region-2"),
            new SpeciesPopulation("species-1", 50),
            new CarryingCapacity(150));

        ecoWorld.EcsWorld.Create(
            new RegionRef("region-2"),
            new SpeciesPopulation("species-2", 25),
            new CarryingCapacity(75));

        ISpeciesPopulationView view = new EcoSpeciesPopulationView(ecoWorld);

        var results = await view.GetPopulationsForSpeciesAsync("species-1", CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.Contains(results, p => p.RegionId == "region-1" && p.SpeciesId == "species-1" && p.Population == 100 && p.Capacity == 200);
        Assert.Contains(results, p => p.RegionId == "region-2" && p.SpeciesId == "species-1" && p.Population == 50 && p.Capacity == 150);
    }
}
