namespace SimWorld.WebGpu;

/// <summary>
/// Aggregates GPU results into event-friendly summaries (RFC-013 §5.3).
/// </summary>
public interface IResultAggregator
{
    /// <summary>
    /// Compute statistics from a buffer (runs small GPU reduction shader).
    /// </summary>
    Task<BufferStats> ComputeStatsAsync(int bufferId, CancellationToken ct = default);

    /// <summary>
    /// Compare two buffers and identify changed regions.
    /// </summary>
    /// <param name="beforeBufferId">Buffer before changes.</param>
    /// <param name="afterBufferId">Buffer after changes.</param>
    /// <param name="threshold">Minimum change to count as "changed".</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>List of region IDs that changed.</returns>
    Task<IReadOnlyList<string>> FindChangedRegionsAsync(
        int beforeBufferId,
        int afterBufferId,
        float threshold,
        CancellationToken ct = default);

    /// <summary>
    /// Compute per-region maximum delta values.
    /// </summary>
    Task<IReadOnlyDictionary<string, float>> ComputeRegionMaxDeltasAsync(
        int deltaBufferId,
        int regionMaskBufferId,
        CancellationToken ct = default);
}

/// <summary>
/// Statistics computed from a GPU buffer.
/// </summary>
/// <param name="Min">Minimum value.</param>
/// <param name="Max">Maximum value.</param>
/// <param name="Mean">Mean value.</param>
/// <param name="StdDev">Standard deviation.</param>
/// <param name="NonZeroCount">Number of non-zero cells.</param>
public record BufferStats(
    float Min,
    float Max,
    float Mean,
    float StdDev,
    long NonZeroCount
);
