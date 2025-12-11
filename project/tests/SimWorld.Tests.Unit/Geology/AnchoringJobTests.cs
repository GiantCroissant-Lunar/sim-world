using SimWorld.Geology.Jobs;
using SimWorld.WebGpu;
using Xunit;

namespace SimWorld.Tests.Unit.Geology;

/// <summary>
/// Unit tests for <see cref="AnchoringJob"/> (RFC-015 §7.3).
/// </summary>
public class AnchoringJobTests
{
    [Fact]
    public void AnchoringJob_ShouldHaveCorrectJobType()
    {
        var job = CreateTestJob();

        Assert.Equal("Anchoring", job.JobType);
    }

    [Fact]
    public void AnchoringJob_ShouldCalculateDispatchSize_For16x16Workgroups()
    {
        var job = CreateTestJob(gridWidth: 100, gridHeight: 100);

        var (x, y, z) = job.DispatchSize;

        // (100 + 15) / 16 = 7
        Assert.Equal(7u, x);
        Assert.Equal(7u, y);
        Assert.Equal(1u, z);
    }

    [Fact]
    public void AnchoringJob_ShouldCalculateDispatchSize_ForLargeGrid()
    {
        var job = CreateTestJob(gridWidth: 2048, gridHeight: 2048);

        var (x, y, z) = job.DispatchSize;

        Assert.Equal(128u, x);
        Assert.Equal(128u, y);
        Assert.Equal(1u, z);
    }

    [Fact]
    public void AnchoringJob_ShouldHaveCorrectInputBuffers()
    {
        var job = CreateTestJob(previousBufferId: 10, nextBufferId: 20);

        Assert.Equal(2, job.InputBuffers.Count);
        Assert.Equal("previous_keyframe", job.InputBuffers[0].Name);
        Assert.Equal(10, job.InputBuffers[0].BufferId);
        Assert.Equal("next_keyframe", job.InputBuffers[1].Name);
        Assert.Equal(20, job.InputBuffers[1].BufferId);
    }

    [Fact]
    public void AnchoringJob_ShouldHaveCorrectOutputBuffer()
    {
        var job = CreateTestJob(simulatedBufferId: 5);

        Assert.Single(job.OutputBuffers);
        Assert.Equal("simulated", job.OutputBuffers[0].Name);
        Assert.Equal(5, job.OutputBuffers[0].BufferId);
    }

    [Fact]
    public void AnchoringJob_ShouldIncludeAllParameters()
    {
        var job = CreateTestJob(
            interpolationFraction: 0.5f,
            anchorStrength: 0.8f,
            maxDriftMeters: 100f,
            lockBathymetry: true);

        var @params = job.Parameters;

        Assert.Equal(0.5f, @params["interpolation_fraction"]);
        Assert.Equal(0.8f, @params["anchor_strength"]);
        Assert.Equal(100f, @params["max_drift_meters"]);
        Assert.Equal(1u, @params["lock_bathymetry"]);
    }

    [Fact]
    public void AnchoringJob_LockBathymetry_ShouldBeZero_WhenFalse()
    {
        var job = CreateTestJob(lockBathymetry: false);

        Assert.Equal(0u, job.Parameters["lock_bathymetry"]);
    }

    [Fact]
    public void AnchoringJob_Create_ShouldBuildCorrectJob()
    {
        var job = AnchoringJob.Create(
            simulatedBufferId: 1,
            previousKeyframeBufferId: 2,
            nextKeyframeBufferId: 3,
            gridWidth: 512,
            gridHeight: 512,
            interpolationFraction: 0.25f,
            anchorStrength: 0.6f,
            maxDriftMeters: 50f,
            lockBathymetry: true,
            seed: 12345,
            seaLevelMeters: 0f);

        Assert.Equal(1, job.SimulatedBufferId);
        Assert.Equal(2, job.PreviousKeyframeBufferId);
        Assert.Equal(3, job.NextKeyframeBufferId);
        Assert.Equal(512u, job.GridWidth);
        Assert.Equal(512u, job.GridHeight);
        Assert.Equal(0.25f, job.InterpolationFraction);
        Assert.Equal(0.6f, job.AnchorStrength);
        Assert.Equal(50f, job.MaxDriftMeters);
        Assert.True(job.LockBathymetry);
        Assert.Equal(12345u, job.Seed);
    }

    [Fact]
    public void AnchoringJob_BufferSizes_ShouldMatchGridDimensions()
    {
        var job = CreateTestJob(gridWidth: 256, gridHeight: 256);

        var expectedSize = 256 * 256 * sizeof(float);

        Assert.All(job.InputBuffers, b => Assert.Equal(expectedSize, b.Size));
        Assert.All(job.OutputBuffers, b => Assert.Equal(expectedSize, b.Size));
    }

    private static AnchoringJob CreateTestJob(
        int simulatedBufferId = 1,
        int previousBufferId = 2,
        int nextBufferId = 3,
        uint gridWidth = 256,
        uint gridHeight = 256,
        float interpolationFraction = 0.5f,
        float anchorStrength = 0.5f,
        float maxDriftMeters = 100f,
        bool lockBathymetry = true,
        uint seed = 42)
    {
        return new AnchoringJob
        {
            SimulatedBufferId = simulatedBufferId,
            PreviousKeyframeBufferId = previousBufferId,
            NextKeyframeBufferId = nextBufferId,
            GridWidth = gridWidth,
            GridHeight = gridHeight,
            InterpolationFraction = interpolationFraction,
            AnchorStrength = anchorStrength,
            MaxDriftMeters = maxDriftMeters,
            LockBathymetry = lockBathymetry,
            Seed = seed
        };
    }
}
