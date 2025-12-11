using System.Diagnostics;
using Microsoft.Extensions.Logging;
using SimWorld.WebGpu;

namespace SimWorld.WebGpu.Core;

/// <summary>
/// CPU-based job scheduler for fallback when GPU is not available (RFC-013 §10.2).
/// Executes compute jobs on CPU with same interface as GPU scheduler.
/// Note: CPU fallback may produce slightly different floating-point results (RFC-013 §10.2 Determinism Policy).
/// </summary>
public sealed class CpuJobScheduler : IGpuJobScheduler
{
    private readonly CpuBufferManager _bufferManager;
    private readonly ILogger<CpuJobScheduler> _logger;
    private readonly Dictionary<string, Func<IGpuJob, CpuBufferManager, GpuJobStats>> _jobHandlers = new();

    public CpuJobScheduler(CpuBufferManager bufferManager, ILogger<CpuJobScheduler> logger)
    {
        _bufferManager = bufferManager;
        _logger = logger;

        // Register built-in job handlers
        RegisterDefaultHandlers();
    }

    public bool IsAvailable => true;

    public GpuCapabilities Capabilities => new(
        DeviceName: "CPU Fallback",
        BackendType: "CPU",
        MaxBufferSize: uint.MaxValue,
        MaxComputeWorkgroupSizeX: 256,
        MaxComputeWorkgroupSizeY: 256,
        MaxComputeWorkgroupSizeZ: 64,
        MaxComputeInvocationsPerWorkgroup: 256
    );

    public event Action<GpuError>? OnError;

    /// <summary>Register a custom job handler for a job type.</summary>
    public void RegisterJobHandler(string jobType, Func<IGpuJob, CpuBufferManager, GpuJobStats> handler)
    {
        _jobHandlers[jobType] = handler;
    }

    public async Task<GpuJobResult> ExecuteAsync(IGpuJob job, CancellationToken ct = default)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            if (!_jobHandlers.TryGetValue(job.JobType, out var handler))
            {
                _logger.LogWarning("No CPU handler for job type {JobType}, using default pass-through", job.JobType);
                handler = DefaultPassthroughHandler;
            }

            // Execute on thread pool to avoid blocking
            var stats = await Task.Run(() => handler(job, _bufferManager), ct);

            stopwatch.Stop();

            _logger.LogDebug(
                "CPU job {JobType} completed in {Elapsed}ms, {Cells} cells processed",
                job.JobType,
                stopwatch.ElapsedMilliseconds,
                stats.TotalCellsProcessed);

            return new GpuJobResult(
                job.JobType,
                true,
                stopwatch.Elapsed,
                stats
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to execute CPU job {JobType}", job.JobType);
            OnError?.Invoke(new ValidationError(ex.Message, ex.ToString()));

            return new GpuJobResult(
                job.JobType,
                false,
                stopwatch.Elapsed,
                CreateEmptyStats(),
                ex.Message
            );
        }
    }

    public async Task<IReadOnlyList<GpuJobResult>> ExecuteBatchAsync(
        IReadOnlyList<IGpuJob> jobs,
        CancellationToken ct = default)
    {
        // Execute in parallel on CPU
        var tasks = jobs.Select(job => ExecuteAsync(job, ct));
        var results = await Task.WhenAll(tasks);
        return results;
    }

    private void RegisterDefaultHandlers()
    {
        _jobHandlers["Erosion"] = ExecuteErosionCpu;
        _jobHandlers["Tectonics"] = ExecuteTectonicsCpu;
        _jobHandlers["Climate"] = ExecuteClimateCpu;
    }

    private GpuJobStats ExecuteErosionCpu(IGpuJob job, CpuBufferManager buffers)
    {
        var parameters = job.Parameters;
        var gridWidth = Convert.ToInt32(parameters["grid_width"]);
        var gridHeight = Convert.ToInt32(parameters["grid_height"]);
        var rainRate = Convert.ToSingle(parameters["rain_rate"]);
        var evaporation = Convert.ToSingle(parameters["evaporation"]);
        var seed = Convert.ToUInt32(parameters["seed"]);

        // Get buffer spans
        var heightfield = buffers.GetFloatSpan(job.OutputBuffers[0].BufferId);
        var water = buffers.GetFloatSpan(job.OutputBuffers[1].BufferId);
        var sediment = buffers.GetFloatSpan(job.OutputBuffers[2].BufferId);

        float totalMoved = 0;
        float minHeight = float.MaxValue, maxHeight = float.MinValue;

        // Simple erosion simulation
        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                int idx = y * gridWidth + x;

                // Add rain
                float rain = DeterministicRandom(seed, (uint)x, (uint)y) * rainRate;
                water[idx] += rain;

                // Simple erosion based on neighbors
                if (x > 0 && x < gridWidth - 1 && y > 0 && y < gridHeight - 1)
                {
                    float h = heightfield[idx];
                    float hLeft = heightfield[idx - 1];
                    float hRight = heightfield[idx + 1];
                    float hUp = heightfield[idx - gridWidth];
                    float hDown = heightfield[idx + gridWidth];

                    float slope = h - Math.Min(Math.Min(hLeft, hRight), Math.Min(hUp, hDown));
                    if (slope > 0 && water[idx] > 0.001f)
                    {
                        float erode = Math.Min(slope * 0.01f * water[idx], h * 0.01f);
                        heightfield[idx] -= erode;
                        sediment[idx] += erode;
                        totalMoved += erode;
                    }
                }

                // Evaporation
                water[idx] = Math.Max(0, water[idx] - evaporation);

                // Deposit sediment
                if (water[idx] < 0.001f && sediment[idx] > 0)
                {
                    float deposit = sediment[idx] * 0.5f;
                    heightfield[idx] += deposit;
                    sediment[idx] -= deposit;
                }

                if (heightfield[idx] < minHeight) minHeight = heightfield[idx];
                if (heightfield[idx] > maxHeight) maxHeight = heightfield[idx];
            }
        }

        return new GpuJobStats(
            TotalCellsProcessed: gridWidth * gridHeight,
            MinValue: minHeight,
            MaxValue: maxHeight,
            MeanValue: (minHeight + maxHeight) / 2,
            CustomMetrics: new Dictionary<string, float> { ["total_moved"] = totalMoved }
        );
    }

    private GpuJobStats ExecuteTectonicsCpu(IGpuJob job, CpuBufferManager buffers)
    {
        var parameters = job.Parameters;
        var gridWidth = Convert.ToInt32(parameters["grid_width"]);
        var gridHeight = Convert.ToInt32(parameters["grid_height"]);
        var deltaTime = Convert.ToSingle(parameters["delta_time"]);
        var collisionUpliftRate = Convert.ToSingle(parameters["collision_uplift_rate"]);
        var seed = Convert.ToUInt32(parameters["seed"]);

        var heightfield = buffers.GetFloatSpan(job.OutputBuffers[0].BufferId);
        var plateMap = buffers.GetFloatSpan(job.InputBuffers[0].BufferId);

        float minHeight = float.MaxValue, maxHeight = float.MinValue;

        // Simple tectonics - uplift at plate boundaries
        for (int y = 1; y < gridHeight - 1; y++)
        {
            for (int x = 1; x < gridWidth - 1; x++)
            {
                int idx = y * gridWidth + x;
                uint myPlate = (uint)plateMap[idx];

                // Check for plate boundary
                bool isBoundary =
                    (uint)plateMap[idx - 1] != myPlate ||
                    (uint)plateMap[idx + 1] != myPlate ||
                    (uint)plateMap[idx - gridWidth] != myPlate ||
                    (uint)plateMap[idx + gridWidth] != myPlate;

                if (isBoundary)
                {
                    float uplift = collisionUpliftRate * deltaTime;
                    float noise = (DeterministicRandom(seed, (uint)x, (uint)y) - 0.5f) * 0.2f;
                    heightfield[idx] += uplift * (1 + noise);
                }

                if (heightfield[idx] < minHeight) minHeight = heightfield[idx];
                if (heightfield[idx] > maxHeight) maxHeight = heightfield[idx];
            }
        }

        return new GpuJobStats(
            TotalCellsProcessed: gridWidth * gridHeight,
            MinValue: minHeight,
            MaxValue: maxHeight,
            MeanValue: (minHeight + maxHeight) / 2,
            CustomMetrics: new Dictionary<string, float>()
        );
    }

    private GpuJobStats ExecuteClimateCpu(IGpuJob job, CpuBufferManager buffers)
    {
        var parameters = job.Parameters;
        var gridWidth = Convert.ToInt32(parameters["grid_width"]);
        var gridHeight = Convert.ToInt32(parameters["grid_height"]);
        var solarConstant = Convert.ToSingle(parameters["solar_constant"]);
        var axialTilt = Convert.ToSingle(parameters["axial_tilt"]);
        var orbitalPosition = Convert.ToSingle(parameters["orbital_position"]);
        var seed = Convert.ToUInt32(parameters["seed"]);

        var heightfield = buffers.GetFloatSpan(job.InputBuffers[0].BufferId);
        var temperature = buffers.GetFloatSpan(job.OutputBuffers[0].BufferId);
        var moisture = buffers.GetFloatSpan(job.OutputBuffers[1].BufferId);
        var pressure = buffers.GetFloatSpan(job.OutputBuffers[2].BufferId);

        float minTemp = float.MaxValue, maxTemp = float.MinValue;

        for (int y = 0; y < gridHeight; y++)
        {
            float latitude = ((float)y / gridHeight - 0.5f) * 180f;
            float solarIntensity = CalculateSolarIntensity(latitude, axialTilt, orbitalPosition, solarConstant);

            for (int x = 0; x < gridWidth; x++)
            {
                int idx = y * gridWidth + x;
                float h = heightfield[idx];

                // Temperature
                float baseTemp = -20f + solarIntensity * 50f;
                float altitudeKm = Math.Max(0, h) / 1000f;
                float temp = baseTemp - 6.5f * altitudeKm;
                temp += (DeterministicRandom(seed, (uint)x, (uint)y) - 0.5f) * 2f;
                temperature[idx] = Math.Clamp(temp, -50f, 50f);

                // Moisture
                moisture[idx] = h < 0 ? 0.9f : Math.Clamp(0.5f - altitudeKm * 0.1f, 0f, 1f);

                // Pressure
                pressure[idx] = Math.Clamp((1013.25f * MathF.Exp(-altitudeKm / 8.5f) - 900f) / 200f, 0f, 1f);

                if (temperature[idx] < minTemp) minTemp = temperature[idx];
                if (temperature[idx] > maxTemp) maxTemp = temperature[idx];
            }
        }

        return new GpuJobStats(
            TotalCellsProcessed: gridWidth * gridHeight,
            MinValue: minTemp,
            MaxValue: maxTemp,
            MeanValue: (minTemp + maxTemp) / 2,
            CustomMetrics: new Dictionary<string, float>()
        );
    }

    private static float CalculateSolarIntensity(float latitude, float axialTilt, float orbitalPosition, float solarConstant)
    {
        float latRad = latitude * MathF.PI / 180f;
        float tiltRad = axialTilt * MathF.PI / 180f;
        float declination = tiltRad * MathF.Sin(orbitalPosition * 2f * MathF.PI);
        float solarAngle = MathF.Sin(latRad) * MathF.Sin(declination) + MathF.Cos(latRad) * MathF.Cos(declination);
        return Math.Max(0, solarAngle) * solarConstant;
    }

    private static float DeterministicRandom(uint seed, uint x, uint y)
    {
        uint h = seed ^ Hash(x) ^ Hash(y << 16);
        h = Hash(h);
        return (float)h / uint.MaxValue;
    }

    private static uint Hash(uint x)
    {
        x ^= x >> 16;
        x *= 0x85ebca6bu;
        x ^= x >> 13;
        x *= 0xc2b2ae35u;
        x ^= x >> 16;
        return x;
    }

    private static GpuJobStats DefaultPassthroughHandler(IGpuJob job, CpuBufferManager buffers)
    {
        return new GpuJobStats(0, 0, 0, 0, new Dictionary<string, float>());
    }

    private static GpuJobStats CreateEmptyStats() => new(0, 0, 0, 0, new Dictionary<string, float>());
}
