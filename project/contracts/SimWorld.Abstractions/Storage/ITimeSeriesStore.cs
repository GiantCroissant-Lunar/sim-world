namespace SimWorld.Abstractions.Storage;

/// <summary>
/// Interface for high-volume time-series metric storage.
/// </summary>
public interface ITimeSeriesStore
{
    /// <summary>
    /// Write a single metric point.
    /// </summary>
    /// <param name="table">Target table/measurement name.</param>
    /// <param name="tags">Key-value pairs for indexing (e.g., region_id, species_id).</param>
    /// <param name="fields">Key-value pairs for values (e.g., temperature, population).</param>
    /// <param name="timestamp">Timestamp of the metric.</param>
    /// <param name="ct">Cancellation token.</param>
    Task WriteMetricAsync(string table, Dictionary<string, string> tags, Dictionary<string, object> fields, DateTimeOffset timestamp, CancellationToken ct = default);

    /// <summary>
    /// Write a batch of metrics efficiently.
    /// </summary>
    /// <param name="table">Target table/measurement name.</param>
    /// <param name="metrics">Collection of metrics (tags, fields, timestamp).</param>
    /// <param name="ct">Cancellation token.</param>
    Task WriteBatchAsync(string table, IEnumerable<(Dictionary<string, string> Tags, Dictionary<string, object> Fields, DateTimeOffset Timestamp)> metrics, CancellationToken ct = default);

    /// <summary>
    /// Query metrics over a time range.
    /// </summary>
    /// <typeparam name="T">Type to map results to.</typeparam>
    /// <param name="query">SQL-like query string.</param>
    /// <param name="parameters">Query parameters.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Async enumerable of results.</returns>
    IAsyncEnumerable<T> QueryAsync<T>(string query, object? parameters = null, CancellationToken ct = default);
}
