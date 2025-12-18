using System.Linq.Expressions;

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
    /// Query documents using a type-safe predicate expression.
    /// </summary>
    /// <typeparam name="T">Document type.</typeparam>
    /// <param name="collection">Collection name.</param>
    /// <param name="predicate">Optional predicate expression for filtering.</param>
    /// <param name="options">Optional query options (sorting, pagination).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Async enumerable of matching documents.</returns>
    IAsyncEnumerable<T> QueryAsync<T>(
        string collection,
        Expression<Func<T, bool>>? predicate = null,
        QueryOptions? options = null,
        CancellationToken ct = default) where T : class;

    /// <summary>
    /// Query documents using a specification.
    /// </summary>
    /// <typeparam name="T">Document type.</typeparam>
    /// <param name="collection">Collection name.</param>
    /// <param name="specification">Specification for filtering.</param>
    /// <param name="options">Optional query options (sorting, pagination).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Async enumerable of matching documents.</returns>
    IAsyncEnumerable<T> QueryAsync<T>(
        string collection,
        ISpecification<T> specification,
        QueryOptions? options = null,
        CancellationToken ct = default) where T : class;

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
    /// Count documents using a type-safe predicate expression.
    /// </summary>
    /// <typeparam name="T">Document type.</typeparam>
    /// <param name="collection">Collection name.</param>
    /// <param name="predicate">Optional predicate expression for filtering.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Count of matching documents.</returns>
    Task<int> CountAsync<T>(
        string collection,
        Expression<Func<T, bool>>? predicate = null,
        CancellationToken ct = default) where T : class;

    /// <summary>
    /// Count documents using a specification.
    /// </summary>
    /// <typeparam name="T">Document type.</typeparam>
    /// <param name="collection">Collection name.</param>
    /// <param name="specification">Specification for filtering.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Count of matching documents.</returns>
    Task<int> CountAsync<T>(
        string collection,
        ISpecification<T> specification,
        CancellationToken ct = default) where T : class;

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
