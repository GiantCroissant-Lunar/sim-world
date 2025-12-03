using System;
using SimWorld.Abstractions;
using SimWorld.EventSourcing;

namespace SimWorld.Core.Hashing;

/// <summary>
/// Computes deterministic SHA256 hashes for <see cref="WorldEvent"/> instances
/// using canonical JSON with sorted keys.
/// </summary>
/// <remarks>
/// This class delegates to <see cref="HashComputer"/> to ensure
/// a single source of truth for event hashing across the codebase.
/// </remarks>
public static class EventHasher
{
    /// <summary>
    /// Computes the hash for the specified event using the given previous hash.
    /// </summary>
    /// <param name="evt">The event to hash.</param>
    /// <param name="previousHash">The hash of the previous event in the chain, or <c>null</c> for genesis.</param>
    /// <returns>A lowercase hexadecimal SHA256 hash string.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="evt"/> is <c>null</c>.</exception>
    public static string ComputeHash(WorldEvent evt, string? previousHash) => HashComputer.ComputeHash(evt, previousHash);
}
