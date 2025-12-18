using SimWorld.Abstractions.Storage;
using Xunit;

namespace SimWorld.Storage.Provider.RocksDb.Contracts;

/// <summary>
/// Contract tests for IGraphStore implementations.
/// These tests verify RFC-026 §9.8 behavioral parity across providers.
/// Run against: InMemory, LMDB/RocksDB, ArangoDB (when available).
/// </summary>
public abstract class GraphStoreContractTests : IAsyncLifetime
{
    protected IGraphStore GraphStore { get; private set; } = null!;

    /// <summary>
    /// Creates the graph store implementation to test.
    /// </summary>
    protected abstract IGraphStore CreateGraphStore();

    /// <summary>
    /// Creates a vertex resolver for materializing test vertices.
    /// </summary>
    protected virtual Func<string, Type, object?>? CreateVertexResolver() => (handle, type) =>
    {
        if (type == typeof(TestVertex))
        {
            return new TestVertex(handle, $"Name_{handle}");
        }
        return null;
    };

    /// <summary>
    /// Disposes the graph store after tests.
    /// </summary>
    protected virtual ValueTask DisposeGraphStoreAsync()
    {
        if (GraphStore is IDisposable disposable)
        {
            disposable.Dispose();
        }
        return ValueTask.CompletedTask;
    }

    public Task InitializeAsync()
    {
        GraphStore = CreateGraphStore();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await DisposeGraphStoreAsync();
    }

    // Test vertex type
    public sealed record TestVertex(string Id, string Name);

    #region Edge Creation and Deletion

    [Fact]
    public async Task CreateEdgeAsync_StoresEdge_CanBeRetrievedViaNeighbors()
    {
        await GraphStore.CreateEdgeAsync("evolves_from", "species/a", "species/b");

        var neighbors = await GraphStore.GetNeighborsAsync<TestVertex>(
            "species/a", "evolves_from", GraphDirection.Outbound).ToListAsync();

        Assert.Single(neighbors);
        Assert.Equal("species/b", neighbors[0].Id);
    }

    [Fact]
    public async Task CreateEdgeAsync_MultipleEdges_AllRetrievable()
    {
        await GraphStore.CreateEdgeAsync("evolves_from", "species/a", "species/b");
        await GraphStore.CreateEdgeAsync("evolves_from", "species/a", "species/c");
        await GraphStore.CreateEdgeAsync("evolves_from", "species/a", "species/d");

        var neighbors = await GraphStore.GetNeighborsAsync<TestVertex>(
            "species/a", "evolves_from", GraphDirection.Outbound).ToListAsync();

        Assert.Equal(3, neighbors.Count);
    }

    [Fact]
    public async Task DeleteEdgeAsync_ExistingEdge_RemovesItAndReturnsTrue()
    {
        await GraphStore.CreateEdgeAsync("evolves_from", "species/a", "species/b");

        var deleted = await GraphStore.DeleteEdgeAsync("evolves_from", "species/a", "species/b");

        Assert.True(deleted);
        var neighbors = await GraphStore.GetNeighborsAsync<TestVertex>(
            "species/a", "evolves_from", GraphDirection.Outbound).ToListAsync();
        Assert.Empty(neighbors);
    }

    [Fact]
    public async Task DeleteEdgeAsync_NonExistentEdge_ReturnsFalse()
    {
        var deleted = await GraphStore.DeleteEdgeAsync("evolves_from", "species/a", "species/b");

        Assert.False(deleted);
    }

    #endregion

    #region Neighbor Queries

    [Fact]
    public async Task GetNeighborsAsync_Outbound_ReturnsTargetVertices()
    {
        await GraphStore.CreateEdgeAsync("borders", "region/a", "region/b");
        await GraphStore.CreateEdgeAsync("borders", "region/a", "region/c");

        var neighbors = await GraphStore.GetNeighborsAsync<TestVertex>(
            "region/a", "borders", GraphDirection.Outbound).ToListAsync();

        Assert.Equal(2, neighbors.Count);
        Assert.Contains(neighbors, v => v.Id == "region/b");
        Assert.Contains(neighbors, v => v.Id == "region/c");
    }

    [Fact]
    public async Task GetNeighborsAsync_Inbound_ReturnsSourceVertices()
    {
        await GraphStore.CreateEdgeAsync("borders", "region/a", "region/c");
        await GraphStore.CreateEdgeAsync("borders", "region/b", "region/c");

        var neighbors = await GraphStore.GetNeighborsAsync<TestVertex>(
            "region/c", "borders", GraphDirection.Inbound).ToListAsync();

        Assert.Equal(2, neighbors.Count);
        Assert.Contains(neighbors, v => v.Id == "region/a");
        Assert.Contains(neighbors, v => v.Id == "region/b");
    }

    [Fact]
    public async Task GetNeighborsAsync_Any_ReturnsBothDirections()
    {
        // Setup: a -> b, c -> a
        await GraphStore.CreateEdgeAsync("related", "node/a", "node/b");
        await GraphStore.CreateEdgeAsync("related", "node/c", "node/a");

        var neighbors = await GraphStore.GetNeighborsAsync<TestVertex>(
            "node/a", "related", GraphDirection.Any).ToListAsync();

        Assert.Equal(2, neighbors.Count);
        Assert.Contains(neighbors, v => v.Id == "node/b"); // outbound
        Assert.Contains(neighbors, v => v.Id == "node/c"); // inbound
    }

    [Fact]
    public async Task GetNeighborsAsync_NoEdges_ReturnsEmpty()
    {
        var neighbors = await GraphStore.GetNeighborsAsync<TestVertex>(
            "orphan/node", "any_collection", GraphDirection.Any).ToListAsync();

        Assert.Empty(neighbors);
    }

    #endregion

    #region Traversal (BFS)

    [Fact]
    public async Task TraverseOutboundAsync_Chain_ReturnsVerticesInDepthOrder()
    {
        // Chain: a -> b -> c -> d
        await GraphStore.CreateEdgeAsync("next", "node/a", "node/b");
        await GraphStore.CreateEdgeAsync("next", "node/b", "node/c");
        await GraphStore.CreateEdgeAsync("next", "node/c", "node/d");

        // Depth 1-3: should get b, c, d
        var vertices = await GraphStore.TraverseOutboundAsync<TestVertex>(
            "node/a", "next", 1, 3).ToListAsync();

        Assert.Equal(3, vertices.Count);
        Assert.Contains(vertices, v => v.Id == "node/b");
        Assert.Contains(vertices, v => v.Id == "node/c");
        Assert.Contains(vertices, v => v.Id == "node/d");
    }

    [Fact]
    public async Task TraverseOutboundAsync_MinDepth_SkipsCloserVertices()
    {
        // Chain: a -> b -> c -> d
        await GraphStore.CreateEdgeAsync("next", "node/a", "node/b");
        await GraphStore.CreateEdgeAsync("next", "node/b", "node/c");
        await GraphStore.CreateEdgeAsync("next", "node/c", "node/d");

        // Depth 2-3: should get c, d (skip b at depth 1)
        var vertices = await GraphStore.TraverseOutboundAsync<TestVertex>(
            "node/a", "next", 2, 3).ToListAsync();

        Assert.Equal(2, vertices.Count);
        Assert.DoesNotContain(vertices, v => v.Id == "node/b");
        Assert.Contains(vertices, v => v.Id == "node/c");
        Assert.Contains(vertices, v => v.Id == "node/d");
    }

    [Fact]
    public async Task TraverseOutboundAsync_MaxDepth_StopsAtLimit()
    {
        // Chain: a -> b -> c -> d
        await GraphStore.CreateEdgeAsync("next", "node/a", "node/b");
        await GraphStore.CreateEdgeAsync("next", "node/b", "node/c");
        await GraphStore.CreateEdgeAsync("next", "node/c", "node/d");

        // Depth 1-1: should get only b
        var vertices = await GraphStore.TraverseOutboundAsync<TestVertex>(
            "node/a", "next", 1, 1).ToListAsync();

        Assert.Single(vertices);
        Assert.Equal("node/b", vertices[0].Id);
    }

    [Fact]
    public async Task TraverseOutboundAsync_Cycle_DoesNotLoopInfinitely()
    {
        // Cycle: a -> b -> c -> a
        await GraphStore.CreateEdgeAsync("next", "node/a", "node/b");
        await GraphStore.CreateEdgeAsync("next", "node/b", "node/c");
        await GraphStore.CreateEdgeAsync("next", "node/c", "node/a");

        // Should complete without hanging
        var vertices = await GraphStore.TraverseOutboundAsync<TestVertex>(
            "node/a", "next", 1, 10).ToListAsync();

        // Should visit b and c (a is start, not revisited)
        Assert.Equal(2, vertices.Count);
    }

    [Fact]
    public async Task TraverseInboundAsync_ReturnsAncestors()
    {
        // Tree: root <- child1 <- grandchild
        await GraphStore.CreateEdgeAsync("parent", "child1", "root");
        await GraphStore.CreateEdgeAsync("parent", "grandchild", "child1");

        var ancestors = await GraphStore.TraverseInboundAsync<TestVertex>(
            "root", "parent", 1, 2).ToListAsync();

        Assert.Equal(2, ancestors.Count);
        Assert.Contains(ancestors, v => v.Id == "child1");
        Assert.Contains(ancestors, v => v.Id == "grandchild");
    }

    #endregion

    #region Shortest Path

    [Fact]
    public async Task ShortestPathAsync_DirectPath_ReturnsCorrectSequence()
    {
        // a -> b -> c
        await GraphStore.CreateEdgeAsync("connects", "node/a", "node/b");
        await GraphStore.CreateEdgeAsync("connects", "node/b", "node/c");

        var path = await GraphStore.ShortestPathAsync<TestVertex>(
            "node/a", "node/c", "connects");

        Assert.Equal(3, path.Count);
        Assert.Equal("node/a", path[0].Id);
        Assert.Equal("node/b", path[1].Id);
        Assert.Equal("node/c", path[2].Id);
    }

    [Fact]
    public async Task ShortestPathAsync_NoPath_ReturnsEmpty()
    {
        await GraphStore.CreateEdgeAsync("connects", "node/a", "node/b");
        // No path from a to c

        var path = await GraphStore.ShortestPathAsync<TestVertex>(
            "node/a", "node/c", "connects");

        Assert.Empty(path);
    }

    [Fact]
    public async Task ShortestPathAsync_SameVertex_ReturnsSingleVertex()
    {
        // Edge exists but we're looking for path to self
        await GraphStore.CreateEdgeAsync("connects", "node/a", "node/b");

        var path = await GraphStore.ShortestPathAsync<TestVertex>(
            "node/a", "node/a", "connects");

        Assert.Single(path);
        Assert.Equal("node/a", path[0].Id);
    }

    [Fact]
    public async Task ShortestPathAsync_MultiplePaths_ReturnsAShortest()
    {
        // Direct path: a -> c (length 2)
        // Indirect path: a -> b -> c (length 3)
        await GraphStore.CreateEdgeAsync("connects", "node/a", "node/c");
        await GraphStore.CreateEdgeAsync("connects", "node/a", "node/b");
        await GraphStore.CreateEdgeAsync("connects", "node/b", "node/c");

        var path = await GraphStore.ShortestPathAsync<TestVertex>(
            "node/a", "node/c", "connects");

        // Should return the direct path (shorter)
        Assert.Equal(2, path.Count);
        Assert.Equal("node/a", path[0].Id);
        Assert.Equal("node/c", path[1].Id);
    }

    #endregion

    #region Edge Collection Isolation

    [Fact]
    public async Task Edges_DifferentCollections_AreIsolated()
    {
        await GraphStore.CreateEdgeAsync("evolves_from", "species/a", "species/b");
        await GraphStore.CreateEdgeAsync("borders", "species/a", "region/x");

        var evolutionNeighbors = await GraphStore.GetNeighborsAsync<TestVertex>(
            "species/a", "evolves_from", GraphDirection.Outbound).ToListAsync();
        var borderNeighbors = await GraphStore.GetNeighborsAsync<TestVertex>(
            "species/a", "borders", GraphDirection.Outbound).ToListAsync();

        Assert.Single(evolutionNeighbors);
        Assert.Equal("species/b", evolutionNeighbors[0].Id);

        Assert.Single(borderNeighbors);
        Assert.Equal("region/x", borderNeighbors[0].Id);
    }

    #endregion
}

/// <summary>
/// Extension method for converting async enumerables to lists.
/// </summary>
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
