using System.Text.Json;
using NSubstitute;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Causality;
using SimWorld.Abstractions.Ecs;
using SimWorld.Abstractions.Readers;
using SimWorld.Ecs.Worlds;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs.Worlds;

/// <summary>
/// Tests for MultiWorldOrchestrator.
/// </summary>
public sealed class MultiWorldOrchestratorTests
{
    private readonly IWorldRegistry _worldRegistry;
    private readonly ITickMapper _tickMapper;
    private readonly IEventStore _eventStore;
    private readonly ICanonicalClock _clock;
    private readonly IPhysicalWorld _physicalWorld;
    private readonly IEcoWorld _ecoWorld;
    private readonly ISocioCulturalWorld _socioCulturalWorld;

    public MultiWorldOrchestratorTests()
    {
        _physicalWorld = Substitute.For<IPhysicalWorld>();
        _ecoWorld = Substitute.For<IEcoWorld>();
        _socioCulturalWorld = Substitute.For<ISocioCulturalWorld>();

        _worldRegistry = Substitute.For<IWorldRegistry>();
        _worldRegistry.Physical.Returns(_physicalWorld);
        _worldRegistry.Eco.Returns(_ecoWorld);
        _worldRegistry.SocioCultural.Returns(_socioCulturalWorld);
        _worldRegistry.GetWorld(Arg.Any<string>()).Returns(info =>
        {
            var name = info.Arg<string>();
            return name switch
            {
                "Physical" => _physicalWorld,
                "Eco" => _ecoWorld,
                "SocioCultural" => _socioCulturalWorld,
                _ => null
            };
        });

        _tickMapper = Substitute.For<ITickMapper>();
        _eventStore = Substitute.For<IEventStore>();
        _clock = Substitute.For<ICanonicalClock>();

        // Setup default returns
        _physicalWorld.StepAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<WorldEvent>>(new List<WorldEvent>()));
        _physicalWorld.InitializeHeightfieldAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<WorldEvent>>(new List<WorldEvent>()));

        _ecoWorld.StepAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<WorldEvent>>(new List<WorldEvent>()));

        _socioCulturalWorld.StepAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<WorldEvent>>(new List<WorldEvent>()));
    }

    [Fact]
    public void Constructor_SetsDefaultConfig_WhenNotProvided()
    {
        // Arrange & Act
        var orchestrator = CreateOrchestrator();

        // Assert
        Assert.NotNull(orchestrator.Config);
        Assert.Equal(10, orchestrator.Config.PhysicalTicksPerCycle);
        Assert.Equal(1, orchestrator.Config.EcoTicksPerCycle);
        Assert.Equal(1, orchestrator.Config.SocioCulturalTicksPerCycle);
        Assert.True(orchestrator.Config.RunCausalityBetweenPhases);
    }

    [Fact]
    public void Constructor_UsesProvidedConfig()
    {
        // Arrange
        var config = new MultiWorldSimulationConfig(5, 2, 3, false);

        // Act
        var orchestrator = CreateOrchestrator(config: config);

        // Assert
        Assert.Equal(5, orchestrator.Config.PhysicalTicksPerCycle);
        Assert.Equal(2, orchestrator.Config.EcoTicksPerCycle);
        Assert.Equal(3, orchestrator.Config.SocioCulturalTicksPerCycle);
        Assert.False(orchestrator.Config.RunCausalityBetweenPhases);
    }

    [Fact]
    public void GlobalTick_StartsAtZero()
    {
        // Arrange & Act
        var orchestrator = CreateOrchestrator();

        // Assert
        Assert.Equal(0, orchestrator.GlobalTick);
    }

    [Fact]
    public async Task InitializeAsync_CallsPhysicalWorldInitializeHeightfield()
    {
        // Arrange
        var orchestrator = CreateOrchestrator();

        // Act
        await orchestrator.InitializeAsync();

        // Assert
        await _physicalWorld.Received(1).InitializeHeightfieldAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task InitializeAsync_ReturnsInitializationEvents()
    {
        // Arrange
        var initEvent = CreateTestEvent("HeightfieldInitialized");
        _physicalWorld.InitializeHeightfieldAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<WorldEvent>>(new List<WorldEvent> { initEvent }));

        var orchestrator = CreateOrchestrator();

        // Act
        var result = await orchestrator.InitializeAsync();

        // Assert
        Assert.Single(result);
        Assert.Equal("HeightfieldInitialized", result[0].EventType);
    }

    [Fact]
    public async Task RunCycleAsync_StepsPhysicalWorld_ConfiguredNumberOfTimes()
    {
        // Arrange
        var config = new MultiWorldSimulationConfig(5, 1, 1, false);
        var orchestrator = CreateOrchestrator(config: config);

        // Act
        await orchestrator.RunCycleAsync();

        // Assert
        await _physicalWorld.Received(5).StepAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RunCycleAsync_StepsEcoWorld_ConfiguredNumberOfTimes()
    {
        // Arrange
        var config = new MultiWorldSimulationConfig(1, 3, 1, false);
        var orchestrator = CreateOrchestrator(config: config);

        // Act
        await orchestrator.RunCycleAsync();

        // Assert
        await _ecoWorld.Received(3).StepAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RunCycleAsync_StepsSocioCulturalWorld_ConfiguredNumberOfTimes()
    {
        // Arrange
        var config = new MultiWorldSimulationConfig(1, 1, 2, false);
        var orchestrator = CreateOrchestrator(config: config);

        // Act
        await orchestrator.RunCycleAsync();

        // Assert
        await _socioCulturalWorld.Received(2).StepAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RunCycleAsync_IncrementsGlobalTick()
    {
        // Arrange
        var orchestrator = CreateOrchestrator();
        Assert.Equal(0, orchestrator.GlobalTick);

        // Act
        await orchestrator.RunCycleAsync();

        // Assert
        Assert.Equal(1, orchestrator.GlobalTick);
    }

    [Fact]
    public async Task RunCycleAsync_AdvancesClock()
    {
        // Arrange
        var orchestrator = CreateOrchestrator();

        // Act
        await orchestrator.RunCycleAsync();

        // Assert
        _clock.Received(1).Advance();
    }

    [Fact]
    public async Task RunCycleAsync_PersistsEvents_ToEventStore()
    {
        // Arrange
        var physicalEvent = CreateTestEvent("ErosionEpoch");
        _physicalWorld.StepAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<WorldEvent>>(new List<WorldEvent> { physicalEvent }));

        var config = new MultiWorldSimulationConfig(1, 0, 0, false);
        var orchestrator = CreateOrchestrator(config: config);

        // Act
        await orchestrator.RunCycleAsync();

        // Assert
        await _eventStore.Received(1).AppendEvent(physicalEvent, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RunCycleAsync_ReturnsAllEvents()
    {
        // Arrange
        var physicalEvent = CreateTestEvent("ErosionEpoch");
        var ecoEvent = CreateTestEvent("PopulationGrowth");
        var socioEvent = CreateTestEvent("CultureDrift");

        _physicalWorld.StepAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<WorldEvent>>(new List<WorldEvent> { physicalEvent }));
        _ecoWorld.StepAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<WorldEvent>>(new List<WorldEvent> { ecoEvent }));
        _socioCulturalWorld.StepAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<WorldEvent>>(new List<WorldEvent> { socioEvent }));

        var config = new MultiWorldSimulationConfig(1, 1, 1, false);
        var orchestrator = CreateOrchestrator(config: config);

        // Act
        var result = await orchestrator.RunCycleAsync();

        // Assert
        Assert.Equal(3, result.Count);
    }

    [Fact]
    public async Task RunUntilAsync_StopsWhenConditionMet()
    {
        // Arrange
        var orchestrator = CreateOrchestrator();

        // Act
        var result = await orchestrator.RunUntilAsync(tick => tick >= 5, maxTicks: 100);

        // Assert
        Assert.Equal(SimulationStopReason.ConditionMet, result.StopReason);
        Assert.Equal(5, result.FinalGlobalTick);
    }

    [Fact]
    public async Task RunUntilAsync_StopsWhenMaxTicksReached()
    {
        // Arrange
        var orchestrator = CreateOrchestrator();

        // Act
        var result = await orchestrator.RunUntilAsync(_ => false, maxTicks: 3);

        // Assert
        Assert.Equal(SimulationStopReason.MaxTicksReached, result.StopReason);
        Assert.Equal(3, result.FinalGlobalTick);
    }

    [Fact]
    public async Task RunUntilAsync_StopsWhenCancelled()
    {
        // Arrange
        var orchestrator = CreateOrchestrator();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act
        var result = await orchestrator.RunUntilAsync(_ => false, maxTicks: 100, cts.Token);

        // Assert
        Assert.Equal(SimulationStopReason.Cancelled, result.StopReason);
    }

    [Fact]
    public async Task RunUntilAsync_CollectsAllEvents()
    {
        // Arrange
        var physicalEvent = CreateTestEvent("ErosionEpoch");
        _physicalWorld.StepAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<WorldEvent>>(new List<WorldEvent> { physicalEvent }));

        var config = new MultiWorldSimulationConfig(1, 0, 0, false);
        var orchestrator = CreateOrchestrator(config: config);

        // Act
        var result = await orchestrator.RunUntilAsync(_ => false, maxTicks: 3);

        // Assert
        Assert.Equal(3, result.Events.Count);
    }

    [Fact]
    public void SetWorldEnabled_DisablesWorld()
    {
        // Arrange
        var orchestrator = CreateOrchestrator();

        // Act
        orchestrator.SetWorldEnabled("Physical", false);

        // Assert
        _physicalWorld.Received(1).SetEnabled(false);
    }

    [Fact]
    public void SetWorldEnabled_EnablesWorld()
    {
        // Arrange
        var orchestrator = CreateOrchestrator();

        // Act
        orchestrator.SetWorldEnabled("Eco", true);

        // Assert
        _ecoWorld.Received(1).SetEnabled(true);
    }

    [Fact]
    public async Task RunCycleAsync_RunsCausalityEngine_WhenConfigured()
    {
        // Arrange
        var causalityEngine = Substitute.For<ICausalityEngine>();
        var worldStateReader = Substitute.For<IWorldStateReader>();

        causalityEngine.EvaluateAsync(Arg.Any<WorldEvent>(), Arg.Any<IWorldStateReader>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<TriggeredEvent>>(new List<TriggeredEvent>()));

        var physicalEvent = CreateTestEvent("ErosionEpoch");
        _physicalWorld.StepAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<WorldEvent>>(new List<WorldEvent> { physicalEvent }));

        var config = new MultiWorldSimulationConfig(1, 0, 0, true); // RunCausalityBetweenPhases = true
        var orchestrator = CreateOrchestrator(config: config, causalityEngine: causalityEngine, worldStateReader: worldStateReader);

        // Act
        await orchestrator.RunCycleAsync();

        // Assert
        await causalityEngine.Received(1).EvaluateAsync(physicalEvent, worldStateReader, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RunCycleAsync_SkipsCausality_WhenNotConfigured()
    {
        // Arrange
        var causalityEngine = Substitute.For<ICausalityEngine>();
        var worldStateReader = Substitute.For<IWorldStateReader>();

        var config = new MultiWorldSimulationConfig(1, 0, 0, false); // RunCausalityBetweenPhases = false
        var orchestrator = CreateOrchestrator(config: config, causalityEngine: causalityEngine, worldStateReader: worldStateReader);

        // Act
        await orchestrator.RunCycleAsync();

        // Assert
        await causalityEngine.DidNotReceive().EvaluateAsync(
            Arg.Any<WorldEvent>(),
            Arg.Any<IWorldStateReader>(),
            Arg.Any<CancellationToken>());
    }

    private MultiWorldOrchestrator CreateOrchestrator(
        MultiWorldSimulationConfig? config = null,
        ICausalityEngine? causalityEngine = null,
        IWorldStateReader? worldStateReader = null)
    {
        return new MultiWorldOrchestrator(
            _worldRegistry,
            _tickMapper,
            _eventStore,
            _clock,
            "test-world",
            causalityEngine,
            worldStateReader,
            config);
    }

    private static WorldEvent CreateTestEvent(string eventType)
    {
        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = "test-world",
            SchemaVersion = 1,
            Tick = 1,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = eventType,
            DomainLayer = "Test",
            EntityType = "TestEntity",
            EntityId = "test-1",
            Payload = JsonDocument.Parse("{}"),
            PreviousHash = null,
            Hash = "testhash"
        };
    }
}
