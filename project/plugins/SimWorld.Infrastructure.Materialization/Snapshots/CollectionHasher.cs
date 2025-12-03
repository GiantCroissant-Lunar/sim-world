using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Core.Serialization;

namespace SimWorld.Infrastructure.Materialization.Snapshots;

/// <summary>
/// Computes deterministic hashes for materialized collections using
/// canonical JSON and stable document ordering.
/// </summary>
public sealed class CollectionHasher
{
    /// <summary>
    /// Computes a deterministic SHA-256 hash for the specified collection
    /// of documents. Documents are ordered by their identifier property
    /// ("Id", "Key", or "_key") when present to ensure ordering
    /// independence.
    /// </summary>
    /// <typeparam name="T">Document type.</typeparam>
    /// <param name="documents">Documents to hash. May be empty but not null.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>Lowercase hexadecimal SHA-256 hash string.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="documents"/> is null.</exception>
    public async Task<string> ComputeHashAsync<T>(
        IAsyncEnumerable<T> documents,
        CancellationToken cancellationToken = default)
    {
        if (documents is null) throw new ArgumentNullException(nameof(documents));

        // Materialize into a list so we can apply a stable ordering. For
        // very large collections, this may be replaced with a streaming
        // approach that assumes pre-sorted input.
        var list = new List<T>();

        await foreach (var doc in documents.WithCancellation(cancellationToken))
        {
            list.Add(doc);
        }

        list.Sort((a, b) => string.CompareOrdinal(GetDocumentId(a), GetDocumentId(b)));

        using var sha = SHA256.Create();

        // Incrementally feed canonical JSON representations into the hash.
        foreach (var doc in list)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var canonicalJson = CanonicalJson.Serialize(doc);
            var bytes = Encoding.UTF8.GetBytes(canonicalJson);
            sha.TransformBlock(bytes, 0, bytes.Length, null, 0);

            // Separator to avoid accidental concatenation collisions.
            var separator = new byte[] { (byte)'\n' };
            sha.TransformBlock(separator, 0, separator.Length, null, 0);
        }

        sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);

        return Convert.ToHexString(sha.Hash ?? Array.Empty<byte>()).ToLowerInvariant();
    }

    private static string GetDocumentId<T>(T document)
    {
        if (document is null)
        {
            return string.Empty;
        }

        var type = document.GetType();
        var idProperty = type.GetProperty("Id")
                         ?? type.GetProperty("Key")
                         ?? type.GetProperty("_key");

        if (idProperty is null)
        {
            return string.Empty;
        }

        var value = idProperty.GetValue(document) as string;
        return value ?? string.Empty;
    }
}
