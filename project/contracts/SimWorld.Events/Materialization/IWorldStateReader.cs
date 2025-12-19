using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Events.Materialization;

/// <summary>
/// Read-only access to materialized world state (current or reconstructed).
/// </summary>
public interface IWorldStateReader
{
    /// <summary>
    /// Gets the canonical tick this view represents.
    /// </summary>
    CanonicalTick Tick { get; }

    /// <summary>
    /// Gets a single entity document by collection and identifier.
    /// </summary>
    /// <typeparam name="T">Document type to deserialize.</typeparam>
    /// <param name="collection">Collection name.</param>
    /// <param name="id">Document identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    Task<T?> GetAsync<T>(
        string collection,
        string id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Queries a collection for documents matching an optional filter.
    /// Filter syntax is implementation-defined.
    /// </summary>
    /// <typeparam name="T">Document type to deserialize.</typeparam>
    /// <param name="collection">Collection name.</param>
    /// <param name="filter">Optional filter expression.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    IAsyncEnumerable<T> QueryAsync<T>(
        string collection,
        string? filter = null,
        CancellationToken cancellationToken = default);
}
