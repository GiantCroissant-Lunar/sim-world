using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using SimWorld.Abstractions.Storage;

namespace SimWorld.Storage.InMemory;

/// <summary>
/// In-memory implementation of <see cref="IGraphStore"/> backed by an <see cref="IDocumentStore"/> for vertex resolution.
/// </summary>
public sealed class InMemoryGraphStore : IGraphStore
{
    private sealed class EdgeIndex
    {
        public ConcurrentDictionary<string, ConcurrentDictionary<string, object?>> Outbound { get; } = new(StringComparer.Ordinal);
        public ConcurrentDictionary<string, ConcurrentDictionary<string, object?>> Inbound { get; } = new(StringComparer.Ordinal);

        public void Upsert(string from, string to, object? data)
        {
            var outbound = Outbound.GetOrAdd(from, _ => new ConcurrentDictionary<string, object?>(StringComparer.Ordinal));
            outbound[to] = data;

            var inbound = Inbound.GetOrAdd(to, _ => new ConcurrentDictionary<string, object?>(StringComparer.Ordinal));
            inbound[from] = data;
        }

        public bool Remove(string from, string to)
        {
            var removed = false;

            if (Outbound.TryGetValue(from, out var outbound))
            {
                removed |= outbound.TryRemove(to, out _);
                if (outbound.IsEmpty)
                {
                    Outbound.TryRemove(from, out _);
                }
            }

            if (Inbound.TryGetValue(to, out var inbound))
            {
                removed |= inbound.TryRemove(from, out _);
                if (inbound.IsEmpty)
                {
                    Inbound.TryRemove(to, out _);
                }
            }

            return removed;
        }

        public IEnumerable<string> GetNeighbors(string vertex, GraphDirection direction)
        {
            return direction switch
            {
                GraphDirection.Outbound => Outbound.TryGetValue(vertex, out var outbound) ? outbound.Keys : Enumerable.Empty<string>(),
                GraphDirection.Inbound => Inbound.TryGetValue(vertex, out var inbound) ? inbound.Keys : Enumerable.Empty<string>(),
                GraphDirection.Any => EnumerateAny(vertex),
                _ => Enumerable.Empty<string>()
            };

            IEnumerable<string> EnumerateAny(string v)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);

                if (Outbound.TryGetValue(v, out var outMap))
                {
                    foreach (var to in outMap.Keys)
                    {
                        if (seen.Add(to))
                        {
                            yield return to;
                        }
                    }
                }

                if (Inbound.TryGetValue(v, out var inMap))
                {
                    foreach (var from in inMap.Keys)
                    {
                        if (seen.Add(from))
                        {
                            yield return from;
                        }
                    }
                }
            }
        }
    }

    private readonly IDocumentStore _documentStore;
    private readonly ConcurrentDictionary<string, EdgeIndex> _edgeCollections = new(StringComparer.Ordinal);

    public InMemoryGraphStore(IDocumentStore documentStore)
    {
        _documentStore = documentStore ?? throw new ArgumentNullException(nameof(documentStore));
    }

    public IAsyncEnumerable<T> TraverseOutboundAsync<T>(
        string startVertex,
        string edgeCollection,
        int minDepth,
        int maxDepth,
        CancellationToken ct = default) where T : class
        => TraverseAsync<T>(startVertex, edgeCollection, minDepth, maxDepth, GraphDirection.Outbound, ct);

    public IAsyncEnumerable<T> TraverseInboundAsync<T>(
        string startVertex,
        string edgeCollection,
        int minDepth,
        int maxDepth,
        CancellationToken ct = default) where T : class
        => TraverseAsync<T>(startVertex, edgeCollection, minDepth, maxDepth, GraphDirection.Inbound, ct);

    public IAsyncEnumerable<T> TraverseAnyAsync<T>(
        string startVertex,
        string edgeCollection,
        int minDepth,
        int maxDepth,
        CancellationToken ct = default) where T : class
        => TraverseAsync<T>(startVertex, edgeCollection, minDepth, maxDepth, GraphDirection.Any, ct);

    public async Task<IReadOnlyList<T>> ShortestPathAsync<T>(
        string fromVertex,
        string toVertex,
        string edgeCollection,
        GraphDirection direction = GraphDirection.Outbound,
        CancellationToken ct = default) where T : class
    {
        if (fromVertex is null) throw new ArgumentNullException(nameof(fromVertex));
        if (toVertex is null) throw new ArgumentNullException(nameof(toVertex));
        if (edgeCollection is null) throw new ArgumentNullException(nameof(edgeCollection));

        ct.ThrowIfCancellationRequested();

        if (string.Equals(fromVertex, toVertex, StringComparison.Ordinal))
        {
            var single = await ResolveVertexAsync<T>(fromVertex, ct).ConfigureAwait(false);
            return single is null ? Array.Empty<T>() : new[] { single };
        }

        var index = GetOrCreateIndex(edgeCollection);

        var queue = new Queue<string>();
        var predecessors = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            [fromVertex] = null
        };

        queue.Enqueue(fromVertex);

        while (queue.Count > 0 && !predecessors.ContainsKey(toVertex))
        {
            ct.ThrowIfCancellationRequested();

            var current = queue.Dequeue();
            foreach (var neighbor in index.GetNeighbors(current, direction))
            {
                if (predecessors.ContainsKey(neighbor))
                {
                    continue;
                }

                predecessors[neighbor] = current;
                queue.Enqueue(neighbor);

                if (string.Equals(neighbor, toVertex, StringComparison.Ordinal))
                {
                    break;
                }
            }
        }

        if (!predecessors.ContainsKey(toVertex))
        {
            return Array.Empty<T>();
        }

        var ids = new List<string>();
        var step = toVertex;

        while (true)
        {
            ids.Add(step);
            if (!predecessors.TryGetValue(step, out var previous) || previous is null)
            {
                break;
            }

            step = previous;
        }

        ids.Reverse();

        var results = new List<T>(ids.Count);
        foreach (var id in ids)
        {
            ct.ThrowIfCancellationRequested();
            var vertex = await ResolveVertexAsync<T>(id, ct).ConfigureAwait(false);
            if (vertex is not null)
            {
                results.Add(vertex);
            }
        }

        return results;
    }

    public IAsyncEnumerable<T> GetNeighborsAsync<T>(
        string vertex,
        string edgeCollection,
        GraphDirection direction = GraphDirection.Any,
        CancellationToken ct = default) where T : class
        => TraverseAsync<T>(vertex, edgeCollection, 1, 1, direction, ct);

    public Task CreateEdgeAsync(
        string edgeCollection,
        string fromVertex,
        string toVertex,
        object? edgeData = null,
        CancellationToken ct = default)
    {
        if (edgeCollection is null) throw new ArgumentNullException(nameof(edgeCollection));
        if (fromVertex is null) throw new ArgumentNullException(nameof(fromVertex));
        if (toVertex is null) throw new ArgumentNullException(nameof(toVertex));

        ct.ThrowIfCancellationRequested();

        var index = GetOrCreateIndex(edgeCollection);
        index.Upsert(fromVertex, toVertex, edgeData);

        return Task.CompletedTask;
    }

    public Task<bool> DeleteEdgeAsync(
        string edgeCollection,
        string fromVertex,
        string toVertex,
        CancellationToken ct = default)
    {
        if (edgeCollection is null) throw new ArgumentNullException(nameof(edgeCollection));
        if (fromVertex is null) throw new ArgumentNullException(nameof(fromVertex));
        if (toVertex is null) throw new ArgumentNullException(nameof(toVertex));

        ct.ThrowIfCancellationRequested();

        var index = GetOrCreateIndex(edgeCollection);
        return Task.FromResult(index.Remove(fromVertex, toVertex));
    }

    private async IAsyncEnumerable<T> TraverseAsync<T>(
        string startVertex,
        string edgeCollection,
        int minDepth,
        int maxDepth,
        GraphDirection direction,
        [EnumeratorCancellation] CancellationToken ct) where T : class
    {
        if (startVertex is null) throw new ArgumentNullException(nameof(startVertex));
        if (edgeCollection is null) throw new ArgumentNullException(nameof(edgeCollection));

        if (minDepth < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minDepth), minDepth, "minDepth must be >= 0.");
        }

        if (maxDepth < minDepth)
        {
            throw new ArgumentOutOfRangeException(nameof(maxDepth), maxDepth, "maxDepth must be >= minDepth.");
        }

        ct.ThrowIfCancellationRequested();

        var index = GetOrCreateIndex(edgeCollection);

        var queue = new Queue<(string Vertex, int Depth)>();
        var visited = new HashSet<string>(StringComparer.Ordinal);

        queue.Enqueue((startVertex, 0));
        visited.Add(startVertex);

        while (queue.Count > 0)
        {
            ct.ThrowIfCancellationRequested();

            var (current, depth) = queue.Dequeue();
            var nextDepth = depth + 1;

            if (nextDepth > maxDepth)
            {
                continue;
            }

            foreach (var neighbor in index.GetNeighbors(current, direction))
            {
                if (!visited.Add(neighbor))
                {
                    continue;
                }

                queue.Enqueue((neighbor, nextDepth));

                if (nextDepth >= minDepth)
                {
                    var vertex = await ResolveVertexAsync<T>(neighbor, ct).ConfigureAwait(false);
                    if (vertex is not null)
                    {
                        yield return vertex;
                    }
                }
            }
        }
    }

    private EdgeIndex GetOrCreateIndex(string edgeCollection)
        => _edgeCollections.GetOrAdd(edgeCollection, _ => new EdgeIndex());

    private async Task<T?> ResolveVertexAsync<T>(string vertexId, CancellationToken ct) where T : class
    {
        if (!TrySplitVertexId(vertexId, out var collection, out var id))
        {
            return null;
        }

        return await _documentStore.GetAsync<T>(collection, id, ct).ConfigureAwait(false);
    }

    private static bool TrySplitVertexId(string vertexId, out string collection, out string id)
    {
        collection = string.Empty;
        id = string.Empty;

        if (string.IsNullOrWhiteSpace(vertexId))
        {
            return false;
        }

        var index = vertexId.IndexOf('/', StringComparison.Ordinal);
        if (index <= 0 || index == vertexId.Length - 1)
        {
            return false;
        }

        collection = vertexId[..index];
        id = vertexId[(index + 1)..];

        return true;
    }
}
