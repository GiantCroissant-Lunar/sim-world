using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using NJsonSchema;

namespace SimWorld.Time.Runtime;

/// <summary>
/// Utility for loading and validating <see cref="CalendarDefinition"/> instances
/// from JSON using the canonical JSON Schema definition.
/// </summary>
public static class CalendarDefinitionLoader
{
    private sealed class CanonicalTickJsonConverter : JsonConverter<SimWorld.Time.CanonicalTick>
    {
        public override SimWorld.Time.CanonicalTick Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.Number)
            {
                throw new JsonException($"Expected number for CanonicalTick but got {reader.TokenType}.");
            }

            var value = reader.GetInt64();
            return new SimWorld.Time.CanonicalTick(value);
        }

        public override void Write(Utf8JsonWriter writer, SimWorld.Time.CanonicalTick value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue(value.Value);
        }
    }

    /// <summary>
    /// Loads the calendar definition JSON schema from a file.
    /// </summary>
    /// <param name="schemaPath">Path to <c>calendar-definition.schema.json</c>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The parsed <see cref="JsonSchema"/> instance.</returns>
    public static async Task<JsonSchema> LoadSchemaFromFileAsync(
        string schemaPath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(schemaPath))
        {
            throw new ArgumentException("Schema path must be provided.", nameof(schemaPath));
        }

        await using var stream = File.OpenRead(schemaPath);
        using var reader = new StreamReader(stream);
        var json = await reader.ReadToEndAsync().ConfigureAwait(false);

        cancellationToken.ThrowIfCancellationRequested();
        return await JsonSchema.FromJsonAsync(json, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Validates JSON against the provided schema and deserializes it into a <see cref="CalendarDefinition"/>.
    /// </summary>
    /// <param name="json">Raw JSON string.</param>
    /// <param name="schema">The JSON Schema to validate against.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A validated <see cref="CalendarDefinition"/> instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when inputs are null.</exception>
    /// <exception cref="ArgumentException">Thrown when validation fails.</exception>
    public static async Task<CalendarDefinition> LoadFromJsonAsync(
        string json,
        JsonSchema schema,
        CancellationToken cancellationToken = default)
    {
        if (json is null)
        {
            throw new ArgumentNullException(nameof(json));
        }

        if (schema is null)
        {
            throw new ArgumentNullException(nameof(schema));
        }

        cancellationToken.ThrowIfCancellationRequested();

        // NJsonSchema's core validation API is synchronous.
        var errors = schema.Validate(json);
        if (errors.Any())
        {
            var message = "CalendarDefinition JSON failed schema validation: " +
                          string.Join("; ", errors.Select(e => $"{e.Path}: {e.Kind}"));
            throw new ArgumentException(message);
        }

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        options.Converters.Add(new JsonStringEnumConverter());
        options.Converters.Add(new CanonicalTickJsonConverter());

        var definition = JsonSerializer.Deserialize<CalendarDefinition>(json, options);

        if (definition is null)
        {
            throw new InvalidOperationException("Deserialization of CalendarDefinition returned null.");
        }

        return definition;
    }
}
