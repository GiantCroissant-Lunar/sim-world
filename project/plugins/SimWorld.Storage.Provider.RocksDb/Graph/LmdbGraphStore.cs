using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SimWorld.Abstractions.Storage;
using SimWorld.Storage.Provider.RocksDb.Infrastructure;

namespace SimWorld.Storage.Provider.RocksDb.Graph;

/// <summary>
/// LMDB-backed implementation of IGraphStore for sim-world.
/// Uses edge-only storage model (Model A from RFC-026 §9.2) with vertex
/// resolution via IDocumentStore or materialized callbacks.
/// </summary>
public sealed class LmdbGraphStore : IGraphStore, IDisposable
{
    private readonly IKeyValueStore _store;
    private readonly GraphIdMapper _idMapper;
    private readonly IDocumentStore? _documentStore;
    private readonly Func<string, Type, object?>? _vertexResolver;
    private readonly ILogger<LmdbGraphStore>? _logger;
    private bool _disposed;

    /// <summary>
    /// Creates a new LMDB-backed graph store with IDocumentStore for vertex resolution.
    /// </summary>
    /// <param name="store">Underlying key-value store.</param>
    /// <param name="documentStore">Document store for resolving vertex data.</param>
    /// <param name="logger">Optional logger.</param>
    public LmdbGraphStore(
        IKeyValueStore store,
        IDocumentStore documentStore,
        ILogger<LmdbGraphStore>? logger = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _documentStore = documentStore ?? throw new ArgumentNullException(nameof(documentStore));
        _idMapper = new GraphIdMapper(store);
        _vertexResolver = null;
        _logger = logger;
    }

    /// <summary>
    /// Creates a new LMDB-backed graph store with custom vertex resolver.
    /// </summary>
    /// <param name="store">Underlying key-value store.</param>
    /// <param name="vertexResolver">
    /// Optional callback to resolve vertex data from handle and type.
    /// If null and no document store provided, traversals will skip vertices
    /// that cannot be resolved.
    /// </param>
    /// <param name="logger">Optional logger.</param>
    public LmdbGraphStore(
        IKeyValueStore store,
        Func<string, Type, object?>? vertexResolver = null,
        ILogger<LmdbGraphStore>? logger = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _idMapper = new GraphIdMapper(store);
        _documentStore = null;
        _vertexResolver = vertexResolver;
        _logger = logger;
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<T> TraverseOutboundAsync<T>(
        string startVertex,
        string edgeCollection,
        int minDepth,
        int maxDepth,
        [EnumeratorCancellation] CancellationToken ct = default) where T : class
    {
        ThrowIfDisposed();

        await foreach (var vertex in TraverseAsync<T>(startVertex, edgeCollection, GraphDirection.Outbound, minDepth, maxDepth, ct))
        {
            yield return vertex;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<T> TraverseInboundAsync<T>(
        string startVertex,
        string edgeCollection,
        int minDepth,
        int maxDepth,
        [EnumeratorCancellation] CancellationToken ct = default) where T : class
    {
        ThrowIfDisposed();

        await foreach (var vertex in TraverseAsync<T>(startVertex, edgeCollection, GraphDirection.Inbound, minDepth, maxDepth, ct))
        {
            yield return vertex;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<T> TraverseAnyAsync<T>(
        string startVertex,
        string edgeCollection,
        int minDepth,
        int maxDepth,
        [EnumeratorCancellation] CancellationToken ct = default) where T : class
    {
        ThrowIfDisposed();

        await foreach (var vertex in TraverseAsync<T>(startVertex, edgeCollection, GraphDirection.Any, minDepth, maxDepth, ct))
        {
            yield return vertex;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<T>> ShortestPathAsync<T>(
        string fromVertex,
        string toVertex,
        string edgeCollection,
        GraphDirection direction = GraphDirection.Outbound,
        CancellationToken ct = default) where T : class
    {
        ThrowIfDisposed();
        ct.ThrowIfCancellationRequested();

        // BFS to find shortest path
        var visited = new HashSet<string>();
        var queue = new Queue<(string vertex, List<string> path)>();
        queue.Enqueue((fromVertex, new List<string> { fromVertex }));
        visited.Add(fromVertex);

        while (queue.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            var (current, path) = queue.Dequeue();

            if (current == toVertex)
            {
                // Found path - resolve vertices
                var result = new List<T>();
                foreach (var handle in path)
                {
                    var vertex = await ResolveVertexAsync<T>(handle, ct).ConfigureAwait(false);
                    if (vertex != null)
                    {
                        result.Add(vertex);
                    }
                }
                return result;
            }

            foreach (var neighbor in GetNeighborHandles(current, edgeCollection, direction))
            {
                if (!visited.Contains(neighbor))
                {
                    visited.Add(neighbor);
                    var newPath = new List<string>(path) { neighbor };
                    queue.Enqueue((neighbor, newPath));
                }
            }
        }

        return Array.Empty<T>();
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<T> GetNeighborsAsync<T>(
        string vertex,
        string edgeCollection,
        GraphDirection direction = GraphDirection.Any,
        [EnumeratorCancellation] CancellationToken ct = default) where T : class
    {
        ThrowIfDisposed();

        foreach (var neighborHandle in GetNeighborHandles(vertex, edgeCollection, direction))
        {
            ct.ThrowIfCancellationRequested();
            var neighbor = await ResolveVertexAsync<T>(neighborHandle, ct).ConfigureAwait(false);
            if (neighbor != null)
            {
                yield return neighbor;
            }
        }
    }

    /// <inheritdoc />
    public Task CreateEdgeAsync(
        string edgeCollection,
        string fromVertex,
        string toVertex,
        object? edgeData = null,
        CancellationToken ct = default)
    {
        ThrowIfDisposed();
        ct.ThrowIfCancellationRequested();

        var fromNodeId = _idMapper.GetOrAllocateNodeId(fromVertex);
        var toNodeId = _idMapper.GetOrAllocateNodeId(toVertex);
        var edgeTypeId = StableHash.GetEdgeTypeId(edgeCollection);

        using var batch = _store.CreateWriteBatch();

        // Create outbound index: O:{from}:{type}:{to}
        var outKey = GraphKeySchema.OutboundKey(fromNodeId, edgeTypeId, toNodeId);
        var edgeValue = edgeData != null
            ? JsonSerializer.SerializeToUtf8Bytes(edgeData)
            : Array.Empty<byte>();
        batch.Put(outKey, edgeValue);

        // Create inbound index: I:{to}:{type}:{from}
        var inKey = GraphKeySchema.InboundKey(toNodeId, edgeTypeId, fromNodeId);
        batch.Put(inKey, edgeValue);

        _store.Write(batch);

        _logger?.LogDebug("Created edge {Collection}: {From} -> {To}", edgeCollection, fromVertex, toVertex);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<bool> DeleteEdgeAsync(
        string edgeCollection,
        string fromVertex,
        string toVertex,
        CancellationToken ct = default)
    {
        ThrowIfDisposed();
        ct.ThrowIfCancellationRequested();

        if (!_idMapper.TryGetNodeId(fromVertex, out var fromNodeId) ||
            !_idMapper.TryGetNodeId(toVertex, out var toNodeId))
        {
            return Task.FromResult(false);
        }

        var edgeTypeId = StableHash.GetEdgeTypeId(edgeCollection);
        var outKey = GraphKeySchema.OutboundKey(fromNodeId, edgeTypeId, toNodeId);

        if (!_store.TryGet(outKey, out _))
        {
            return Task.FromResult(false);
        }

        using var batch = _store.CreateWriteBatch();
        batch.Delete(outKey);
        batch.Delete(GraphKeySchema.InboundKey(toNodeId, edgeTypeId, fromNodeId));
        _store.Write(batch);

        _logger?.LogDebug("Deleted edge {Collection}: {From} -> {To}", edgeCollection, fromVertex, toVertex);
        return Task.FromResult(true);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        // Note: We don't own _store, so we don't dispose it
        _logger?.LogDebug("LMDB graph store disposed");
    }

    private async IAsyncEnumerable<T> TraverseAsync<T>(
        string startVertex,
        string edgeCollection,
        GraphDirection direction,
        int minDepth,
        int maxDepth,
        [EnumeratorCancellation] CancellationToken ct = default) where T : class
    {
        var visited = new HashSet<string>();
        var queue = new Queue<(string vertex, int depth)>();
        queue.Enqueue((startVertex, 0));
        visited.Add(startVertex);

        while (queue.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            var (current, depth) = queue.Dequeue();

            // Yield if within depth range
            if (depth >= minDepth && depth <= maxDepth)
            {
                var vertex = await ResolveVertexAsync<T>(current, ct).ConfigureAwait(false);
                if (vertex != null)
                {
                    yield return vertex;
                }
            }

            // Continue traversal if not at max depth
            if (depth < maxDepth)
            {
                foreach (var neighbor in GetNeighborHandles(current, edgeCollection, direction))
                {
                    if (!visited.Contains(neighbor))
                    {
                        visited.Add(neighbor);
                        queue.Enqueue((neighbor, depth + 1));
                    }
                }
            }

            await Task.Yield();
        }
    }

    private async Task<T?> ResolveVertexAsync<T>(string vertexHandle, CancellationToken ct) where T : class
    {
        // Try custom resolver first
        if (_vertexResolver != null)
        {
            return _vertexResolver(vertexHandle, typeof(T)) as T;
        }

        // Fall back to document store if available
        if (_documentStore != null)
        {
            // Parse "collection/id" format
            var slashIndex = vertexHandle.IndexOf('/');
            if (slashIndex > 0 && slashIndex < vertexHandle.Length - 1)
            {
                var collection = vertexHandle[..slashIndex];
                var id = vertexHandle[(slashIndex + 1)..];
                return await _documentStore.GetAsync<T>(collection, id, ct).ConfigureAwait(false);
            }
        }

        return null;
    }

    // Keep sync version for backward compatibility in non-async paths
    private T? ResolveVertex<T>(string vertexHandle) where T : class
    {
        if (_vertexResolver != null)
        {
            return _vertexResolver(vertexHandle, typeof(T)) as T;
        }

        // Document store resolution requires async - caller should use ResolveVertexAsync
        return null;
    }

    private IEnumerable<string> GetNeighborHandles(string vertex, string edgeCollection, GraphDirection direction)
    {
        if (!_idMapper.TryGetNodeId(vertex, out var nodeId))
        {
            yield break;
        }

        var edgeTypeId = StableHash.GetEdgeTypeId(edgeCollection);

        if (direction == GraphDirection.Outbound || direction == GraphDirection.Any)
        {
            var prefix = GraphKeySchema.OutboundScanPrefix(nodeId, edgeTypeId);
            using var iterator = _store.CreateIterator();
            iterator.Seek(prefix);

            while (iterator.Valid && GraphKeySchema.StartsWith(iterator.Key, prefix))
            {
                var targetNodeId = GraphKeySchema.ParseOutboundTarget(iterator.Key);
                var handle = _idMapper.GetVertexHandle(targetNodeId);
                if (handle != null)
                {
                    yield return handle;
                }
                iterator.Next();
            }
        }

        if (direction == GraphDirection.Inbound || direction == GraphDirection.Any)
        {
            var prefix = GraphKeySchema.InboundScanPrefix(nodeId, edgeTypeId);
            using var iterator = _store.CreateIterator();
            iterator.Seek(prefix);

            while (iterator.Valid && GraphKeySchema.StartsWith(iterator.Key, prefix))
            {
                var sourceNodeId = GraphKeySchema.ParseInboundSource(iterator.Key);
                var handle = _idMapper.GetVertexHandle(sourceNodeId);
                if (handle != null)
                {
                    yield return handle;
                }
                iterator.Next();
            }
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(LmdbGraphStore));
        }
    }
}
