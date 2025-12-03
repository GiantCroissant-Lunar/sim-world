namespace SimWorld.Abstractions.Storage;

/// <summary>
/// Generic document storage interface for materialized entities.
/// </summary>
public interface IDocumentStore
{
    /// <summary>
    /// Get a document by collection and ID.
    /// </summary>
    /// <typeparam name="T">Document type.</typeparam>
    /// <param name="collection">Collection name.</param>
    /// <param name="id">Document ID.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The document, or null if not found.</returns>
    Task<T?> GetAsync<T>(string collection, string id, CancellationToken ct = default) where T : class;

    /// <summary>
    /// Query documents from a collection with an optional filter.
    /// </summary>
    /// <typeparam name="T">Document type.</typeparam>
    /// <param name="collection">Collection name.</param>
    /// <param name="filter">Optional AQL filter expression (uses 'doc' as the document variable).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Async enumerable of matching documents.</returns>
    IAsyncEnumerable<T> QueryAsync<T>(string collection, string? filter = null, CancellationToken ct = default) where T : class;

    /// <summary>
    /// Insert or update a document.
    /// </summary>
    /// <typeparam name="T">Document type.</typeparam>
    /// <param name="collection">Collection name.</param>
    /// <param name="id">Document ID.</param>
    /// <param name="document">The document to upsert.</param>
    /// <param name="ct">Cancellation token.</param>
    Task UpsertAsync<T>(string collection, string id, T document, CancellationToken ct = default) where T : class;

    /// <summary>
    /// Delete a document by ID.
    /// </summary>
    /// <param name="collection">Collection name.</param>
    /// <param name="id">Document ID.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True if deleted, false if not found.</returns>
    Task<bool> DeleteAsync(string collection, string id, CancellationToken ct = default);

    /// <summary>
    /// Count documents in a collection with optional filter.
    /// </summary>
    /// <param name="collection">Collection name.</param>
    /// <param name="filter">Optional AQL filter expression.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Count of matching documents.</returns>
    Task<int> CountAsync(string collection, string? filter = null, CancellationToken ct = default);

    /// <summary>
    /// Check if a document exists.
    /// </summary>
    /// <param name="collection">Collection name.</param>
    /// <param name="id">Document ID.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True if document exists.</returns>
    Task<bool> ExistsAsync(string collection, string id, CancellationToken ct = default);

    /// <summary>
    /// Bulk insert documents.
    /// </summary>
    /// <typeparam name="T">Document type.</typeparam>
    /// <param name="collection">Collection name.</param>
    /// <param name="documents">Documents to insert (key is document ID).</param>
    /// <param name="ct">Cancellation token.</param>
    Task BulkInsertAsync<T>(string collection, IEnumerable<KeyValuePair<string, T>> documents, CancellationToken ct = default) where T : class;
}
