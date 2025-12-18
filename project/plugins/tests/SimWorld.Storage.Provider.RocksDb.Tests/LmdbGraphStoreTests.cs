using SimWorld.Abstractions.Storage;
using SimWorld.Storage.Provider.RocksDb.Graph;
using SimWorld.Storage.Provider.RocksDb.Infrastructure;
using Xunit;

namespace SimWorld.Storage.Provider.RocksDb.Tests;

/// <summary>
/// Tests for <see cref="LmdbGraphStore"/> graph traversal implementation.
/// </summary>
public class LmdbGraphStoreTests
{
    private sealed record TestVertex(string Id, string Name);

    [Fact]
    public async Task CreateEdgeAsync_StoresEdge()
    {
        using var store = new InMemoryKeyValueStore();
        var vertexResolver = CreateVertexResolver();
        using var graphStore = new LmdbGraphStore(store, vertexResolver);

        await graphStore.CreateEdgeAsync("evolves_from", "species/a", "species/b");

        // Verify by getting neighbors
        var neighbors = await graphStore.GetNeighborsAsync<TestVertex>("species/a", "evolves_from", GraphDirection.Outbound).ToListAsync();
        Assert.Single(neighbors);
        Assert.Equal("species/b", neighbors[0].Id);
    }

    [Fact]
    public async Task DeleteEdgeAsync_RemovesEdge()
    {
        using var store = new InMemoryKeyValueStore();
        var vertexResolver = CreateVertexResolver();
        using var graphStore = new LmdbGraphStore(store, vertexResolver);
        await graphStore.CreateEdgeAsync("evolves_from", "species/a", "species/b");

        var deleted = await graphStore.DeleteEdgeAsync("evolves_from", "species/a", "species/b");

        Assert.True(deleted);
        var neighbors = await graphStore.GetNeighborsAsync<TestVertex>("species/a", "evolves_from", GraphDirection.Outbound).ToListAsync();
        Assert.Empty(neighbors);
    }

    [Fact]
    public async Task DeleteEdgeAsync_NonExistent_ReturnsFalse()
    {
        using var store = new InMemoryKeyValueStore();
        using var graphStore = new LmdbGraphStore(store);

        var deleted = await graphStore.DeleteEdgeAsync("evolves_from", "species/a", "species/b");

        Assert.False(deleted);
    }

    [Fact]
    public async Task GetNeighborsAsync_Outbound_ReturnsTargets()
    {
        using var store = new InMemoryKeyValueStore();
        var vertexResolver = CreateVertexResolver();
        using var graphStore = new LmdbGraphStore(store, vertexResolver);

        await graphStore.CreateEdgeAsync("evolves_from", "species/a", "species/b");
        await graphStore.CreateEdgeAsync("evolves_from", "species/a", "species/c");

        var neighbors = await graphStore.GetNeighborsAsync<TestVertex>("species/a", "evolves_from", GraphDirection.Outbound).ToListAsync();

        Assert.Equal(2, neighbors.Count);
        Assert.Contains(neighbors, v => v.Id == "species/b");
        Assert.Contains(neighbors, v => v.Id == "species/c");
    }

    [Fact]
    public async Task GetNeighborsAsync_Inbound_ReturnsSources()
    {
        using var store = new InMemoryKeyValueStore();
        var vertexResolver = CreateVertexResolver();
        using var graphStore = new LmdbGraphStore(store, vertexResolver);

        await graphStore.CreateEdgeAsync("evolves_from", "species/a", "species/c");
        await graphStore.CreateEdgeAsync("evolves_from", "species/b", "species/c");

        var neighbors = await graphStore.GetNeighborsAsync<TestVertex>("species/c", "evolves_from", GraphDirection.Inbound).ToListAsync();

        Assert.Equal(2, neighbors.Count);
        Assert.Contains(neighbors, v => v.Id == "species/a");
        Assert.Contains(neighbors, v => v.Id == "species/b");
    }

    [Fact]
    public async Task TraverseOutboundAsync_ReturnsVerticesAtDepth()
    {
        using var store = new InMemoryKeyValueStore();
        var vertexResolver = CreateVertexResolver();
        using var graphStore = new LmdbGraphStore(store, vertexResolver);

        // Create a chain: a -> b -> c -> d
        await graphStore.CreateEdgeAsync("evolves_from", "species/a", "species/b");
        await graphStore.CreateEdgeAsync("evolves_from", "species/b", "species/c");
        await graphStore.CreateEdgeAsync("evolves_from", "species/c", "species/d");

        // Traverse from a, depth 1-2 (should get b, c)
        var vertices = await graphStore.TraverseOutboundAsync<TestVertex>("species/a", "evolves_from", 1, 2).ToListAsync();

        Assert.Equal(2, vertices.Count);
        Assert.Contains(vertices, v => v.Id == "species/b");
        Assert.Contains(vertices, v => v.Id == "species/c");
    }

    [Fact]
    public async Task TraverseOutboundAsync_HandlesMaxDepth()
    {
        using var store = new InMemoryKeyValueStore();
        var vertexResolver = CreateVertexResolver();
        using var graphStore = new LmdbGraphStore(store, vertexResolver);

        // Create chain: a -> b -> c -> d
        await graphStore.CreateEdgeAsync("evolves_from", "species/a", "species/b");
        await graphStore.CreateEdgeAsync("evolves_from", "species/b", "species/c");
        await graphStore.CreateEdgeAsync("evolves_from", "species/c", "species/d");

        // Only get direct neighbors (depth 1-1)
        var vertices = await graphStore.TraverseOutboundAsync<TestVertex>("species/a", "evolves_from", 1, 1).ToListAsync();

        Assert.Single(vertices);
        Assert.Equal("species/b", vertices[0].Id);
    }

    [Fact]
    public async Task ShortestPathAsync_FindsPath()
    {
        using var store = new InMemoryKeyValueStore();
        var vertexResolver = CreateVertexResolver();
        using var graphStore = new LmdbGraphStore(store, vertexResolver);

        // Create: a -> b -> c
        await graphStore.CreateEdgeAsync("evolves_from", "species/a", "species/b");
        await graphStore.CreateEdgeAsync("evolves_from", "species/b", "species/c");

        var path = await graphStore.ShortestPathAsync<TestVertex>("species/a", "species/c", "evolves_from");

        Assert.Equal(3, path.Count);
        Assert.Equal("species/a", path[0].Id);
        Assert.Equal("species/b", path[1].Id);
        Assert.Equal("species/c", path[2].Id);
    }

    [Fact]
    public async Task ShortestPathAsync_NoPath_ReturnsEmpty()
    {
        using var store = new InMemoryKeyValueStore();
        var vertexResolver = CreateVertexResolver();
        using var graphStore = new LmdbGraphStore(store, vertexResolver);

        await graphStore.CreateEdgeAsync("evolves_from", "species/a", "species/b");
        // No path from a to c

        var path = await graphStore.ShortestPathAsync<TestVertex>("species/a", "species/c", "evolves_from");

        Assert.Empty(path);
    }

    [Fact]
    public async Task TraverseAnyAsync_TraversesBothDirections()
    {
        using var store = new InMemoryKeyValueStore();
        var vertexResolver = CreateVertexResolver();
        using var graphStore = new LmdbGraphStore(store, vertexResolver);

        // b <- a -> c
        await graphStore.CreateEdgeAsync("related", "species/a", "species/b");
        await graphStore.CreateEdgeAsync("related", "species/c", "species/a");

        var vertices = await graphStore.TraverseAnyAsync<TestVertex>("species/a", "related", 1, 1).ToListAsync();

        // Should get both b (outbound) and c (inbound)
        Assert.Equal(2, vertices.Count);
    }

    private static Func<string, Type, object?> CreateVertexResolver()
    {
        return (handle, type) =>
        {
            if (type == typeof(TestVertex))
            {
                return new TestVertex(handle, $"Name_{handle}");
            }
            return null;
        };
    }
}

internal static class AsyncEnumerableExtensions
{
    public static async Task<List<T>> ToListAsync<T>(this IAsyncEnumerable<T> source)
    {
        var list = new List<T>();
        await foreach (var item in source)
        {
            list.Add(item);
        }
        return list;
    }
}
