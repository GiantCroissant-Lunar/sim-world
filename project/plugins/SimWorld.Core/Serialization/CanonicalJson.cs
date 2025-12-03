using System;
using System.Text.Json;
using SimWorld.EventSourcing;

namespace SimWorld.Core.Serialization;

/// <summary>
/// Provides deterministic JSON serialization with alphabetically sorted keys
/// and compact output. This is used for canonicalizing JSON prior to hash
/// computation so that the same logical payload always produces the same
/// string representation.
/// </summary>
/// <remarks>
/// This class delegates to <see cref="CanonicalJsonSerializer"/> to ensure
/// a single source of truth for canonical JSON serialization across the codebase.
/// </remarks>
public static class CanonicalJson
{
    /// <summary>
    /// Serializes the specified object to deterministic canonical JSON.
    /// </summary>
    /// <typeparam name="T">Type of the value to serialize.</typeparam>
    /// <param name="value">Value to serialize. When <c>null</c>, the string "null" is returned.</param>
    /// <returns>Canonical JSON string representation of the value.</returns>
    public static string Serialize<T>(T value) => CanonicalJsonSerializer.Serialize(value);

    /// <summary>
    /// Serializes the root element of the specified <see cref="JsonDocument"/>
    /// to deterministic canonical JSON.
    /// </summary>
    /// <param name="document">Document whose root element should be serialized.</param>
    /// <returns>Canonical JSON string representation of the document.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <c>null</c>.</exception>
    public static string Serialize(JsonDocument document) => CanonicalJsonSerializer.Serialize(document);
}
