using System.Collections.Generic;
using System.Threading.Tasks;
using SimWorld.Infrastructure.Materialization.Snapshots;
using Xunit;

namespace SimWorld.Tests.Unit.Materialization.Snapshots;

public sealed class CollectionHasherTests
{
    private sealed class TestDocument
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Value { get; set; }
    }

    private static IAsyncEnumerable<TestDocument> ToAsync(IEnumerable<TestDocument> docs)
        => GetAsync(docs);

    private static async IAsyncEnumerable<TestDocument> GetAsync(IEnumerable<TestDocument> docs)
    {
        foreach (var doc in docs)
        {
            yield return doc;
            await Task.Yield();
        }
    }

    [Fact]
    public async Task ComputeHashAsync_IsDeterministic_ForSameInput()
    {
        var docs = new List<TestDocument>
        {
            new() { Id = "a", Name = "Alpha", Value = 1 },
            new() { Id = "b", Name = "Beta", Value = 2 }
        };

        var hasher = new CollectionHasher();

        var h1 = await hasher.ComputeHashAsync(ToAsync(docs));
        var h2 = await hasher.ComputeHashAsync(ToAsync(docs));

        Assert.Equal(h1, h2);
    }

    [Fact]
    public async Task ComputeHashAsync_IsOrderIndependent_WhenIdsStable()
    {
        var docs1 = new List<TestDocument>
        {
            new() { Id = "a", Name = "Alpha", Value = 1 },
            new() { Id = "b", Name = "Beta", Value = 2 }
        };

        var docs2 = new List<TestDocument>
        {
            new() { Id = "b", Name = "Beta", Value = 2 },
            new() { Id = "a", Name = "Alpha", Value = 1 }
        };

        var hasher = new CollectionHasher();

        var h1 = await hasher.ComputeHashAsync(ToAsync(docs1));
        var h2 = await hasher.ComputeHashAsync(ToAsync(docs2));

        Assert.Equal(h1, h2);
    }

    [Fact]
    public async Task ComputeHashAsync_ProducesDifferentHashes_WhenDocumentsDiffer()
    {
        var docs1 = new List<TestDocument>
        {
            new() { Id = "a", Name = "Alpha", Value = 1 }
        };

        var docs2 = new List<TestDocument>
        {
            new() { Id = "a", Name = "Alpha", Value = 2 }
        };

        var hasher = new CollectionHasher();

        var h1 = await hasher.ComputeHashAsync(ToAsync(docs1));
        var h2 = await hasher.ComputeHashAsync(ToAsync(docs2));

        Assert.NotEqual(h1, h2);
    }

    [Fact]
    public async Task ComputeHashAsync_EmptyCollection_HasStableHash()
    {
        var hasher = new CollectionHasher();
        var h1 = await hasher.ComputeHashAsync(ToAsync(new List<TestDocument>()));
        var h2 = await hasher.ComputeHashAsync(ToAsync(new List<TestDocument>()));

        Assert.Equal(h1, h2);
    }
}
