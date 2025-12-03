namespace SimWorld.Abstractions.Storage;

/// <summary>
/// Graph storage interface for traversing relationships between entities.
/// </summary>
public interface IGraphStore
{
    /// <summary>
    /// Traverse outbound edges from a start vertex.
    /// </summary>
    /// <typeparam name="T">Vertex type to return.</typeparam>
    /// <param name="startVertex">Starting vertex ID (format: "collection/id").</param>
    /// <param name="edgeCollection">Edge collection to traverse.</param>
    /// <param name="minDepth">Minimum traversal depth (default 1).</param>
    /// <param name="maxDepth">Maximum traversal depth.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Async enumerable of vertices reached.</returns>
    IAsyncEnumerable<T> TraverseOutboundAsync<T>(
        string startVertex,
        string edgeCollection,
        int minDepth,
        int maxDepth,
        CancellationToken ct = default) where T : class;

    /// <summary>
    /// Traverse inbound edges to a start vertex (reverse direction).
    /// </summary>
    /// <typeparam name="T">Vertex type to return.</typeparam>
    /// <param name="startVertex">Starting vertex ID (format: "collection/id").</param>
    /// <param name="edgeCollection">Edge collection to traverse.</param>
    /// <param name="minDepth">Minimum traversal depth (default 1).</param>
    /// <param name="maxDepth">Maximum traversal depth.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Async enumerable of vertices reached.</returns>
    IAsyncEnumerable<T> TraverseInboundAsync<T>(
        string startVertex,
        string edgeCollection,
        int minDepth,
        int maxDepth,
        CancellationToken ct = default) where T : class;

    /// <summary>
    /// Traverse edges in any direction from a start vertex.
    /// </summary>
    /// <typeparam name="T">Vertex type to return.</typeparam>
    /// <param name="startVertex">Starting vertex ID (format: "collection/id").</param>
    /// <param name="edgeCollection">Edge collection to traverse.</param>
    /// <param name="minDepth">Minimum traversal depth (default 1).</param>
    /// <param name="maxDepth">Maximum traversal depth.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Async enumerable of vertices reached.</returns>
    IAsyncEnumerable<T> TraverseAnyAsync<T>(
        string startVertex,
        string edgeCollection,
        int minDepth,
        int maxDepth,
        CancellationToken ct = default) where T : class;

    /// <summary>
    /// Find the shortest path between two vertices.
    /// </summary>
    /// <typeparam name="T">Vertex type to return.</typeparam>
    /// <param name="fromVertex">Start vertex ID.</param>
    /// <param name="toVertex">End vertex ID.</param>
    /// <param name="edgeCollection">Edge collection to traverse.</param>
    /// <param name="direction">Traversal direction.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Ordered list of vertices in the path, or empty if no path exists.</returns>
    Task<IReadOnlyList<T>> ShortestPathAsync<T>(
        string fromVertex,
        string toVertex,
        string edgeCollection,
        GraphDirection direction = GraphDirection.Outbound,
        CancellationToken ct = default) where T : class;

    /// <summary>
    /// Get neighbors connected to a vertex by a specific edge type.
    /// </summary>
    /// <typeparam name="T">Vertex type to return.</typeparam>
    /// <param name="vertex">Vertex ID.</param>
    /// <param name="edgeCollection">Edge collection to search.</param>
    /// <param name="direction">Direction to look for neighbors.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Async enumerable of neighbor vertices.</returns>
    IAsyncEnumerable<T> GetNeighborsAsync<T>(
        string vertex,
        string edgeCollection,
        GraphDirection direction = GraphDirection.Any,
        CancellationToken ct = default) where T : class;

    /// <summary>
    /// Create an edge between two vertices.
    /// </summary>
    /// <param name="edgeCollection">Edge collection name.</param>
    /// <param name="fromVertex">Source vertex ID.</param>
    /// <param name="toVertex">Target vertex ID.</param>
    /// <param name="edgeData">Optional edge data/properties.</param>
    /// <param name="ct">Cancellation token.</param>
    Task CreateEdgeAsync(
        string edgeCollection,
        string fromVertex,
        string toVertex,
        object? edgeData = null,
        CancellationToken ct = default);

    /// <summary>
    /// Delete an edge between two vertices.
    /// </summary>
    /// <param name="edgeCollection">Edge collection name.</param>
    /// <param name="fromVertex">Source vertex ID.</param>
    /// <param name="toVertex">Target vertex ID.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True if deleted, false if not found.</returns>
    Task<bool> DeleteEdgeAsync(
        string edgeCollection,
        string fromVertex,
        string toVertex,
        CancellationToken ct = default);
}

/// <summary>
/// Direction for graph traversal.
/// </summary>
public enum GraphDirection
{
    /// <summary>
    /// Follow edges from source to target.
    /// </summary>
    Outbound,

    /// <summary>
    /// Follow edges from target to source.
    /// </summary>
    Inbound,

    /// <summary>
    /// Follow edges in either direction.
    /// </summary>
    Any
}
