using System.Text.Json;
using SimWorld.EventSourcing;
using Xunit;

namespace SimWorld.Tests.Unit.EventSourcing;

public class CanonicalJsonSerializerTests
{
    [Fact]
    public void Serialize_SameInput_ProducesIdenticalJson()
    {
        using var doc = JsonDocument.Parse("{\"z\":1,\"a\":2}");

        var first = CanonicalJsonSerializer.Serialize(doc);
        var second = CanonicalJsonSerializer.Serialize(doc);

        Assert.Equal(first, second);
    }

    [Fact]
    public void Serialize_SortsTopLevelKeys()
    {
        using var doc = JsonDocument.Parse("{\"z\":1,\"a\":2,\"m\":3}");

        var json = CanonicalJsonSerializer.Serialize(doc);

        Assert.Equal("{\"a\":2,\"m\":3,\"z\":1}", json);
    }

    [Fact]
    public void Serialize_SortsNestedObjectKeys()
    {
        using var doc = JsonDocument.Parse("{\"outer\":{\"z\":1,\"a\":2},\"k\":5}");

        var json = CanonicalJsonSerializer.Serialize(doc);

        Assert.Equal("{\"k\":5,\"outer\":{\"a\":2,\"z\":1}}", json);
    }
}
