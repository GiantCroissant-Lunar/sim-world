using System;
using System.Threading.Tasks;
using NSubstitute;
using SimWorld.Abstractions;
using SimWorld.Geology.Abstractions;
using SimWorld.Geology.Ecs.Geology;
using Xunit;

namespace SimWorld.Tests.Unit.Geology;

public class HeightfieldSimulatorTests
{
    private readonly TectonicEngine _tectonicEngine;
    private readonly ErosionEngine _erosionEngine;
    private readonly ITerrainKeyframeService _keyframeService;
    private readonly IHeightfieldKeyframeStore _keyframeStore;
    private readonly HeightfieldSimulator _simulator;

    public HeightfieldSimulatorTests()
    {
        _tectonicEngine = new TectonicEngine();
        _erosionEngine = new ErosionEngine();
        _keyframeService = Substitute.For<ITerrainKeyframeService>();
        _keyframeStore = Substitute.For<IHeightfieldKeyframeStore>();

        _simulator = new HeightfieldSimulator(
            _tectonicEngine,
            _erosionEngine,
            _keyframeService,
            _keyframeStore);
    }

    [Fact]
    public async Task SimulateAsync_ShouldApplyAnchoring_WhenKeyframesExist()
    {
        // Arrange
        var world = CreateTestWorld();

        // Setup keyframe service to return an interval
        var prevKeyframe = new TerrainKeyframe
        {
            Id = "k1",
            WorldId = world.Id,
            Tick = 0,
            SourceKind = TerrainKeyframeSourceKind.ExternalDataset,
            HeightfieldChecksum = "chk1",
            Anchoring = TerrainAnchoringConfig.Default
        };
        var nextKeyframe = new TerrainKeyframe
        {
            Id = "k2",
            WorldId = world.Id,
            Tick = 100,
            SourceKind = TerrainKeyframeSourceKind.ExternalDataset,
            HeightfieldChecksum = "chk2",
            Anchoring = TerrainAnchoringConfig.Default
        };

        _keyframeService.GetActiveInterval(world.Id, world.CurrentTick)
            .Returns((prevKeyframe, nextKeyframe, 0.5f)); // 50% interpolation

        // Setup anchoring config
        _keyframeService.GetAnchoringConfig(world.Id, world.CurrentTick)
            .Returns(new TerrainAnchoringConfig
            {
                AnchorStrength = 1.0f, // Full strength for easy assertion
                MaxDriftClu = 100.0f,
                LockBathymetry = false
            });

        // Setup keyframe store data
        // Resolution is 512x512
        int resolution = HeightfieldSimulator.Resolution;
        var prevData = new float[resolution * resolution];
        var nextData = new float[resolution * resolution];

        // Set a specific point to verify
        int testIdx = 0; // (0,0)
        prevData[testIdx] = 10.0f;
        nextData[testIdx] = 30.0f;

        _keyframeStore.GetKeyframeBufferAsync("k1")
            .Returns(new KeyframeBuffer { BufferId = 1, Width = resolution, Height = resolution, CpuData = prevData });
        _keyframeStore.GetKeyframeBufferAsync("k2")
            .Returns(new KeyframeBuffer { BufferId = 2, Width = resolution, Height = resolution, CpuData = nextData });

        // Act
        var result = await _simulator.SimulateAsync(world, 1.0f);

        // Assert
        // Expected: Lerp(10, 30, 0.5) = 20.
        // Current heightmap starts at 0.
        // Diff = Target(20) - Current(0) = 20.
        // Anchored = Current(0) + Strength(1.0) * Diff(20) = 20.
        Assert.Equal(20.0f, result[0, 0]);
    }

    [Fact]
    public async Task SimulateAsync_ShouldSkipAnchoring_WhenStrengthIsZero()
    {
        // Arrange
        var world = CreateTestWorld();

        var prevKeyframe = new TerrainKeyframe
        {
            Id = "k1",
            WorldId = world.Id,
            Tick = 0,
            SourceKind = TerrainKeyframeSourceKind.ExternalDataset,
            HeightfieldChecksum = "chk1",
            Anchoring = TerrainAnchoringConfig.Default
        };

        _keyframeService.GetActiveInterval(world.Id, world.CurrentTick)
            .Returns((prevKeyframe, null, 0.0f));

        _keyframeService.GetAnchoringConfig(world.Id, world.CurrentTick)
            .Returns(new TerrainAnchoringConfig
            {
                AnchorStrength = 0.0f
            });

        // Act
        var result = await _simulator.SimulateAsync(world, 1.0f);

        // Assert
        // Should remain 0 as initialized
        Assert.Equal(0.0f, result[0, 0]);
        // Should not access keyframe store
        await _keyframeStore.DidNotReceive().GetKeyframeBufferAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task SimulateAsync_ShouldRespectMaxDrift()
    {
        // Arrange
        var world = CreateTestWorld();

        var prevKeyframe = new TerrainKeyframe
        {
            Id = "k1",
            WorldId = world.Id,
            Tick = 0,
            SourceKind = TerrainKeyframeSourceKind.ExternalDataset,
            HeightfieldChecksum = "chk1",
            Anchoring = TerrainAnchoringConfig.Default
        };

        _keyframeService.GetActiveInterval(world.Id, world.CurrentTick)
            .Returns((prevKeyframe, null, 0.0f));

        _keyframeService.GetAnchoringConfig(world.Id, world.CurrentTick)
            .Returns(new TerrainAnchoringConfig
            {
                AnchorStrength = 1.0f,
                MaxDriftClu = 5.0f // Clamp diff to 5
            });

        int resolution = HeightfieldSimulator.Resolution;
        var prevData = new float[resolution * resolution];
        prevData[0] = 50.0f; // Target is 50

        _keyframeStore.GetKeyframeBufferAsync("k1")
            .Returns(new KeyframeBuffer { BufferId = 1, Width = resolution, Height = resolution, CpuData = prevData });

        // Act
        var result = await _simulator.SimulateAsync(world, 1.0f);

        // Assert
        // Current = 0. Target = 50. Diff = 50.
        // MaxDrift = 5.
        // Clamped Diff = 5.
        // Result = 0 + 1.0 * 5 = 5.
        Assert.Equal(5.0f, result[0, 0]);
    }

    [Fact]
    public async Task SimulateAsync_ShouldRespectLockBathymetry()
    {
        // Arrange
        var world = CreateTestWorld();

        var prevKeyframe = new TerrainKeyframe
        {
            Id = "k1",
            WorldId = world.Id,
            Tick = 0,
            SourceKind = TerrainKeyframeSourceKind.ExternalDataset,
            HeightfieldChecksum = "chk1",
            Anchoring = TerrainAnchoringConfig.Default
        };

        _keyframeService.GetActiveInterval(world.Id, world.CurrentTick)
            .Returns((prevKeyframe, null, 0.0f));

        _keyframeService.GetAnchoringConfig(world.Id, world.CurrentTick)
            .Returns(new TerrainAnchoringConfig
            {
                AnchorStrength = 1.0f,
                MaxDriftClu = 100.0f,
                LockBathymetry = true
            });

        int resolution = HeightfieldSimulator.Resolution;
        var prevData = new float[resolution * resolution];

        // Scenario: Current is 0 (Land/Sea boundary, >=0 is Land).
        // Let's manually set current to something slightly positive (Land)
        // Note: We can't easily set internal state of simulator,
        // but we know it starts at 0. 0 is >= 0, so it is Land.
        // Target is -50 (Deep Ocean).
        prevData[0] = -50.0f;

        _keyframeStore.GetKeyframeBufferAsync("k1")
            .Returns(new KeyframeBuffer { BufferId = 1, Width = resolution, Height = resolution, CpuData = prevData });

        // Act
        var result = await _simulator.SimulateAsync(world, 1.0f);

        // Assert
        // Current (0) is Land. Target (-50) is Ocean.
        // Anchoring pulls it to -50.
        // LockBathymetry should prevent flip.
        // Should clamp to epsilon (0.001f) to stay Land.
        Assert.Equal(0.001f, result[0, 0]);
    }

    private static World CreateTestWorld()
    {
        return new World
        {
            Id = "test_world",
            Seed = 12345,
            CurrentTick = 50,
            CurrentPhase = "Geological",
            GenesisHash = "hash1",
            CurrentHash = "hash2",
            CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };
    }
}
