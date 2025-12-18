using System.Buffers.Binary;
using System.Text;
using SimWorld.Storage.Provider.RocksDb.Infrastructure;

namespace SimWorld.Storage.Provider.RocksDb.Graph;

/// <summary>
/// Manages bidirectional mapping between vertex handles (sim-world style "collection/id")
/// and internal node IDs (long) for efficient graph storage.
/// Implements RFC-026 §9.3 with sequential ID allocation.
/// </summary>
public sealed class GraphIdMapper
{
    private readonly IKeyValueStore _store;
    private readonly object _counterLock = new();

    /// <summary>
    /// Creates a new graph ID mapper.
    /// </summary>
    /// <param name="store">Key-value store for persisting mappings.</param>
    public GraphIdMapper(IKeyValueStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    /// <summary>
    /// Get the internal node ID for a vertex handle, allocating a new one if needed.
    /// </summary>
    /// <param name="vertexHandle">Vertex handle (e.g., "regions/abc123").</param>
    /// <returns>Internal node ID.</returns>
    public long GetOrAllocateNodeId(string vertexHandle)
    {
        var mappingKey = GraphKeySchema.VertexMappingKey(vertexHandle);

        // Check if already mapped
        if (_store.TryGet(mappingKey, out var existingValue) && existingValue.Length == 8)
        {
            return StableHash.ReadBigEndian(existingValue);
        }

        // Allocate new ID atomically
        lock (_counterLock)
        {
            // Double-check after acquiring lock
            if (_store.TryGet(mappingKey, out existingValue) && existingValue.Length == 8)
            {
                return StableHash.ReadBigEndian(existingValue);
            }

            var nodeId = GetNextNodeId();

            // Create both mappings atomically
            var batch = _store.CreateWriteBatch();

            // V:{handle} -> nodeId
            Span<byte> nodeIdBytes = stackalloc byte[8];
            StableHash.WriteBigEndian(nodeId, nodeIdBytes);
            batch.Put(mappingKey, nodeIdBytes);

            // R:{nodeId} -> handle
            var reverseKey = GraphKeySchema.ReverseMappingKey(nodeId);
            batch.Put(reverseKey, Encoding.UTF8.GetBytes(vertexHandle));

            _store.Write(batch);
            batch.Dispose();

            return nodeId;
        }
    }

    /// <summary>
    /// Try to get the internal node ID for a vertex handle without allocating.
    /// </summary>
    /// <param name="vertexHandle">Vertex handle.</param>
    /// <param name="nodeId">Internal node ID if found.</param>
    /// <returns>True if mapping exists.</returns>
    public bool TryGetNodeId(string vertexHandle, out long nodeId)
    {
        var mappingKey = GraphKeySchema.VertexMappingKey(vertexHandle);
        if (_store.TryGet(mappingKey, out var value) && value.Length == 8)
        {
            nodeId = StableHash.ReadBigEndian(value);
            return true;
        }
        nodeId = 0;
        return false;
    }

    /// <summary>
    /// Get the vertex handle for an internal node ID.
    /// </summary>
    /// <param name="nodeId">Internal node ID.</param>
    /// <returns>Vertex handle, or null if not found.</returns>
    public string? GetVertexHandle(long nodeId)
    {
        var reverseKey = GraphKeySchema.ReverseMappingKey(nodeId);
        if (_store.TryGet(reverseKey, out var value))
        {
            return Encoding.UTF8.GetString(value);
        }
        return null;
    }

    /// <summary>
    /// Delete mappings for a vertex handle.
    /// </summary>
    /// <param name="vertexHandle">Vertex handle to remove.</param>
    /// <returns>True if mappings existed and were deleted.</returns>
    public bool DeleteMapping(string vertexHandle)
    {
        if (!TryGetNodeId(vertexHandle, out var nodeId))
        {
            return false;
        }

        var batch = _store.CreateWriteBatch();
        batch.Delete(GraphKeySchema.VertexMappingKey(vertexHandle));
        batch.Delete(GraphKeySchema.ReverseMappingKey(nodeId));
        _store.Write(batch);
        batch.Dispose();

        return true;
    }

    private long GetNextNodeId()
    {
        var counterKey = GraphKeySchema.NextNodeIdKey();
        long nextId;

        if (_store.TryGet(counterKey, out var value) && value.Length == 8)
        {
            nextId = StableHash.ReadBigEndian(value) + 1;
        }
        else
        {
            nextId = 1; // Start from 1
        }

        Span<byte> newValue = stackalloc byte[8];
        StableHash.WriteBigEndian(nextId, newValue);
        _store.Put(counterKey, newValue);

        return nextId;
    }
}
