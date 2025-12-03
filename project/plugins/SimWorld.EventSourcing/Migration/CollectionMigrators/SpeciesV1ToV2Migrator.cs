using System.Text.Json;
using SimWorld.Core.Events.Migration;

namespace SimWorld.EventSourcing.Migration.CollectionMigrators;

/// <summary>
/// Migrates Species entities from v1 to v2 schema.
/// Changes:
/// - Renames 'population' to 'currentPopulation'
/// - Adds 'genome' object with default values
/// - Adds 'populationHistory' array with initial entry
/// - Status enum expanded (existing values remain valid)
/// </summary>
public sealed class SpeciesV1ToV2Migrator : ICollectionMigrator
{
    /// <inheritdoc />
    public string CollectionName => "species";

    /// <inheritdoc />
    public int FromVersion => 1;

    /// <inheritdoc />
    public int ToVersion => 2;

    /// <inheritdoc />
    public IEnumerable<JsonDocument> MigrateCollection(IEnumerable<JsonDocument> entities)
    {
        foreach (var entity in entities)
        {
            yield return MigrateEntity(entity);
        }
    }

    /// <inheritdoc />
    public JsonDocument MigrateEntity(JsonDocument entity)
    {
        var root = entity.RootElement;

        // Extract existing fields
        var id = GetStringProperty(root, "id", "");
        var name = GetStringProperty(root, "name", "");
        var scientificName = GetStringProperty(root, "scientificName", "");
        var domain = GetStringProperty(root, "domain", "fauna");
        var status = GetStringProperty(root, "status", "extant");
        var parentSpeciesId = GetNullableStringProperty(root, "parentSpeciesId");
        var firstAppearanceTick = GetIntProperty(root, "firstAppearanceTick", 0);
        var extinctionTick = GetNullableIntProperty(root, "extinctionTick");
        var traits = GetStringArrayProperty(root, "traits");
        var habitatRegionIds = GetStringArrayProperty(root, "habitatRegionIds");

        // Get old 'population' field (renamed to currentPopulation in v2)
        var population = GetIntProperty(root, "population", 0);

        // Build migrated entity
        var migrated = new
        {
            id,
            name,
            scientificName,
            domain,
            status,
            parentSpeciesId,
            firstAppearanceTick,
            extinctionTick,
            traits,
            habitatRegionIds,

            // Renamed field
            currentPopulation = population,

            // New fields with defaults
            genome = new
            {
                genes = Array.Empty<string>(),
                mutationRate = 0.01,
                diversity = 0.5
            },
            populationHistory = population > 0
                ? new[] { new { tick = firstAppearanceTick, count = population } }
                : Array.Empty<object>(),

            // Updated schema version
            schemaVersion = 2
        };

        return JsonDocument.Parse(JsonSerializer.Serialize(migrated));
    }

    private static string GetStringProperty(JsonElement element, string name, string defaultValue)
    {
        return element.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString() ?? defaultValue
            : defaultValue;
    }

    private static string? GetNullableStringProperty(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var prop))
            return null;

        return prop.ValueKind == JsonValueKind.String ? prop.GetString() : null;
    }

    private static int GetIntProperty(JsonElement element, string name, int defaultValue)
    {
        return element.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.Number
            ? prop.GetInt32()
            : defaultValue;
    }

    private static int? GetNullableIntProperty(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var prop))
            return null;

        return prop.ValueKind == JsonValueKind.Number ? prop.GetInt32() : null;
    }

    private static string[] GetStringArrayProperty(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var prop) || prop.ValueKind != JsonValueKind.Array)
            return Array.Empty<string>();

        return prop.EnumerateArray()
            .Where(e => e.ValueKind == JsonValueKind.String)
            .Select(e => e.GetString() ?? "")
            .ToArray();
    }
}
