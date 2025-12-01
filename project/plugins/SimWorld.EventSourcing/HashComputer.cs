using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SimWorld.Abstractions;

namespace SimWorld.EventSourcing;

/// <summary>
/// Computes deterministic SHA256 hashes for <see cref="WorldEvent"/> instances
/// using canonical JSON with sorted keys.
/// </summary>
public static class HashComputer
{
    /// <summary>
    /// Computes the hash for the specified event using the given previous hash.
    /// </summary>
    /// <param name="evt">The event to hash.</param>
    /// <param name="previousHash">The hash of the previous event in the chain, or <c>null</c> for genesis.</param>
    /// <returns>A lowercase hexadecimal SHA256 hash string.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="evt"/> is <c>null</c>.</exception>
    public static string ComputeHash(WorldEvent evt, string? previousHash)
    {
        if (evt is null)
        {
            throw new ArgumentNullException(nameof(evt));
        }

        // Canonicalize payload first
        using var canonicalPayloadDoc = JsonDocument.Parse(CanonicalJsonSerializer.Serialize(evt.Payload));

        var canonicalObject = new
        {
            schemaVersion = evt.SchemaVersion,
            tick = evt.Tick,
            eventType = evt.EventType,
            domainLayer = evt.DomainLayer,
            entityType = evt.EntityType,
            entityId = evt.EntityId,
            payload = canonicalPayloadDoc.RootElement,
            previousHash = previousHash ?? string.Empty
        };

        var canonicalJson = CanonicalJsonSerializer.Serialize(canonicalObject);
        var bytes = Encoding.UTF8.GetBytes(canonicalJson);
        var hashBytes = SHA256.HashData(bytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    /// <summary>
    /// Computes the hash for the specified event using its <see cref="WorldEvent.PreviousHash"/> value.
    /// </summary>
    /// <param name="evt">The event to hash.</param>
    /// <returns>A lowercase hexadecimal SHA256 hash string.</returns>
    public static string ComputeHash(WorldEvent evt) => ComputeHash(evt, evt.PreviousHash);
}
