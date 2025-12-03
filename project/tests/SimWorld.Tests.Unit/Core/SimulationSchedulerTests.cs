using System;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Core.Services;
using Xunit;

namespace SimWorld.Tests.Unit.Core;

public sealed class SimulationSchedulerTests
{
    [Fact]
    public void Constructor_sets_initial_phase()
    {
        var scheduler = new SimulationScheduler(SimulationPhase.Biological);

        Assert.Equal(SimulationPhase.Biological, scheduler.CurrentPhase);
    }

    [Fact]
    public void Constructor_defaults_to_geological_phase()
    {
        var scheduler = new SimulationScheduler();

        Assert.Equal(SimulationPhase.Geological, scheduler.CurrentPhase);
    }

    [Theory]
    [InlineData(SimulationPhase.Geological, 1_000_000)]
    [InlineData(SimulationPhase.Biological, 10_000)]
    [InlineData(SimulationPhase.Cultural, 100)]
    [InlineData(SimulationPhase.Political, 10)]
    [InlineData(SimulationPhase.Historical, 1)]
    public void TicksPerCanonicalUnit_returns_expected_scale(SimulationPhase phase, long expectedTicks)
    {
        var scheduler = new SimulationScheduler(phase);

        Assert.Equal(expectedTicks, scheduler.TicksPerCanonicalUnit);
    }

    [Fact]
    public void ActiveDomainLayers_includes_geology_in_geological_phase()
    {
        var scheduler = new SimulationScheduler(SimulationPhase.Geological);

        Assert.Contains("Geology", scheduler.ActiveDomainLayers);
        Assert.Contains("Climate", scheduler.ActiveDomainLayers);
        Assert.Contains("Hydrology", scheduler.ActiveDomainLayers);
        Assert.DoesNotContain("Culture", scheduler.ActiveDomainLayers);
    }

    [Fact]
    public void ActiveDomainLayers_includes_culture_in_cultural_phase()
    {
        var scheduler = new SimulationScheduler(SimulationPhase.Cultural);

        Assert.Contains("Culture", scheduler.ActiveDomainLayers);
        Assert.Contains("Language", scheduler.ActiveDomainLayers);
        Assert.Contains("Settlement", scheduler.ActiveDomainLayers);
    }

    [Fact]
    public void CanTransitionTo_allows_forward_transitions()
    {
        var scheduler = new SimulationScheduler(SimulationPhase.Geological);

        Assert.True(scheduler.CanTransitionTo(SimulationPhase.Biological));
        Assert.True(scheduler.CanTransitionTo(SimulationPhase.Cultural));
        Assert.True(scheduler.CanTransitionTo(SimulationPhase.Political));
        Assert.True(scheduler.CanTransitionTo(SimulationPhase.Historical));
    }

    [Fact]
    public void CanTransitionTo_allows_same_phase()
    {
        var scheduler = new SimulationScheduler(SimulationPhase.Cultural);

        Assert.True(scheduler.CanTransitionTo(SimulationPhase.Cultural));
    }

    [Fact]
    public void CanTransitionTo_disallows_backward_transitions()
    {
        var scheduler = new SimulationScheduler(SimulationPhase.Political);

        Assert.False(scheduler.CanTransitionTo(SimulationPhase.Cultural));
        Assert.False(scheduler.CanTransitionTo(SimulationPhase.Biological));
        Assert.False(scheduler.CanTransitionTo(SimulationPhase.Geological));
    }

    [Fact]
    public async Task TransitionToAsync_changes_phase()
    {
        var scheduler = new SimulationScheduler(SimulationPhase.Geological);

        await scheduler.TransitionToAsync(SimulationPhase.Biological);

        Assert.Equal(SimulationPhase.Biological, scheduler.CurrentPhase);
    }

    [Fact]
    public async Task TransitionToAsync_throws_on_backward_transition()
    {
        var scheduler = new SimulationScheduler(SimulationPhase.Cultural);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => scheduler.TransitionToAsync(SimulationPhase.Geological));
    }

    [Fact]
    public async Task TransitionToAsync_invokes_handler()
    {
        SimulationPhase? capturedFrom = null;
        SimulationPhase? capturedTo = null;

        var scheduler = new SimulationScheduler(
            SimulationPhase.Geological,
            transitionHandler: (from, to, ct) =>
            {
                capturedFrom = from;
                capturedTo = to;
                return Task.CompletedTask;
            });

        await scheduler.TransitionToAsync(SimulationPhase.Biological);

        Assert.Equal(SimulationPhase.Geological, capturedFrom);
        Assert.Equal(SimulationPhase.Biological, capturedTo);
    }

    [Fact]
    public async Task RunTicksAsync_invokes_executor()
    {
        SimulationPhase? capturedPhase = null;
        long? capturedTicks = null;

        var scheduler = new SimulationScheduler(
            SimulationPhase.Cultural,
            tickExecutor: (phase, ticks, ct) =>
            {
                capturedPhase = phase;
                capturedTicks = ticks;
                return Task.CompletedTask;
            });

        await scheduler.RunTicksAsync(100);

        Assert.Equal(SimulationPhase.Cultural, capturedPhase);
        Assert.Equal(100, capturedTicks);
    }

    [Fact]
    public async Task RunTicksAsync_throws_on_zero_ticks()
    {
        var scheduler = new SimulationScheduler();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => scheduler.RunTicksAsync(0));
    }

    [Fact]
    public async Task RunTicksAsync_throws_on_negative_ticks()
    {
        var scheduler = new SimulationScheduler();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => scheduler.RunTicksAsync(-1));
    }

    [Fact]
    public async Task RunPhaseAsync_temporarily_switches_phase()
    {
        SimulationPhase? capturedPhase = null;

        var scheduler = new SimulationScheduler(
            SimulationPhase.Geological,
            tickExecutor: (phase, ticks, ct) =>
            {
                capturedPhase = phase;
                return Task.CompletedTask;
            });

        await scheduler.RunPhaseAsync(SimulationPhase.Cultural, 50);

        // Executor should have run in Cultural phase
        Assert.Equal(SimulationPhase.Cultural, capturedPhase);

        // But scheduler should still be in Geological
        Assert.Equal(SimulationPhase.Geological, scheduler.CurrentPhase);
    }

    [Theory]
    [InlineData(SimulationPhase.Geological, "1 tick = 1 million years")]
    [InlineData(SimulationPhase.Biological, "1 tick = 10,000 years")]
    [InlineData(SimulationPhase.Cultural, "1 tick = 100 years")]
    [InlineData(SimulationPhase.Political, "1 tick = 10 years")]
    [InlineData(SimulationPhase.Historical, "1 tick = 1 year")]
    public void GetTimeScaleDescription_returns_expected(SimulationPhase phase, string expected)
    {
        var description = SimulationScheduler.GetTimeScaleDescription(phase);

        Assert.Equal(expected, description);
    }
}
