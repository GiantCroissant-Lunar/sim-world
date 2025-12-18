using SimWorld.Storage.Provider.RocksDb.Graph;
using SimWorld.Storage.Provider.RocksDb.Infrastructure;
using Xunit;

namespace SimWorld.Storage.Provider.RocksDb.Tests;

/// <summary>
/// Tests for <see cref="GraphKeySchema"/> key encoding.
/// </summary>
public class GraphKeySchemaTests
{
    [Fact]
    public void VertexMappingKey_ProducesCorrectFormat()
    {
        const string handle = "regions/abc123";

        var key = GraphKeySchema.VertexMappingKey(handle);
        var keyStr = System.Text.Encoding.UTF8.GetString(key);

        Assert.StartsWith("V:", keyStr);
        Assert.EndsWith(handle, keyStr);
    }

    [Fact]
    public void ReverseMappingKey_ProducesCorrectPrefix()
    {
        const long nodeId = 42;

        var key = GraphKeySchema.ReverseMappingKey(nodeId);

        Assert.Equal((byte)'R', key[0]);
        Assert.Equal((byte)':', key[1]);
        Assert.Equal(10, key.Length); // R: + 8 bytes for nodeId
    }

    [Fact]
    public void OutboundKey_ProducesCorrectLength()
    {
        const long fromNodeId = 1;
        const int edgeTypeId = 100;
        const long toNodeId = 2;

        var key = GraphKeySchema.OutboundKey(fromNodeId, edgeTypeId, toNodeId);

        Assert.Equal(24, key.Length);
        Assert.Equal((byte)'O', key[0]);
        Assert.Equal((byte)':', key[1]);
    }

    [Fact]
    public void OutboundKey_ParseOutboundTarget_RoundTrips()
    {
        const long fromNodeId = 123;
        const int edgeTypeId = 456;
        const long toNodeId = 789;

        var key = GraphKeySchema.OutboundKey(fromNodeId, edgeTypeId, toNodeId);
        var parsedTarget = GraphKeySchema.ParseOutboundTarget(key);

        Assert.Equal(toNodeId, parsedTarget);
    }

    [Fact]
    public void InboundKey_ParseInboundSource_RoundTrips()
    {
        const long toNodeId = 100;
        const int edgeTypeId = 200;
        const long fromNodeId = 300;

        var key = GraphKeySchema.InboundKey(toNodeId, edgeTypeId, fromNodeId);
        var parsedSource = GraphKeySchema.ParseInboundSource(key);

        Assert.Equal(fromNodeId, parsedSource);
    }

    [Fact]
    public void OutboundScanPrefix_MatchesOutboundKey()
    {
        const long fromNodeId = 42;
        var edgeTypeId = StableHash.GetEdgeTypeId("evolves_from");
        const long toNodeId = 99;

        var prefix = GraphKeySchema.OutboundScanPrefix(fromNodeId, edgeTypeId);
        var fullKey = GraphKeySchema.OutboundKey(fromNodeId, edgeTypeId, toNodeId);

        Assert.True(GraphKeySchema.StartsWith(fullKey, prefix));
    }

    [Fact]
    public void OutboundScanPrefix_DoesNotMatchDifferentFrom()
    {
        const long fromNodeId1 = 42;
        const long fromNodeId2 = 43;
        var edgeTypeId = StableHash.GetEdgeTypeId("evolves_from");

        var prefix = GraphKeySchema.OutboundScanPrefix(fromNodeId1, edgeTypeId);
        var key = GraphKeySchema.OutboundKey(fromNodeId2, edgeTypeId, 99);

        Assert.False(GraphKeySchema.StartsWith(key, prefix));
    }

    [Fact]
    public void OutboundKeys_AreLexicographicallySorted()
    {
        const long fromNodeId = 1;
        const int edgeTypeId = 100;

        var key1 = GraphKeySchema.OutboundKey(fromNodeId, edgeTypeId, 10);
        var key2 = GraphKeySchema.OutboundKey(fromNodeId, edgeTypeId, 20);
        var key3 = GraphKeySchema.OutboundKey(fromNodeId, edgeTypeId, 30);

        // Keys should be sorted by target nodeId
        Assert.True(key1.AsSpan().SequenceCompareTo(key2) < 0);
        Assert.True(key2.AsSpan().SequenceCompareTo(key3) < 0);
    }

    [Fact]
    public void NextNodeIdKey_IsConstant()
    {
        var key1 = GraphKeySchema.NextNodeIdKey();
        var key2 = GraphKeySchema.NextNodeIdKey();

        Assert.Equal(key1, key2);
    }
}
