namespace SimWorld.Abstractions.Storage;

/// <summary>
/// Extension interface for providers that support raw queries.
/// This is an "escape hatch" for provider-specific optimizations.
/// </summary>
public interface IProviderQuerySupport
{
    /// <summary>
    /// Provider identifier (e.g., "ArangoDB", "LiteDB", "InMemory").
    /// </summary>
    string ProviderId { get; }

    /// <summary>
    /// Execute a provider-specific query.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="collection">Collection name.</param>
    /// <param name="providerQuery">Provider-specific query object.</param>
    /// <param name="options">Query options.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Async enumerable of matching documents.</returns>
    IAsyncEnumerable<T> QueryWithProviderAsync<T>(
        string collection,
        object providerQuery,
        QueryOptions? options = null,
        CancellationToken ct = default)
        where T : class;
}
