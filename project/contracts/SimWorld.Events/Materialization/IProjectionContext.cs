using System.Threading;
using System.Threading.Tasks;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Events.Materialization;

/// <summary>
/// Context for projection operations, providing access to materialized state
/// for a single world at a specific canonical tick.
/// </summary>
public interface IProjectionContext
{
    /// <summary>
    /// Gets the identifier of the world being projected.
    /// </summary>
    string WorldId { get; }

    /// <summary>
    /// Gets the current canonical tick for the projection operation.
    /// </summary>
    CanonicalTick CurrentTick { get; }

    /// <summary>
    /// Retrieves a single document from the specified collection.
    /// </summary>
    /// <typeparam name="T">The document type.</typeparam>
    /// <param name="collection">The collection name.</param>
    /// <param name="id">The document identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<T?> GetAsync<T>(
        string collection,
        string id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Inserts or updates a document in the specified collection.
    /// </summary>
    /// <typeparam name="T">The document type.</typeparam>
    /// <param name="collection">The collection name.</param>
    /// <param name="document">The document to upsert.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task UpsertAsync<T>(
        string collection,
        T document,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a document from the specified collection.
    /// </summary>
    /// <typeparam name="T">The document type.</typeparam>
    /// <param name="collection">The collection name.</param>
    /// <param name="id">The document identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task DeleteAsync<T>(
        string collection,
        string id,
        CancellationToken cancellationToken = default);
}
