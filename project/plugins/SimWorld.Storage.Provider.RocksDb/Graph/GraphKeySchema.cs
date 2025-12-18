using System.Buffers;
using System.Text;

namespace SimWorld.Storage.Provider.RocksDb.Graph;

/// <summary>
/// Graph key schema for RocksDB-based graph store.
/// Implements RFC-026 §9.6 deterministic key schema.
///
/// Key format (per-world database):
/// - V:{vertexHandle}                      -> nodeId (8 bytes BE for ordering)
/// - R:{nodeId}                            -> vertexHandle (UTF-8)
/// - C:nextNodeId                          -> counter (8 bytes BE)
/// - O:{fromNodeId}:{edgeTypeId}:{toNodeId} -> edgePayload (optional)
/// - I:{toNodeId}:{edgeTypeId}:{fromNodeId} -> edgePayload (optional)
///
/// Note: All numeric values use big-endian encoding for lexicographic key ordering.
/// </summary>
public static class GraphKeySchema
{
    // Key prefixes
    private static readonly byte[] VertexMappingPrefix = "V:"u8.ToArray();
    private static readonly byte[] ReverseMappingPrefix = "R:"u8.ToArray();
    private static readonly byte[] CounterKey = "C:nextNodeId"u8.ToArray();
    private static readonly byte[] OutboundPrefix = "O:"u8.ToArray();
    private static readonly byte[] InboundPrefix = "I:"u8.ToArray();

    /// <summary>
    /// Build a vertex mapping key: V:{vertexHandle} -> nodeId.
    /// </summary>
    /// <param name="vertexHandle">Vertex handle (e.g., "regions/abc123").</param>
    /// <returns>Key bytes.</returns>
    public static byte[] VertexMappingKey(string vertexHandle)
    {
        var handleBytes = Encoding.UTF8.GetBytes(vertexHandle);
        var key = new byte[VertexMappingPrefix.Length + handleBytes.Length];
        VertexMappingPrefix.CopyTo(key, 0);
        handleBytes.CopyTo(key, VertexMappingPrefix.Length);
        return key;
    }

    /// <summary>
    /// Build a reverse mapping key: R:{nodeId} -> vertexHandle.
    /// </summary>
    /// <param name="nodeId">Internal node ID.</param>
    /// <returns>Key bytes.</returns>
    public static byte[] ReverseMappingKey(long nodeId)
    {
        var key = new byte[ReverseMappingPrefix.Length + 8];
        ReverseMappingPrefix.CopyTo(key, 0);
        Infrastructure.StableHash.WriteBigEndian(nodeId, key.AsSpan(ReverseMappingPrefix.Length));
        return key;
    }

    /// <summary>
    /// Get the counter key for allocating new node IDs.
    /// </summary>
    /// <returns>Key bytes.</returns>
    public static byte[] NextNodeIdKey() => CounterKey;

    /// <summary>
    /// Build an outbound edge key: O:{fromNodeId}:{edgeTypeId}:{toNodeId}.
    /// </summary>
    /// <param name="fromNodeId">Source node ID.</param>
    /// <param name="edgeTypeId">Stable edge type identifier (from StableHash.GetEdgeTypeId).</param>
    /// <param name="toNodeId">Target node ID.</param>
    /// <returns>Key bytes.</returns>
    public static byte[] OutboundKey(long fromNodeId, int edgeTypeId, long toNodeId)
    {
        // O: (2) + fromNodeId (8) + : (1) + edgeTypeId (4) + : (1) + toNodeId (8) = 24
        var key = new byte[24];
        OutboundPrefix.CopyTo(key, 0);
        Infrastructure.StableHash.WriteBigEndian(fromNodeId, key.AsSpan(2));
        key[10] = (byte)':';
        Infrastructure.StableHash.WriteBigEndian(edgeTypeId, key.AsSpan(11));
        key[15] = (byte)':';
        Infrastructure.StableHash.WriteBigEndian(toNodeId, key.AsSpan(16));
        return key;
    }

    /// <summary>
    /// Build an outbound scan prefix for all edges from a node of a specific type.
    /// </summary>
    /// <param name="fromNodeId">Source node ID.</param>
    /// <param name="edgeTypeId">Stable edge type identifier.</param>
    /// <returns>Prefix bytes.</returns>
    public static byte[] OutboundScanPrefix(long fromNodeId, int edgeTypeId)
    {
        // O: (2) + fromNodeId (8) + : (1) + edgeTypeId (4) + : (1) = 16
        var prefix = new byte[16];
        OutboundPrefix.CopyTo(prefix, 0);
        Infrastructure.StableHash.WriteBigEndian(fromNodeId, prefix.AsSpan(2));
        prefix[10] = (byte)':';
        Infrastructure.StableHash.WriteBigEndian(edgeTypeId, prefix.AsSpan(11));
        prefix[15] = (byte)':';
        return prefix;
    }

    /// <summary>
    /// Build an outbound scan prefix for all edges from a node (any type).
    /// </summary>
    /// <param name="fromNodeId">Source node ID.</param>
    /// <returns>Prefix bytes.</returns>
    public static byte[] OutboundScanPrefixAny(long fromNodeId)
    {
        // O: (2) + fromNodeId (8) + : (1) = 11
        var prefix = new byte[11];
        OutboundPrefix.CopyTo(prefix, 0);
        Infrastructure.StableHash.WriteBigEndian(fromNodeId, prefix.AsSpan(2));
        prefix[10] = (byte)':';
        return prefix;
    }

    /// <summary>
    /// Build an inbound edge key: I:{toNodeId}:{edgeTypeId}:{fromNodeId}.
    /// </summary>
    /// <param name="toNodeId">Target node ID.</param>
    /// <param name="edgeTypeId">Stable edge type identifier.</param>
    /// <param name="fromNodeId">Source node ID.</param>
    /// <returns>Key bytes.</returns>
    public static byte[] InboundKey(long toNodeId, int edgeTypeId, long fromNodeId)
    {
        // I: (2) + toNodeId (8) + : (1) + edgeTypeId (4) + : (1) + fromNodeId (8) = 24
        var key = new byte[24];
        InboundPrefix.CopyTo(key, 0);
        Infrastructure.StableHash.WriteBigEndian(toNodeId, key.AsSpan(2));
        key[10] = (byte)':';
        Infrastructure.StableHash.WriteBigEndian(edgeTypeId, key.AsSpan(11));
        key[15] = (byte)':';
        Infrastructure.StableHash.WriteBigEndian(fromNodeId, key.AsSpan(16));
        return key;
    }

    /// <summary>
    /// Build an inbound scan prefix for all edges to a node of a specific type.
    /// </summary>
    /// <param name="toNodeId">Target node ID.</param>
    /// <param name="edgeTypeId">Stable edge type identifier.</param>
    /// <returns>Prefix bytes.</returns>
    public static byte[] InboundScanPrefix(long toNodeId, int edgeTypeId)
    {
        // I: (2) + toNodeId (8) + : (1) + edgeTypeId (4) + : (1) = 16
        var prefix = new byte[16];
        InboundPrefix.CopyTo(prefix, 0);
        Infrastructure.StableHash.WriteBigEndian(toNodeId, prefix.AsSpan(2));
        prefix[10] = (byte)':';
        Infrastructure.StableHash.WriteBigEndian(edgeTypeId, prefix.AsSpan(11));
        prefix[15] = (byte)':';
        return prefix;
    }

    /// <summary>
    /// Build an inbound scan prefix for all edges to a node (any type).
    /// </summary>
    /// <param name="toNodeId">Target node ID.</param>
    /// <returns>Prefix bytes.</returns>
    public static byte[] InboundScanPrefixAny(long toNodeId)
    {
        // I: (2) + toNodeId (8) + : (1) = 11
        var prefix = new byte[11];
        InboundPrefix.CopyTo(prefix, 0);
        Infrastructure.StableHash.WriteBigEndian(toNodeId, prefix.AsSpan(2));
        prefix[10] = (byte)':';
        return prefix;
    }

    /// <summary>
    /// Parse target nodeId from an outbound key.
    /// </summary>
    /// <param name="key">Full outbound key.</param>
    /// <returns>Target node ID.</returns>
    public static long ParseOutboundTarget(ReadOnlySpan<byte> key)
    {
        // Target is at position 16 (last 8 bytes)
        return Infrastructure.StableHash.ReadBigEndian(key.Slice(16));
    }

    /// <summary>
    /// Parse source nodeId from an inbound key.
    /// </summary>
    /// <param name="key">Full inbound key.</param>
    /// <returns>Source node ID.</returns>
    public static long ParseInboundSource(ReadOnlySpan<byte> key)
    {
        // Source is at position 16 (last 8 bytes)
        return Infrastructure.StableHash.ReadBigEndian(key.Slice(16));
    }

    /// <summary>
    /// Check if a key starts with a given prefix.
    /// </summary>
    public static bool StartsWith(ReadOnlySpan<byte> key, ReadOnlySpan<byte> prefix)
    {
        return key.Length >= prefix.Length && key.Slice(0, prefix.Length).SequenceEqual(prefix);
    }
}
