using System.Text.Json;
using SimWorld.Core.Events.Migration;

namespace SimWorld.EventSourcing.Migration.Migrators;

/// <summary>
/// Example migrator demonstrating restructuring from flat fields to nested objects.
/// Migrates Speciation events from v1 to v2:
/// - V1 had flat fields: changedGenes, oldValues, newValues
/// - V2 has nested genomeDiff: { changedGenes, oldValues, newValues }
/// </summary>
public sealed class ExampleSpeciationV1ToV2Migrator : IEventMigrator
{
    /// <inheritdoc/>
    public string EventType => "Speciation";

    /// <inheritdoc/>
    public int FromVersion => 1;

    /// <inheritdoc/>
    public int ToVersion => 2;

    /// <inheritdoc/>
    public JsonDocument Migrate(JsonDocument oldPayload)
    {
        if (oldPayload is null)
        {
            throw new System.ArgumentNullException(nameof(oldPayload));
        }

        var root = oldPayload.RootElement;

        // Build the migrated structure
        var migrated = new
        {
            parentSpeciesId = root.GetProperty("parentSpeciesId").GetString(),
            childSpeciesId = root.GetProperty("childSpeciesId").GetString(),
            mechanism = root.GetProperty("mechanism").GetString(),
            mutationSummary = root.GetProperty("mutationSummary").GetString(),

            // New nested structure
            genomeDiff = new
            {
                changedGenes = GetJsonElementOrDefault(root, "changedGenes"),
                oldValues = GetJsonElementOrDefault(root, "oldValues"),
                newValues = GetJsonElementOrDefault(root, "newValues")
            },

            // Optional field from v1
            environmentalPressure = root.TryGetProperty("environmentalPressure", out var ep)
                ? ep.GetString()
                : null
        };

        return JsonDocument.Parse(JsonSerializer.Serialize(migrated));
    }

    private static JsonElement? GetJsonElementOrDefault(JsonElement root, string propertyName)
    {
        return root.TryGetProperty(propertyName, out var element) ? element : (JsonElement?)null;
    }
}
