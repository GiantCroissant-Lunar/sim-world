using System.Threading.Tasks;
using NSubstitute;
using SimWorld.Abstractions;
using SimWorld.Abstractions.EventSourcing;
using SimWorld.Abstractions.Events;
using SimWorld.Geology.Abstractions;
using SimWorld.Geology.Ecs;
using SimWorld.Geology.Ecs.Geology;
using SimWorld.Geology.Ecs.Systems;
using Xunit;

namespace SimWorld.Tests.Unit.Geology;

public class GeologySystemTests
{
    private readonly HeightfieldSimulator _simulator;
    private readonly IGeologyRepository _repository;
    private readonly IEventStore _eventStore;
    private readonly ISignificancePolicy _policy;
    private readonly TerrainSourceManager _sourceManager;
    private readonly GeologySystem _system;

    public GeologySystemTests()
    {
        _simulator = Substitute.For<HeightfieldSimulator>(
            Substitute.For<TectonicEngine>(),
            Substitute.For<ErosionEngine>(),
            Substitute.For<ITerrainKeyframeService>(),
            Substitute.For<IHeightfieldKeyframeStore>());

        // Configure simulator to return a dummy heightmap by default to avoid NREs if real method is called
        // and to ensure we have a valid return object.
        _simulator.SimulateAsync(Arg.Any<World>(), Arg.Any<float>())
            .Returns(Task.FromResult(new float[10, 10]));

        _repository = Substitute.For<IGeologyRepository>();
        _eventStore = Substitute.For<IEventStore>();
        _policy = Substitute.For<ISignificancePolicy>();
        _sourceManager = new TerrainSourceManager();

        _system = new GeologySystem(
            _simulator,
            _repository,
            _eventStore,
            _policy,
            _sourceManager);
    }

    [Fact]
    public async Task UpdateAsync_ShouldCallSimulator()
    {
        // Arrange
        var world = new World
        {
            Id = "test_world",
            Seed = 123,
            CurrentTick = 100,
            CurrentPhase = "Geological",
            GenesisHash = "hash1",
            CurrentHash = "hash2",
            CreatedAt = 0,
            UpdatedAt = 0
        };

        // Act
        await _system.UpdateAsync(world, 1.0f);

        // Assert
        await _simulator.Received(1).SimulateAsync(world, 1.0f);
    }
}
