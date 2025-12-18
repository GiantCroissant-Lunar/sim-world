using SimWorld.Storage.InMemory;
using Xunit;

namespace SimWorld.Tests.Unit.Storage;

public sealed class InMemoryGraphStoreTests
{
    private sealed record TestVertex
    {
        public required string Id { get; init; }
        public required string Name { get; init; }
    }

    [Fact]
    public async Task TraverseOutboundAsync_ReturnsVerticesWithinDepth()
    {
        var documents = new InMemoryDocumentStore();
        await documents.UpsertAsync("v", "a", new TestVertex { Id = "a", Name = "A" });
        await documents.UpsertAsync("v", "b", new TestVertex { Id = "b", Name = "B" });
        await documents.UpsertAsync("v", "c", new TestVertex { Id = "c", Name = "C" });
        await documents.UpsertAsync("v", "d", new TestVertex { Id = "d", Name = "D" });

        var graph = new InMemoryGraphStore(documents);
        await graph.CreateEdgeAsync("e", "v/a", "v/b");
        await graph.CreateEdgeAsync("e", "v/b", "v/c");
        await graph.CreateEdgeAsync("e", "v/b", "v/d");

        var results = new List<TestVertex>();
        await foreach (var vertex in graph.TraverseOutboundAsync<TestVertex>("v/a", "e", minDepth: 1, maxDepth: 2))
        {
            results.Add(vertex);
        }

        Assert.Equal(3, results.Count);
        Assert.Contains(results, v => v.Id == "b");
        Assert.Contains(results, v => v.Id == "c");
        Assert.Contains(results, v => v.Id == "d");
    }

    [Fact]
    public async Task TraverseOutboundAsync_RespectsMinDepth()
    {
        var documents = new InMemoryDocumentStore();
        await documents.UpsertAsync("v", "a", new TestVertex { Id = "a", Name = "A" });
        await documents.UpsertAsync("v", "b", new TestVertex { Id = "b", Name = "B" });
        await documents.UpsertAsync("v", "c", new TestVertex { Id = "c", Name = "C" });

        var graph = new InMemoryGraphStore(documents);
        await graph.CreateEdgeAsync("e", "v/a", "v/b");
        await graph.CreateEdgeAsync("e", "v/b", "v/c");

        var results = new List<TestVertex>();
        await foreach (var vertex in graph.TraverseOutboundAsync<TestVertex>("v/a", "e", minDepth: 2, maxDepth: 2))
        {
            results.Add(vertex);
        }

        Assert.Single(results);
        Assert.Equal("c", results[0].Id);
    }

    [Fact]
    public async Task GetNeighborsAsync_ReturnsBothDirectionsWhenAny()
    {
        var documents = new InMemoryDocumentStore();
        await documents.UpsertAsync("v", "a", new TestVertex { Id = "a", Name = "A" });
        await documents.UpsertAsync("v", "b", new TestVertex { Id = "b", Name = "B" });
        await documents.UpsertAsync("v", "c", new TestVertex { Id = "c", Name = "C" });

        var graph = new InMemoryGraphStore(documents);
        await graph.CreateEdgeAsync("e", "v/a", "v/b");
        await graph.CreateEdgeAsync("e", "v/c", "v/a");

        var results = new List<TestVertex>();
        await foreach (var vertex in graph.GetNeighborsAsync<TestVertex>("v/a", "e"))
        {
            results.Add(vertex);
        }

        Assert.Equal(2, results.Count);
        Assert.Contains(results, v => v.Id == "b");
        Assert.Contains(results, v => v.Id == "c");
    }

    [Fact]
    public async Task ShortestPathAsync_ReturnsPathInOrder()
    {
        var documents = new InMemoryDocumentStore();
        await documents.UpsertAsync("v", "a", new TestVertex { Id = "a", Name = "A" });
        await documents.UpsertAsync("v", "b", new TestVertex { Id = "b", Name = "B" });
        await documents.UpsertAsync("v", "c", new TestVertex { Id = "c", Name = "C" });

        var graph = new InMemoryGraphStore(documents);
        await graph.CreateEdgeAsync("e", "v/a", "v/b");
        await graph.CreateEdgeAsync("e", "v/b", "v/c");

        var path = await graph.ShortestPathAsync<TestVertex>("v/a", "v/c", "e");

        Assert.Equal(3, path.Count);
        Assert.Equal("a", path[0].Id);
        Assert.Equal("b", path[1].Id);
        Assert.Equal("c", path[2].Id);
    }

    [Fact]
    public async Task DeleteEdgeAsync_RemovesEdge()
    {
        var documents = new InMemoryDocumentStore();
        await documents.UpsertAsync("v", "a", new TestVertex { Id = "a", Name = "A" });
        await documents.UpsertAsync("v", "b", new TestVertex { Id = "b", Name = "B" });

        var graph = new InMemoryGraphStore(documents);
        await graph.CreateEdgeAsync("e", "v/a", "v/b");

        var deleted = await graph.DeleteEdgeAsync("e", "v/a", "v/b");
        Assert.True(deleted);

        var deletedAgain = await graph.DeleteEdgeAsync("e", "v/a", "v/b");
        Assert.False(deletedAgain);
    }
}
