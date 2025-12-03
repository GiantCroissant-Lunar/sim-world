using System;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SimWorld.EventSourcing;

/// <summary>
/// Provides canonical JSON serialization with sorted object keys for deterministic hashing.
/// </summary>
public static class CanonicalJsonSerializer
{
    private static readonly JsonSerializerOptions BaseOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// Serializes a value to canonical JSON with sorted object keys.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value to serialize. When <c>null</c>, the string "null" is returned.</param>
    /// <returns>A canonical JSON string representation of the value.</returns>
    public static string Serialize<T>(T value)
    {
        if (value is null)
        {
            return "null";
        }

        var json = JsonSerializer.Serialize(value, BaseOptions);
        using var document = JsonDocument.Parse(json);
        return SerializeSorted(document.RootElement);
    }

    /// <summary>
    /// Serializes a JSON document to canonical JSON with sorted object keys.
    /// </summary>
    /// <param name="document">The JSON document to serialize.</param>
    /// <returns>A canonical JSON string with sorted keys.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <c>null</c>.</exception>
    public static string Serialize(JsonDocument document)
    {
        if (document is null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        return SerializeSorted(document.RootElement);
    }

    private static string SerializeSorted(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => SerializeObject(element),
        JsonValueKind.Array => SerializeArray(element),
        _ => element.GetRawText()
    };

    private static string SerializeObject(JsonElement obj)
    {
        var properties = obj
            .EnumerateObject()
            .OrderBy(p => p.Name, StringComparer.Ordinal)
            .Select(p =>
            {
                var encodedName = JsonEncodedText.Encode(p.Name, BaseOptions.Encoder).ToString();
                var value = SerializeSorted(p.Value);
                return $"\"{encodedName}\":{value}";
            });

        return "{" + string.Join(",", properties) + "}";
    }

    private static string SerializeArray(JsonElement array)
    {
        var items = array.EnumerateArray().Select(SerializeSorted);
        return "[" + string.Join(",", items) + "]";
    }
}
