using System.Text.Json;
using SimWorld.Core.Serialization;
using Xunit;

namespace SimWorld.Tests.Unit.Serialization;

public class CanonicalJsonTests
{
    [Fact]
    public void Serialize_DocumentsWithDifferentKeyOrders_ProduceSameOutput()
    {
        const string json1 = "{\"b\":2,\"a\":1}";
        const string json2 = "{\"a\":1,\"b\":2}";

        using var doc1 = JsonDocument.Parse(json1);
        using var doc2 = JsonDocument.Parse(json2);

        var result1 = CanonicalJson.Serialize(doc1);
        var result2 = CanonicalJson.Serialize(doc2);

        Assert.Equal(result1, result2);
    }

    [Fact]
    public void Serialize_NestedObjects_AreCanonicalizedRecursively()
    {
        const string json1 = "{\"outer\":{\"b\":2,\"a\":1},\"c\":3}";
        const string json2 = "{\"c\":3,\"outer\":{\"a\":1,\"b\":2}}";

        using var doc1 = JsonDocument.Parse(json1);
        using var doc2 = JsonDocument.Parse(json2);

        var result1 = CanonicalJson.Serialize(doc1);
        var result2 = CanonicalJson.Serialize(doc2);

        Assert.Equal(result1, result2);
        Assert.Equal("{\"c\":3,\"outer\":{\"a\":1,\"b\":2}}", result1);
    }

    [Fact]
    public void Serialize_Arrays_PreserveElementOrder()
    {
        using var doc = JsonDocument.Parse("[3,1,2]");

        var result = CanonicalJson.Serialize(doc);

        Assert.Equal("[3,1,2]", result);
    }

    [Fact]
    public void Serialize_SpecialCharacters_RoundTripThroughCanonicalForm()
    {
        const string original = "Hello \"world\" \\";

        var payload = new { text = original };
        var json = JsonSerializer.Serialize(payload);

        using var doc = JsonDocument.Parse(json);
        var canonical = CanonicalJson.Serialize(doc);
        using var roundTripped = JsonDocument.Parse(canonical);

        var value = roundTripped.RootElement.GetProperty("text").GetString();
        Assert.Equal(original, value);
    }

    [Fact]
    public void Serialize_HandlesNullValuesAndEmptyContainers()
    {
        using var doc = JsonDocument.Parse("{\"value\":null,\"emptyObj\":{},\"emptyArray\":[]}");

        var result = CanonicalJson.Serialize(doc);

        Assert.Equal("{\"emptyArray\":[],\"emptyObj\":{},\"value\":null}", result);
    }

    [Fact]
    public void Serialize_GenericObject_IsDeterministic()
    {
        var obj = new
        {
            Name = "Test",
            Values = new[] { 3, 1, 2 },
            Nested = new { B = 2, A = 1 }
        };

        var first = CanonicalJson.Serialize(obj);

        for (var i = 0; i < 100; i++)
        {
            var next = CanonicalJson.Serialize(obj);
            Assert.Equal(first, next);
        }
    }
}
