using SimWorld.Storage.Provider.RocksDb.Graph;
using SimWorld.Storage.Provider.RocksDb.Infrastructure;
using Xunit;

namespace SimWorld.Storage.Provider.RocksDb.Tests;

/// <summary>
/// Tests for <see cref="GraphIdMapper"/> vertex handle to nodeId mapping.
/// </summary>
public class GraphIdMapperTests
{
    [Fact]
    public void GetOrAllocateNodeId_FirstCall_ReturnsOne()
    {
        using var store = new InMemoryKeyValueStore();
        var mapper = new GraphIdMapper(store);

        var nodeId = mapper.GetOrAllocateNodeId("regions/abc123");

        Assert.Equal(1, nodeId);
    }

    [Fact]
    public void GetOrAllocateNodeId_SameHandle_ReturnsSameId()
    {
        using var store = new InMemoryKeyValueStore();
        var mapper = new GraphIdMapper(store);

        var id1 = mapper.GetOrAllocateNodeId("regions/abc123");
        var id2 = mapper.GetOrAllocateNodeId("regions/abc123");

        Assert.Equal(id1, id2);
    }

    [Fact]
    public void GetOrAllocateNodeId_DifferentHandles_ReturnsDifferentIds()
    {
        using var store = new InMemoryKeyValueStore();
        var mapper = new GraphIdMapper(store);

        var id1 = mapper.GetOrAllocateNodeId("regions/abc123");
        var id2 = mapper.GetOrAllocateNodeId("regions/def456");
        var id3 = mapper.GetOrAllocateNodeId("species/xyz789");

        Assert.NotEqual(id1, id2);
        Assert.NotEqual(id2, id3);
        Assert.NotEqual(id1, id3);
    }

    [Fact]
    public void GetOrAllocateNodeId_AllocatesSequentially()
    {
        using var store = new InMemoryKeyValueStore();
        var mapper = new GraphIdMapper(store);

        var id1 = mapper.GetOrAllocateNodeId("handle1");
        var id2 = mapper.GetOrAllocateNodeId("handle2");
        var id3 = mapper.GetOrAllocateNodeId("handle3");

        Assert.Equal(1, id1);
        Assert.Equal(2, id2);
        Assert.Equal(3, id3);
    }

    [Fact]
    public void TryGetNodeId_ExistingHandle_ReturnsTrue()
    {
        using var store = new InMemoryKeyValueStore();
        var mapper = new GraphIdMapper(store);
        const string handle = "regions/abc123";
        var allocated = mapper.GetOrAllocateNodeId(handle);

        var found = mapper.TryGetNodeId(handle, out var nodeId);

        Assert.True(found);
        Assert.Equal(allocated, nodeId);
    }

    [Fact]
    public void TryGetNodeId_NonExistentHandle_ReturnsFalse()
    {
        using var store = new InMemoryKeyValueStore();
        var mapper = new GraphIdMapper(store);

        var found = mapper.TryGetNodeId("nonexistent", out var nodeId);

        Assert.False(found);
        Assert.Equal(0, nodeId);
    }

    [Fact]
    public void GetVertexHandle_ExistingNodeId_ReturnsHandle()
    {
        using var store = new InMemoryKeyValueStore();
        var mapper = new GraphIdMapper(store);
        const string expectedHandle = "regions/abc123";
        var nodeId = mapper.GetOrAllocateNodeId(expectedHandle);

        var handle = mapper.GetVertexHandle(nodeId);

        Assert.Equal(expectedHandle, handle);
    }

    [Fact]
    public void GetVertexHandle_NonExistentNodeId_ReturnsNull()
    {
        using var store = new InMemoryKeyValueStore();
        var mapper = new GraphIdMapper(store);

        var handle = mapper.GetVertexHandle(999);

        Assert.Null(handle);
    }

    [Fact]
    public void DeleteMapping_ExistingHandle_ReturnsTrue()
    {
        using var store = new InMemoryKeyValueStore();
        var mapper = new GraphIdMapper(store);
        const string handle = "regions/abc123";
        mapper.GetOrAllocateNodeId(handle);

        var deleted = mapper.DeleteMapping(handle);

        Assert.True(deleted);
        Assert.False(mapper.TryGetNodeId(handle, out _));
    }

    [Fact]
    public void DeleteMapping_NonExistentHandle_ReturnsFalse()
    {
        using var store = new InMemoryKeyValueStore();
        var mapper = new GraphIdMapper(store);

        var deleted = mapper.DeleteMapping("nonexistent");

        Assert.False(deleted);
    }

    [Fact]
    public void DeleteMapping_RemovesBothMappings()
    {
        using var store = new InMemoryKeyValueStore();
        var mapper = new GraphIdMapper(store);
        const string handle = "regions/abc123";
        var nodeId = mapper.GetOrAllocateNodeId(handle);

        mapper.DeleteMapping(handle);

        Assert.False(mapper.TryGetNodeId(handle, out _));
        Assert.Null(mapper.GetVertexHandle(nodeId));
    }
}
