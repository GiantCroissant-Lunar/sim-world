using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Ecs;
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
    public async Task Reset_SetsTickToZero()
    {
        // Arrange
        using var world = new EcoWorld("test-world");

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

    [Fact]
    public async Task StepAsync_EmitsHabitatFloodStressEvent_ForNewFrequentFloodRegion()
    {
        // Arrange
        var hydrologyView = new TestHydrologyView(new[] { "region_1" });

        using var world = new EcoWorld("test-world", hydrologyView: hydrologyView);

        // Act
        var events = await world.StepAsync();

        // Assert
        var habitatEvent = Assert.Single(events);
        Assert.Equal("HabitatFloodStress", habitatEvent.EventType);
        Assert.Equal("Species", habitatEvent.DomainLayer);
        Assert.Equal("Region", habitatEvent.EntityType);
        Assert.Equal("region_1", habitatEvent.EntityId);
    }

    private sealed class TestHydrologyView : IHydrologyView
    {
        private readonly HashSet<string> _frequentRegions;

        public TestHydrologyView(IEnumerable<string> frequentRegions)
        {
            if (frequentRegions is null) throw new ArgumentNullException(nameof(frequentRegions));
            _frequentRegions = new HashSet<string>(frequentRegions, StringComparer.Ordinal);
        }

        public Task<HydrologyRegionState?> GetHydrologyForRegionAsync(
            string regionId,
            long tick,
            CancellationToken ct = default)
        {
            if (!_frequentRegions.Contains(regionId))
            {
                return Task.FromResult<HydrologyRegionState?>(null);
            }

            var state = new HydrologyRegionState(
                regionId,
                tick,
                LastMegaFloodPeakDischarge: null,
                MaxMegaFloodPeakDischarge: null,
                MegaFloodCount: 3,
                LastMegaFloodSource: null,
                LastMegaFloodErosionImpact: null,
                LastMegaFloodTick: tick - 1);

            return Task.FromResult<HydrologyRegionState?>(state);
        }

        public Task<IReadOnlyList<string>> GetRegionsWithSignificantFloodingAsync(
            long tick,
            double minPeakDischarge,
            CancellationToken ct = default)
        {
            return Task.FromResult((IReadOnlyList<string>)_frequentRegions.ToArray());
        }

        public Task<IReadOnlyList<string>> GetRegionsWithFrequentMegaFloodingAsync(
            long tick,
            int minMegaFloodCount,
            CancellationToken ct = default)
        {
            return Task.FromResult((IReadOnlyList<string>)_frequentRegions.ToArray());
        }
    }
}
