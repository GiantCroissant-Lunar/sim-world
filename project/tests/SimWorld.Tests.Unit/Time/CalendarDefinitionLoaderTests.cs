using System;
using System.IO;
using System.Threading.Tasks;
using NJsonSchema;
using SimWorld.Time;
using SimWorld.Time.Runtime;
using Xunit;

namespace SimWorld.Tests.Unit.Time;

public class CalendarDefinitionLoaderTests
{
    private static string GetSchemaPath()
    {
        // Tests run from bin/<Configuration>/net9.0; walk back to project root.
        var baseDir = AppContext.BaseDirectory;
        var schemaPath = Path.GetFullPath(
            Path.Combine(
                baseDir,
                "..", "..", "..", "..", "..", // back to project root
                "schemas",
                "time",
                "calendar-definition.schema.json"));

        return schemaPath;
    }

    private static async Task<JsonSchema> LoadSchemaAsync() =>
        await CalendarDefinitionLoader.LoadSchemaFromFileAsync(GetSchemaPath());

    [Fact]
    public async Task LoadFromJsonAsync_ValidJson_PassesValidation_AndDeserializes()
    {
        var schema = await LoadSchemaAsync();

        var json = """
        {
          "id": "calendar_elvish",
          "name": "Elvish Reckoning",
          "originTick": 10500000,
          "eras": [
            { "name": "First Age", "startTick": 0, "resetsYearCount": true }
          ],
          "overflowBehavior": "ContinueCounting"
        }
        """;

        var definition = await CalendarDefinitionLoader.LoadFromJsonAsync(json, schema);

        Assert.Equal("calendar_elvish", definition.Id);
        Assert.Equal("Elvish Reckoning", definition.Name);
        Assert.Equal(10_500_000, definition.OriginTick.Value);
        Assert.Single(definition.Eras);
        Assert.Equal("First Age", definition.Eras[0].Name);
    }

    [Fact]
    public async Task LoadFromJsonAsync_InvalidJson_ThrowsArgumentException()
    {
        var schema = await LoadSchemaAsync();

        // Missing required id and negative originTick, both violate the schema.
        var json = """
        {
          "name": "Broken Calendar",
          "originTick": -1,
          "eras": [
            { "name": "First Age", "startTick": 0, "resetsYearCount": true }
          ]
        }
        """;

        await Assert.ThrowsAsync<ArgumentException>(
            () => CalendarDefinitionLoader.LoadFromJsonAsync(json, schema));
    }
}
