namespace SimWorld.WebGpu;

/// <summary>
/// Schedules and executes GPU compute jobs (RFC-013 §4.3).
/// </summary>
public interface IGpuJobScheduler
{
    /// <summary>
    /// Execute a job synchronously and return results.
    /// </summary>
    Task<GpuJobResult> ExecuteAsync(IGpuJob job, CancellationToken ct = default);

    /// <summary>
    /// Queue multiple jobs for batch execution.
    /// </summary>
    Task<IReadOnlyList<GpuJobResult>> ExecuteBatchAsync(
        IReadOnlyList<IGpuJob> jobs,
        CancellationToken ct = default);

    /// <summary>
    /// Check if GPU is available.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// GPU device capabilities.
    /// </summary>
    GpuCapabilities Capabilities { get; }

    /// <summary>
    /// Event raised when a GPU error occurs.
    /// </summary>
    event Action<GpuError>? OnError;
}

/// <summary>
/// Result of a GPU job execution.
/// </summary>
/// <param name="JobType">The type of job that was executed.</param>
/// <param name="Success">Whether the job completed successfully.</param>
/// <param name="ExecutionTime">Time taken to execute the job.</param>
/// <param name="Stats">Statistics computed from the job output.</param>
/// <param name="ErrorMessage">Error message if the job failed.</param>
public record GpuJobResult(
    string JobType,
    bool Success,
    TimeSpan ExecutionTime,
    GpuJobStats Stats,
    string? ErrorMessage = null
);

/// <summary>
/// Statistics computed from GPU job output.
/// </summary>
/// <param name="TotalCellsProcessed">Number of cells processed.</param>
/// <param name="MinValue">Minimum value in output buffer.</param>
/// <param name="MaxValue">Maximum value in output buffer.</param>
/// <param name="MeanValue">Mean value in output buffer.</param>
/// <param name="CustomMetrics">Job-specific metrics.</param>
public record GpuJobStats(
    long TotalCellsProcessed,
    float MinValue,
    float MaxValue,
    float MeanValue,
    IReadOnlyDictionary<string, float> CustomMetrics
);

/// <summary>
/// GPU device capabilities.
/// </summary>
public record GpuCapabilities(
    string DeviceName,
    string BackendType,
    uint MaxBufferSize,
    uint MaxComputeWorkgroupSizeX,
    uint MaxComputeWorkgroupSizeY,
    uint MaxComputeWorkgroupSizeZ,
    uint MaxComputeInvocationsPerWorkgroup
);
