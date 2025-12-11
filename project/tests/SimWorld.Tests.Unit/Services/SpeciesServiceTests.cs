using NSubstitute;
using SimWorld.Abstractions.Ecs;
using SimWorld.Species.Abstractions;
using SimWorld.Species.Services;
using ISpeciesReader = SimWorld.Species.Abstractions.Readers.ISpeciesReader;
using Xunit;

namespace SimWorld.Tests.Unit.Services;

public sealed class SpeciesServiceTests
{
    [Fact]
    public async Task GetByIdAsync_DelegatesToReader()
    {
        var reader = Substitute.For<ISpeciesReader>();
        var populationView = Substitute.For<ISpeciesPopulationView>();
        var service = new Service(reader, populationView);

        await service.GetByIdAsync("species_1", CancellationToken.None);

        await reader.Received(1).GetByIdAsync("species_1", CancellationToken.None);
    }

    [Fact]
    public void GetExtantSpeciesAsync_DelegatesToReader()
    {
        var reader = Substitute.For<ISpeciesReader>();
        var populationView = Substitute.For<ISpeciesPopulationView>();
        var service = new Service(reader, populationView);

        _ = service.GetExtantSpeciesAsync(CancellationToken.None);

        _ = reader.Received(1).GetExtantSpeciesAsync(CancellationToken.None);
    }

    [Fact]
    public async Task CountAsync_DelegatesToReaderAndReturnsResult()
    {
        var reader = Substitute.For<ISpeciesReader>();
        var populationView = Substitute.For<ISpeciesPopulationView>();
        var service = new Service(reader, populationView);

        reader.CountAsync(true, CancellationToken.None).Returns(42);

        var result = await service.CountAsync(true, CancellationToken.None);

        Assert.Equal(42, result);
        await reader.Received(1).CountAsync(true, CancellationToken.None);
    }

    [Fact]
    public async Task GetPopulationsForRegionAsync_DelegatesToPopulationView()
    {
        var reader = Substitute.For<ISpeciesReader>();
        var populationView = Substitute.For<ISpeciesPopulationView>();
        var service = new Service(reader, populationView);

        await service.GetPopulationsForRegionAsync("region-1", CancellationToken.None);

        await populationView.Received(1).GetPopulationsForRegionAsync("region-1", CancellationToken.None);
    }

    [Fact]
    public async Task GetPopulationAsync_DelegatesToPopulationView()
    {
        var reader = Substitute.For<ISpeciesReader>();
        var populationView = Substitute.For<ISpeciesPopulationView>();
        var service = new Service(reader, populationView);

        await service.GetPopulationAsync("region-1", "species-1", CancellationToken.None);

        await populationView.Received(1).GetPopulationAsync("region-1", "species-1", CancellationToken.None);
    }

    [Fact]
    public async Task GetPopulationsForSpeciesAsync_DelegatesToPopulationView()
    {
        var reader = Substitute.For<ISpeciesReader>();
        var populationView = Substitute.For<ISpeciesPopulationView>();
        var service = new Service(reader, populationView);

        await service.GetPopulationsForSpeciesAsync("species-1", CancellationToken.None);

        await populationView.Received(1).GetPopulationsForSpeciesAsync("species-1", CancellationToken.None);
    }
}
