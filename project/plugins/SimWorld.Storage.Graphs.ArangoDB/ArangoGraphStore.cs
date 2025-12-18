using System.Runtime.CompilerServices;
using ArangoDB.Client;
using ArangoDB.Client.Data;
using SimWorld.Abstractions.Storage;

namespace SimWorld.Storage.ArangoDB;

/// <summary>
/// ArangoDB-backed implementation of <see cref="IGraphStore"/>.
/// </summary>
public sealed class ArangoGraphStore : IGraphStore
{
    private readonly ArangoDbContext _context;

    public ArangoGraphStore(ArangoDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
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

        ValidateCollectionName(edgeCollection, nameof(edgeCollection));

        ct.ThrowIfCancellationRequested();

        if (string.Equals(fromVertex, toVertex, StringComparison.Ordinal))
        {
            using var db = _context.CreateDatabase();
            var single = await FetchVerticesByIdAsync<T>(db, new[] { fromVertex }, ct).ConfigureAwait(false);
            return single;
        }

        using (var db = _context.CreateDatabase())
        {
            var queue = new Queue<string>();
            var visited = new HashSet<string>(StringComparer.Ordinal);
            var predecessors = new Dictionary<string, string?>(StringComparer.Ordinal);

            queue.Enqueue(fromVertex);
            visited.Add(fromVertex);
            predecessors[fromVertex] = null;

            const int maxVisitedVertices = 100_000;

            while (queue.Count > 0 && !visited.Contains(toVertex))
            {
                ct.ThrowIfCancellationRequested();

                var current = queue.Dequeue();

                var neighborIds = await GetNeighborVertexIdsAsync(db, current, edgeCollection, direction, ct).ConfigureAwait(false);

                foreach (var neighbor in neighborIds)
                {
                    if (!visited.Add(neighbor))
                    {
                        continue;
                    }

                    predecessors[neighbor] = current;
                    queue.Enqueue(neighbor);

                    if (visited.Count >= maxVisitedVertices)
                    {
                        break;
                    }
                }

                if (visited.Count >= maxVisitedVertices)
                {
                    break;
                }
            }

            if (!visited.Contains(toVertex))
            {
                return Array.Empty<T>();
            }

            var pathIds = new List<string>();
            var step = toVertex;

            while (true)
            {
                pathIds.Add(step);
                if (!predecessors.TryGetValue(step, out var previous) || previous is null)
                {
                    break;
                }

                step = previous;
            }

            pathIds.Reverse();

            return await FetchVerticesByIdAsync<T>(db, pathIds, ct).ConfigureAwait(false);
        }
    }

    public IAsyncEnumerable<T> GetNeighborsAsync<T>(
        string vertex,
        string edgeCollection,
        GraphDirection direction = GraphDirection.Any,
        CancellationToken ct = default) where T : class
        => TraverseAsync<T>(vertex, edgeCollection, 1, 1, direction, ct);

    public async Task CreateEdgeAsync(
        string edgeCollection,
        string fromVertex,
        string toVertex,
        object? edgeData = null,
        CancellationToken ct = default)
    {
        if (edgeCollection is null) throw new ArgumentNullException(nameof(edgeCollection));
        if (fromVertex is null) throw new ArgumentNullException(nameof(fromVertex));
        if (toVertex is null) throw new ArgumentNullException(nameof(toVertex));

        ValidateCollectionName(edgeCollection, nameof(edgeCollection));

        ct.ThrowIfCancellationRequested();

        var edgeDocument = CreateEdgeDocument(fromVertex, toVertex, edgeData);
        var bindVars = new List<QueryParameter>
        {
            new() { Name = "edge", Value = edgeDocument }
        };

        var query = $"INSERT @edge INTO {EscapeCollectionName(edgeCollection)} RETURN NEW";

        using var db = _context.CreateDatabase();
        var cursor = db.CreateStatement<object>(query, bindVars);
        await cursor.ToListAsync().ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();
    }

    public async Task<bool> DeleteEdgeAsync(
        string edgeCollection,
        string fromVertex,
        string toVertex,
        CancellationToken ct = default)
    {
        if (edgeCollection is null) throw new ArgumentNullException(nameof(edgeCollection));
        if (fromVertex is null) throw new ArgumentNullException(nameof(fromVertex));
        if (toVertex is null) throw new ArgumentNullException(nameof(toVertex));

        ValidateCollectionName(edgeCollection, nameof(edgeCollection));

        ct.ThrowIfCancellationRequested();

        var bindVars = new List<QueryParameter>
        {
            new() { Name = "fromVertex", Value = fromVertex },
            new() { Name = "toVertex", Value = toVertex }
        };

        var escapedCollection = EscapeCollectionName(edgeCollection);

        var query = $@"
FOR e IN {escapedCollection}
    FILTER e._from == @fromVertex AND e._to == @toVertex
    REMOVE e IN {escapedCollection}
    COLLECT WITH COUNT INTO removed
    RETURN removed";

        using var db = _context.CreateDatabase();
        var cursor = db.CreateStatement<int>(query, bindVars);
        var result = await cursor.ToListAsync().ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();

        var removedCount = result.Count > 0 ? result[0] : 0;
        return removedCount > 0;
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

        ValidateCollectionName(edgeCollection, nameof(edgeCollection));
        ValidateDepths(minDepth, maxDepth);

        ct.ThrowIfCancellationRequested();

        var escapedCollection = EscapeCollectionName(edgeCollection);
        var traversalDirection = GetTraversalDirection(direction);

        var query = $"FOR v IN {minDepth}..{maxDepth} {traversalDirection} @startVertex {escapedCollection} RETURN v";

        var bindVars = new List<QueryParameter>
        {
            new() { Name = "startVertex", Value = startVertex }
        };

        List<T> vertices;
        using (var db = _context.CreateDatabase())
        {
            var cursor = db.CreateStatement<T>(query, bindVars);
            vertices = await cursor.ToListAsync().ConfigureAwait(false);
        }

        ct.ThrowIfCancellationRequested();

        foreach (var vertex in vertices)
        {
            ct.ThrowIfCancellationRequested();

            if (vertex is not null)
            {
                yield return vertex;
            }
        }
    }

    private static async Task<IReadOnlyList<T>> FetchVerticesByIdAsync<T>(
        IArangoDatabase db,
        IReadOnlyList<string> vertexIds,
        CancellationToken ct) where T : class
    {
        if (vertexIds.Count == 0)
        {
            return Array.Empty<T>();
        }

        var bindVars = new List<QueryParameter>
        {
            new() { Name = "vertexIds", Value = vertexIds }
        };

        var cursor = db.CreateStatement<T>("FOR id IN @vertexIds RETURN DOCUMENT(id)", bindVars);
        var results = await cursor.ToListAsync().ConfigureAwait(false);

        ct.ThrowIfCancellationRequested();

        if (results.Count == 0)
        {
            return Array.Empty<T>();
        }

        return results.Where(r => r is not null).ToList();
    }

    private static async Task<IReadOnlyList<string>> GetNeighborVertexIdsAsync(
        IArangoDatabase db,
        string vertex,
        string edgeCollection,
        GraphDirection direction,
        CancellationToken ct)
    {
        var traversalDirection = GetTraversalDirection(direction);
        var query = $"FOR v IN 1..1 {traversalDirection} @vertex {EscapeCollectionName(edgeCollection)} RETURN v._id";

        var bindVars = new List<QueryParameter>
        {
            new() { Name = "vertex", Value = vertex }
        };

        var cursor = db.CreateStatement<string>(query, bindVars);
        var neighbors = await cursor.ToListAsync().ConfigureAwait(false);

        ct.ThrowIfCancellationRequested();

        return neighbors.Where(n => !string.IsNullOrWhiteSpace(n)).ToList();
    }

    private static Dictionary<string, object?> CreateEdgeDocument(string fromVertex, string toVertex, object? edgeData)
    {
        var document = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["_from"] = fromVertex,
            ["_to"] = toVertex
        };

        if (edgeData is null)
        {
            return document;
        }

        if (edgeData is IReadOnlyDictionary<string, object?> readOnlyDictionary)
        {
            foreach (var kvp in readOnlyDictionary)
            {
                AddEdgeField(document, kvp.Key, kvp.Value);
            }

            return document;
        }

        if (edgeData is IDictionary<string, object?> dictionary)
        {
            foreach (var kvp in dictionary)
            {
                AddEdgeField(document, kvp.Key, kvp.Value);
            }

            return document;
        }

        var properties = edgeData.GetType().GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        foreach (var property in properties)
        {
            if (!property.CanRead)
            {
                continue;
            }

            var value = property.GetValue(edgeData);
            AddEdgeField(document, property.Name, value);
        }

        return document;
    }

    private static void AddEdgeField(IDictionary<string, object?> target, string key, object? value)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return;
        }

        if (string.Equals(key, "_from", StringComparison.Ordinal) ||
            string.Equals(key, "_to", StringComparison.Ordinal))
        {
            return;
        }

        target[key] = value;
    }

    private static void ValidateCollectionName(string name, string paramName)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Collection name cannot be null or whitespace.", paramName);
        }

        foreach (var ch in name)
        {
            if (char.IsLetterOrDigit(ch) || ch == '_' || ch == '-')
            {
                continue;
            }

            throw new ArgumentException($"Collection name '{name}' contains invalid character '{ch}'.", paramName);
        }
    }

    private static void ValidateDepths(int minDepth, int maxDepth)
    {
        if (minDepth < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minDepth), minDepth, "minDepth must be >= 0.");
        }

        if (maxDepth < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxDepth), maxDepth, "maxDepth must be >= 0.");
        }

        if (maxDepth < minDepth)
        {
            throw new ArgumentOutOfRangeException(nameof(maxDepth), maxDepth, "maxDepth must be >= minDepth.");
        }
    }

    private static string EscapeCollectionName(string collectionName) => $"`{collectionName}`";

    private static string GetTraversalDirection(GraphDirection direction)
    {
        return direction switch
        {
            GraphDirection.Outbound => "OUTBOUND",
            GraphDirection.Inbound => "INBOUND",
            GraphDirection.Any => "ANY",
            _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unsupported graph direction.")
        };
    }
}
