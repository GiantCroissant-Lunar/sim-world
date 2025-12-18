using Microsoft.Extensions.Logging.Abstractions;
using SimWorld.Geology.Gpu.Jobs;
using SimWorld.WebGpu;
using SimWorld.WebGpu.Core;
using Xunit;

namespace SimWorld.Tests.Unit.WebGpu;

/// <summary>
/// Tests for the CPU fallback GPU job scheduler (RFC-013).
/// </summary>
public sealed class CpuJobSchedulerTests : IDisposable
{
    private readonly CpuBufferManager _bufferManager;
    private readonly CpuJobScheduler _scheduler;

    public CpuJobSchedulerTests()
    {
        _bufferManager = new CpuBufferManager(NullLogger<CpuBufferManager>.Instance);
        _scheduler = new CpuJobScheduler(_bufferManager, NullLogger<CpuJobScheduler>.Instance);
    }

    public void Dispose()
    {
        _bufferManager.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void IsAvailable_ReturnsTrue()
    {
        Assert.True(_scheduler.IsAvailable);
    }

    [Fact]
    public void Capabilities_ReturnsCpuFallback()
    {
        Assert.Equal("CPU Fallback", _scheduler.Capabilities.DeviceName);
        Assert.Equal("CPU", _scheduler.Capabilities.BackendType);
    }

    [Fact]
    public async Task ExecuteAsync_ErosionJob_ProcessesCells()
    {
        // Arrange
        const int width = 64;
        const int height = 64;
        const int cellCount = width * height;

        var heightfieldId = _bufferManager.AllocateBuffer(cellCount * sizeof(float), BufferUsage.Storage);
        var waterId = _bufferManager.AllocateBuffer(cellCount * sizeof(float), BufferUsage.Storage);
        var sedimentId = _bufferManager.AllocateBuffer(cellCount * sizeof(float), BufferUsage.Storage);

        // Initialize heightfield with some values
        var initialHeights = new float[cellCount];
        for (int i = 0; i < cellCount; i++)
            initialHeights[i] = 100f + (i % 10);
        await _bufferManager.UploadAsync(heightfieldId, initialHeights.AsMemory());

        var job = new ErosionJob
        {
            HeightfieldBufferId = heightfieldId,
            WaterMapBufferId = waterId,
            SedimentMapBufferId = sedimentId,
            GridWidth = width,
            GridHeight = height,
            Iterations = 1,
            RainRate = 0.01f,
            Evaporation = 0.001f,
            SedimentCapacity = 0.1f,
            ErosionSpeed = 0.01f,
            DepositSpeed = 0.01f,
            ThermalRate = 0.01f,
            Seed = 42
        };

        // Act
        var result = await _scheduler.ExecuteAsync(job);

        // Assert
        Assert.True(result.Success);
        Assert.Equal("Erosion", result.JobType);
        Assert.Equal(cellCount, result.Stats.TotalCellsProcessed);
        Assert.True(result.ExecutionTime.TotalMilliseconds > 0);
    }

    [Fact]
    public async Task ExecuteBatchAsync_MultipleJobs_ExecutesInParallel()
    {
        // Arrange
        const int width = 32;
        const int height = 32;
        const int cellCount = width * height;

        var jobs = new List<IGpuJob>();
        for (int i = 0; i < 3; i++)
        {
            var hId = _bufferManager.AllocateBuffer(cellCount * sizeof(float), BufferUsage.Storage);
            var wId = _bufferManager.AllocateBuffer(cellCount * sizeof(float), BufferUsage.Storage);
            var sId = _bufferManager.AllocateBuffer(cellCount * sizeof(float), BufferUsage.Storage);

            jobs.Add(new ErosionJob
            {
                HeightfieldBufferId = hId,
                WaterMapBufferId = wId,
                SedimentMapBufferId = sId,
                GridWidth = width,
                GridHeight = height,
                Iterations = 1,
                RainRate = 0.01f,
                Evaporation = 0.001f,
                SedimentCapacity = 0.1f,
                ErosionSpeed = 0.01f,
                DepositSpeed = 0.01f,
                ThermalRate = 0.01f,
                Seed = (uint)(42 + i)
            });
        }

        // Act
        var results = await _scheduler.ExecuteBatchAsync(jobs);

        // Assert
        Assert.Equal(3, results.Count);
        Assert.All(results, r => Assert.True(r.Success));
    }

    [Fact]
    public async Task ExecuteAsync_DeterministicResults_SameSeedProducesSameOutput()
    {
        // Arrange
        const int width = 32;
        const int height = 32;
        const int cellCount = width * height;
        const uint seed = 12345;

        // Run first time
        var hId1 = _bufferManager.AllocateBuffer(cellCount * sizeof(float), BufferUsage.Storage);
        var wId1 = _bufferManager.AllocateBuffer(cellCount * sizeof(float), BufferUsage.Storage);
        var sId1 = _bufferManager.AllocateBuffer(cellCount * sizeof(float), BufferUsage.Storage);

        var initialHeights = new float[cellCount];
        for (int i = 0; i < cellCount; i++)
            initialHeights[i] = 100f;
        await _bufferManager.UploadAsync(hId1, initialHeights.AsMemory());

        var job1 = new ErosionJob
        {
            HeightfieldBufferId = hId1,
            WaterMapBufferId = wId1,
            SedimentMapBufferId = sId1,
            GridWidth = width,
            GridHeight = height,
            Iterations = 1,
            RainRate = 0.01f,
            Evaporation = 0.001f,
            SedimentCapacity = 0.1f,
            ErosionSpeed = 0.01f,
            DepositSpeed = 0.01f,
            ThermalRate = 0.01f,
            Seed = seed
        };

        var result1 = await _scheduler.ExecuteAsync(job1);
        var heights1 = await _bufferManager.DownloadFloatsAsync(hId1);

        // Run second time with same seed
        var hId2 = _bufferManager.AllocateBuffer(cellCount * sizeof(float), BufferUsage.Storage);
        var wId2 = _bufferManager.AllocateBuffer(cellCount * sizeof(float), BufferUsage.Storage);
        var sId2 = _bufferManager.AllocateBuffer(cellCount * sizeof(float), BufferUsage.Storage);
        await _bufferManager.UploadAsync(hId2, initialHeights.AsMemory());

        var job2 = new ErosionJob
        {
            HeightfieldBufferId = hId2,
            WaterMapBufferId = wId2,
            SedimentMapBufferId = sId2,
            GridWidth = width,
            GridHeight = height,
            Iterations = 1,
            RainRate = 0.01f,
            Evaporation = 0.001f,
            SedimentCapacity = 0.1f,
            ErosionSpeed = 0.01f,
            DepositSpeed = 0.01f,
            ThermalRate = 0.01f,
            Seed = seed
        };

        var result2 = await _scheduler.ExecuteAsync(job2);
        var heights2 = await _bufferManager.DownloadFloatsAsync(hId2);

        // Assert - same seed should produce same results (RFC-013 §6.3)
        Assert.Equal(result1.Stats.MeanValue, result2.Stats.MeanValue, precision: 6);
        for (int i = 0; i < cellCount; i++)
        {
            Assert.Equal(heights1.Span[i], heights2.Span[i], precision: 6);
        }
    }
}
