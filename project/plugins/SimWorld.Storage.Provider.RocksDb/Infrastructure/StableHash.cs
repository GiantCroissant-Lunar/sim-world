using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;

namespace SimWorld.Storage.Provider.RocksDb.Infrastructure;

/// <summary>
/// Provides deterministic hash functions for key generation.
/// CRITICAL: Never use .NET string.GetHashCode() for persisted identifiers.
/// These functions produce stable output across processes, machines, and .NET versions.
/// </summary>
public static class StableHash
{
    /// <summary>
    /// Computes a deterministic 32-bit hash using FNV-1a algorithm.
    /// </summary>
    /// <param name="data">Input bytes.</param>
    /// <returns>32-bit hash value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint Fnv1a32(ReadOnlySpan<byte> data)
    {
        const uint FnvPrime = 0x01000193;
        const uint FnvOffsetBasis = 0x811c9dc5;

        var hash = FnvOffsetBasis;
        foreach (var b in data)
        {
            hash ^= b;
            hash *= FnvPrime;
        }
        return hash;
    }

    /// <summary>
    /// Computes a deterministic 32-bit hash for a string using FNV-1a on UTF-8 bytes.
    /// </summary>
    /// <param name="value">Input string.</param>
    /// <returns>32-bit hash value.</returns>
    public static uint Fnv1a32(string value)
    {
        if (string.IsNullOrEmpty(value))
            return Fnv1a32(ReadOnlySpan<byte>.Empty);

        var byteCount = Encoding.UTF8.GetByteCount(value);
        Span<byte> buffer = byteCount <= 256 ? stackalloc byte[byteCount] : new byte[byteCount];
        Encoding.UTF8.GetBytes(value, buffer);
        return Fnv1a32(buffer);
    }

    /// <summary>
    /// Computes a deterministic 64-bit hash using FNV-1a algorithm.
    /// </summary>
    /// <param name="data">Input bytes.</param>
    /// <returns>64-bit hash value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ulong Fnv1a64(ReadOnlySpan<byte> data)
    {
        const ulong FnvPrime = 0x00000100000001B3;
        const ulong FnvOffsetBasis = 0xcbf29ce484222325;

        var hash = FnvOffsetBasis;
        foreach (var b in data)
        {
            hash ^= b;
            hash *= FnvPrime;
        }
        return hash;
    }

    /// <summary>
    /// Computes a deterministic 64-bit hash for a string using FNV-1a on UTF-8 bytes.
    /// </summary>
    /// <param name="value">Input string.</param>
    /// <returns>64-bit hash value.</returns>
    public static ulong Fnv1a64(string value)
    {
        if (string.IsNullOrEmpty(value))
            return Fnv1a64(ReadOnlySpan<byte>.Empty);

        var byteCount = Encoding.UTF8.GetByteCount(value);
        Span<byte> buffer = byteCount <= 256 ? stackalloc byte[byteCount] : new byte[byteCount];
        Encoding.UTF8.GetBytes(value, buffer);
        return Fnv1a64(buffer);
    }

    /// <summary>
    /// Computes a deterministic edge type identifier from collection name.
    /// </summary>
    /// <param name="edgeCollectionName">Edge collection name (e.g., "evolves_from").</param>
    /// <returns>Stable 32-bit identifier for use in keys.</returns>
    public static int GetEdgeTypeId(string edgeCollectionName)
    {
        return unchecked((int)Fnv1a32(edgeCollectionName));
    }

    /// <summary>
    /// Writes a long value in big-endian format for lexicographic ordering.
    /// </summary>
    /// <param name="value">Value to write.</param>
    /// <param name="destination">Destination span (must be at least 8 bytes).</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void WriteBigEndian(long value, Span<byte> destination)
    {
        BinaryPrimitives.WriteInt64BigEndian(destination, value);
    }

    /// <summary>
    /// Reads a long value from big-endian bytes.
    /// </summary>
    /// <param name="source">Source span (must be at least 8 bytes).</param>
    /// <returns>The value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static long ReadBigEndian(ReadOnlySpan<byte> source)
    {
        return BinaryPrimitives.ReadInt64BigEndian(source);
    }

    /// <summary>
    /// Writes a ulong value in big-endian format for lexicographic ordering.
    /// </summary>
    /// <param name="value">Value to write.</param>
    /// <param name="destination">Destination span (must be at least 8 bytes).</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void WriteBigEndian(ulong value, Span<byte> destination)
    {
        BinaryPrimitives.WriteUInt64BigEndian(destination, value);
    }

    /// <summary>
    /// Reads a ulong value from big-endian bytes.
    /// </summary>
    /// <param name="source">Source span (must be at least 8 bytes).</param>
    /// <returns>The value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ulong ReadBigEndianUInt64(ReadOnlySpan<byte> source)
    {
        return BinaryPrimitives.ReadUInt64BigEndian(source);
    }

    /// <summary>
    /// Writes an int value in big-endian format for lexicographic ordering.
    /// </summary>
    /// <param name="value">Value to write.</param>
    /// <param name="destination">Destination span (must be at least 4 bytes).</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void WriteBigEndian(int value, Span<byte> destination)
    {
        BinaryPrimitives.WriteInt32BigEndian(destination, value);
    }

    /// <summary>
    /// Reads an int value from big-endian bytes.
    /// </summary>
    /// <param name="source">Source span (must be at least 4 bytes).</param>
    /// <returns>The value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int ReadBigEndianInt32(ReadOnlySpan<byte> source)
    {
        return BinaryPrimitives.ReadInt32BigEndian(source);
    }
}
