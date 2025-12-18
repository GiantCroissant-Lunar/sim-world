using System.Text;
using SimWorld.Storage.Provider.RocksDb.Infrastructure;

namespace SimWorld.Storage.Provider.RocksDb.Events;

/// <summary>
/// Event key schema for RocksDB/LMDB-based event store.
/// Implements RFC-026 §10.3 deterministic key schema.
///
/// Key format (per-world database):
/// - E:{domainLayer}:{tick}:{seq}               -> EventRecord
/// - H:{domainLayer}                            -> EventHead (tick, seq, eventId, hash)
/// - G:genesis                                  -> eventId (genesis marker)
/// - W:hash                                     -> world hash cache
/// </summary>
public static class EventKeySchema
{
    // Key prefixes
    private static readonly byte[] EventPrefix = "E:"u8.ToArray();
    private static readonly byte[] HeadPrefix = "H:"u8.ToArray();
    private static readonly byte[] GenesisKey = "G:genesis"u8.ToArray();
    private static readonly byte[] WorldHashKey = "W:hash"u8.ToArray();

    /// <summary>
    /// Build an event record key: E:{domainLayer}:{tick}:{seq}.
    /// Uses big-endian encoding for tick and seq for lexicographic ordering.
    /// </summary>
    /// <param name="domainLayer">Domain layer name.</param>
    /// <param name="tick">Simulation tick.</param>
    /// <param name="seq">Sequence number within tick.</param>
    /// <returns>Key bytes.</returns>
    public static byte[] EventRecordKey(string domainLayer, long tick, long seq)
    {
        var domainBytes = Encoding.UTF8.GetBytes(domainLayer);
        // E: (2) + domain + : (1) + tick (8) + : (1) + seq (8)
        var key = new byte[2 + domainBytes.Length + 1 + 8 + 1 + 8];

        EventPrefix.CopyTo(key, 0);
        domainBytes.CopyTo(key, 2);
        key[2 + domainBytes.Length] = (byte)':';
        StableHash.WriteBigEndian(tick, key.AsSpan(3 + domainBytes.Length));
        key[11 + domainBytes.Length] = (byte)':';
        StableHash.WriteBigEndian(seq, key.AsSpan(12 + domainBytes.Length));

        return key;
    }

    /// <summary>
    /// Build an event scan prefix for a domain layer.
    /// </summary>
    /// <param name="domainLayer">Domain layer name.</param>
    /// <returns>Prefix bytes.</returns>
    public static byte[] EventDomainPrefix(string domainLayer)
    {
        var domainBytes = Encoding.UTF8.GetBytes(domainLayer);
        // E: (2) + domain + : (1)
        var prefix = new byte[2 + domainBytes.Length + 1];

        EventPrefix.CopyTo(prefix, 0);
        domainBytes.CopyTo(prefix, 2);
        prefix[2 + domainBytes.Length] = (byte)':';

        return prefix;
    }

    /// <summary>
    /// Build an event scan prefix for a domain layer starting at a specific tick.
    /// </summary>
    /// <param name="domainLayer">Domain layer name.</param>
    /// <param name="fromTick">Starting tick (inclusive).</param>
    /// <returns>Prefix bytes.</returns>
    public static byte[] EventDomainTickPrefix(string domainLayer, long fromTick)
    {
        var domainBytes = Encoding.UTF8.GetBytes(domainLayer);
        // E: (2) + domain + : (1) + tick (8) + : (1)
        var prefix = new byte[2 + domainBytes.Length + 1 + 8 + 1];

        EventPrefix.CopyTo(prefix, 0);
        domainBytes.CopyTo(prefix, 2);
        prefix[2 + domainBytes.Length] = (byte)':';
        StableHash.WriteBigEndian(fromTick, prefix.AsSpan(3 + domainBytes.Length));
        prefix[11 + domainBytes.Length] = (byte)':';

        return prefix;
    }

    /// <summary>
    /// Build a chain head key: H:{domainLayer}.
    /// </summary>
    /// <param name="domainLayer">Domain layer name.</param>
    /// <returns>Key bytes.</returns>
    public static byte[] ChainHeadKey(string domainLayer)
    {
        var domainBytes = Encoding.UTF8.GetBytes(domainLayer);
        var key = new byte[HeadPrefix.Length + domainBytes.Length];

        HeadPrefix.CopyTo(key, 0);
        domainBytes.CopyTo(key, HeadPrefix.Length);

        return key;
    }

    /// <summary>
    /// Get the genesis marker key.
    /// </summary>
    /// <returns>Key bytes.</returns>
    public static byte[] GetGenesisKey() => GenesisKey;

    /// <summary>
    /// Get the world hash cache key.
    /// </summary>
    /// <returns>Key bytes.</returns>
    public static byte[] GetWorldHashKey() => WorldHashKey;

    /// <summary>
    /// Parse tick from an event key.
    /// </summary>
    /// <param name="key">Full event key.</param>
    /// <param name="domainLayerLength">Length of domain layer string in bytes.</param>
    /// <returns>Tick value.</returns>
    public static long ParseTick(ReadOnlySpan<byte> key, int domainLayerLength)
    {
        // Tick starts at position 3 + domainLength
        return StableHash.ReadBigEndian(key.Slice(3 + domainLayerLength, 8));
    }

    /// <summary>
    /// Parse sequence from an event key.
    /// </summary>
    /// <param name="key">Full event key.</param>
    /// <param name="domainLayerLength">Length of domain layer string in bytes.</param>
    /// <returns>Sequence value.</returns>
    public static long ParseSeq(ReadOnlySpan<byte> key, int domainLayerLength)
    {
        // Seq starts at position 12 + domainLength
        return StableHash.ReadBigEndian(key.Slice(12 + domainLayerLength, 8));
    }

    /// <summary>
    /// Check if a key starts with a given prefix.
    /// </summary>
    public static bool StartsWith(ReadOnlySpan<byte> key, ReadOnlySpan<byte> prefix)
    {
        return key.Length >= prefix.Length && key.Slice(0, prefix.Length).SequenceEqual(prefix);
    }

    /// <summary>
    /// Check if a key starts with the chain head prefix.
    /// </summary>
    public static bool IsChainHeadKey(ReadOnlySpan<byte> key)
    {
        return StartsWith(key, HeadPrefix);
    }

    /// <summary>
    /// Extract domain layer from a chain head key.
    /// </summary>
    /// <param name="key">Chain head key.</param>
    /// <returns>Domain layer name.</returns>
    public static string ParseChainHeadDomain(ReadOnlySpan<byte> key)
    {
        // Skip "H:" prefix
        return Encoding.UTF8.GetString(key.Slice(HeadPrefix.Length));
    }
}
