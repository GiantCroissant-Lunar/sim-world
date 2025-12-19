using System.Runtime.CompilerServices;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Npgsql;
using SimWorld.Abstractions.Storage;

namespace SimWorld.Storage.TimeSeries.QuestDB;

/// <summary>
/// QuestDB implementation of ITimeSeriesStore using PostgreSQL wire protocol.
/// Note: Full ILP ingestion support requires the net-questdb-client NuGet package
/// which is not yet available. This implementation uses Npgsql for both read and write.
/// </summary>
public class QuestDbTimeSeriesStore : ITimeSeriesStore
{
    private readonly string _connectionString;
    private readonly ILogger<QuestDbTimeSeriesStore> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="QuestDbTimeSeriesStore"/> class.
    /// </summary>
    /// <param name="connectionString">PostgreSQL connection string for QuestDB (port 8812).</param>
    /// <param name="logger">Logger instance.</param>
    public QuestDbTimeSeriesStore(string connectionString, ILogger<QuestDbTimeSeriesStore> logger)
    {
        _connectionString = connectionString;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task WriteMetricAsync(string table, Dictionary<string, string> tags, Dictionary<string, object> fields, DateTimeOffset timestamp, CancellationToken ct = default)
    {
        // Build INSERT statement for QuestDB
        var columns = new List<string> { "timestamp" };
        var values = new List<string> { $"'{timestamp.UtcDateTime:yyyy-MM-ddTHH:mm:ss.ffffffZ}'" };

        foreach (var tag in tags)
        {
            columns.Add(tag.Key);
            values.Add($"'{tag.Value}'");
        }

        foreach (var field in fields)
        {
            columns.Add(field.Key);
            values.Add(FormatValue(field.Value));
        }

        var sql = $"INSERT INTO {table} ({string.Join(", ", columns)}) VALUES ({string.Join(", ", values)})";

        try
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync(ct);
            await using var cmd = new NpgsqlCommand(sql, conn);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write metric to QuestDB table {Table}", table);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task WriteBatchAsync(string table, IEnumerable<(Dictionary<string, string> Tags, Dictionary<string, object> Fields, DateTimeOffset Timestamp)> metrics, CancellationToken ct = default)
    {
        try
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            foreach (var metric in metrics)
            {
                var columns = new List<string> { "timestamp" };
                var values = new List<string> { $"'{metric.Timestamp.UtcDateTime:yyyy-MM-ddTHH:mm:ss.ffffffZ}'" };

                foreach (var tag in metric.Tags)
                {
                    columns.Add(tag.Key);
                    values.Add($"'{tag.Value}'");
                }

                foreach (var field in metric.Fields)
                {
                    columns.Add(field.Key);
                    values.Add(FormatValue(field.Value));
                }

                var sql = $"INSERT INTO {table} ({string.Join(", ", columns)}) VALUES ({string.Join(", ", values)})";
                await using var cmd = new NpgsqlCommand(sql, conn);
                await cmd.ExecuteNonQueryAsync(ct);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write batch metrics to QuestDB table {Table}", table);
            throw;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<T> QueryAsync<T>(string query, object? parameters = null, [EnumeratorCancellation] CancellationToken ct = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        await using var cmd = new NpgsqlCommand(query, conn);

        if (parameters is Dictionary<string, object> paramDict)
        {
            foreach (var kvp in paramDict)
            {
                cmd.Parameters.AddWithValue(kvp.Key, kvp.Value);
            }
        }

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            // TODO: Implement proper object mapping (Dapper or manual)
            yield return default!;
        }
    }

    private static string FormatValue(object value) => value switch
    {
        double d => d.ToString(CultureInfo.InvariantCulture),
        float f => f.ToString(CultureInfo.InvariantCulture),
        decimal m => m.ToString(CultureInfo.InvariantCulture),
        long l => l.ToString(CultureInfo.InvariantCulture),
        int i => i.ToString(CultureInfo.InvariantCulture),
        bool b => b ? "true" : "false",
        string s => $"'{s.Replace("'", "''")}'",
        _ => $"'{value}'"
    };
}
