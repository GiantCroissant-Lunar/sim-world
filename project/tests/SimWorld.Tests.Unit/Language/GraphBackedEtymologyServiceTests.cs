using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Storage;
using SimWorld.Core.Services;
using SimWorld.Language.Abstractions.Models;
using Plate.TimeDete.Time.Primitives;
using Xunit;

namespace SimWorld.Tests.Unit.Language;

public sealed class GraphBackedEtymologyServiceTests
{
    [Fact]
    public async Task GetEtymologyChainAsync_returns_chain_from_lexeme_to_root()
    {
        // Arrange
        var root = CreateLexeme("lex_root", "lang_proto", null);
        var middle = CreateLexeme("lex_middle", "lang_classical", "lex_root");
        var leaf = CreateLexeme("lex_leaf", "lang_modern", "lex_middle");

        var documentStore = new StubDocumentStore(new[] { root, middle, leaf });
        var graphStore = new StubGraphStore();

        // Create edges: child -> parent (derived_from direction)
        await graphStore.CreateEdgeAsync("derived_from", "lexemes/lex_leaf", "lexemes/lex_middle");
        await graphStore.CreateEdgeAsync("derived_from", "lexemes/lex_middle", "lexemes/lex_root");

        var service = new GraphBackedEtymologyService(graphStore, documentStore);

        // Act
        var chain = await service.GetEtymologyChainAsync("lex_leaf");

        // Assert
        Assert.Equal(3, chain.Count);
        Assert.Equal("lex_leaf", chain[0].Id);
        Assert.Equal("lex_middle", chain[1].Id);
        Assert.Equal("lex_root", chain[2].Id);
    }

    [Fact]
    public async Task GetEtymologyChainAsync_returns_single_lexeme_when_no_parents()
    {
        // Arrange
        var root = CreateLexeme("lex_root", "lang_proto", null);

        var documentStore = new StubDocumentStore(new[] { root });
        var graphStore = new StubGraphStore();

        var service = new GraphBackedEtymologyService(graphStore, documentStore);

        // Act
        var chain = await service.GetEtymologyChainAsync("lex_root");

        // Assert
        Assert.Single(chain);
        Assert.Equal("lex_root", chain[0].Id);
    }

    [Fact]
    public async Task GetEtymologyChainAsync_returns_empty_when_lexeme_not_found()
    {
        // Arrange
        var documentStore = new StubDocumentStore(Array.Empty<Lexeme>());
        var graphStore = new StubGraphStore();

        var service = new GraphBackedEtymologyService(graphStore, documentStore);

        // Act
        var chain = await service.GetEtymologyChainAsync("nonexistent");

        // Assert
        Assert.Empty(chain);
    }

    [Fact]
    public async Task GetEtymologyChainAsync_throws_on_null_lexeme_id()
    {
        // Arrange
        var documentStore = new StubDocumentStore(Array.Empty<Lexeme>());
        var graphStore = new StubGraphStore();

        var service = new GraphBackedEtymologyService(graphStore, documentStore);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => service.GetEtymologyChainAsync(null!));
    }

    [Fact]
    public async Task FindCognatesAsync_returns_all_descendants_of_proto()
    {
        // Arrange
        var proto = CreateLexeme("lex_proto", "lang_proto", null);
        var child1 = CreateLexeme("lex_child1", "lang_a", "lex_proto");
        var child2 = CreateLexeme("lex_child2", "lang_b", "lex_proto");
        var grandchild = CreateLexeme("lex_grandchild", "lang_c", "lex_child1");

        var documentStore = new StubDocumentStore(new[] { proto, child1, child2, grandchild });
        var graphStore = new StubGraphStore();

        // Create edges: child -> parent
        await graphStore.CreateEdgeAsync("derived_from", "lexemes/lex_child1", "lexemes/lex_proto");
        await graphStore.CreateEdgeAsync("derived_from", "lexemes/lex_child2", "lexemes/lex_proto");
        await graphStore.CreateEdgeAsync("derived_from", "lexemes/lex_grandchild", "lexemes/lex_child1");

        var service = new GraphBackedEtymologyService(graphStore, documentStore);

        // Act
        var cognates = await service.FindCognatesAsync("lex_proto");

        // Assert
        Assert.Equal(3, cognates.Count);
        Assert.Contains(cognates, l => l.Id == "lex_child1");
        Assert.Contains(cognates, l => l.Id == "lex_child2");
        Assert.Contains(cognates, l => l.Id == "lex_grandchild");
    }

    [Fact]
    public async Task FindCognatesAsync_excludes_proto_from_results()
    {
        // Arrange
        var proto = CreateLexeme("lex_proto", "lang_proto", null);
        var child = CreateLexeme("lex_child", "lang_a", "lex_proto");

        var documentStore = new StubDocumentStore(new[] { proto, child });
        var graphStore = new StubGraphStore();

        await graphStore.CreateEdgeAsync("derived_from", "lexemes/lex_child", "lexemes/lex_proto");

        var service = new GraphBackedEtymologyService(graphStore, documentStore);

        // Act
        var cognates = await service.FindCognatesAsync("lex_proto");

        // Assert
        Assert.Single(cognates);
        Assert.DoesNotContain(cognates, l => l.Id == "lex_proto");
    }

    [Fact]
    public async Task FindCognatesAsync_returns_empty_when_no_descendants()
    {
        // Arrange
        var proto = CreateLexeme("lex_proto", "lang_proto", null);

        var documentStore = new StubDocumentStore(new[] { proto });
        var graphStore = new StubGraphStore();

        var service = new GraphBackedEtymologyService(graphStore, documentStore);

        // Act
        var cognates = await service.FindCognatesAsync("lex_proto");

        // Assert
        Assert.Empty(cognates);
    }

    [Fact]
    public async Task FindCognatesAsync_throws_on_null_proto_id()
    {
        // Arrange
        var documentStore = new StubDocumentStore(Array.Empty<Lexeme>());
        var graphStore = new StubGraphStore();

        var service = new GraphBackedEtymologyService(graphStore, documentStore);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => service.FindCognatesAsync(null!));
    }

    private static Lexeme CreateLexeme(string id, string languageId, string? etymologyId)
    {
        return new Lexeme
        {
            Id = id,
            LanguageId = languageId,
            Gloss = "test",
            SemanticField = SemanticField.Water,
            PartOfSpeech = PartOfSpeech.Noun,
            AbstractPhonology = "test",
            EtymologyId = etymologyId,
            CompoundComponents = null,
            CreatedTick = CanonicalTick.FromLong(0),
            DerivationHistory = Array.Empty<string>(),
            OrthFormIds = Array.Empty<string>(),
            GlyphIds = Array.Empty<string>()
        };
    }

    /// <summary>
    /// Stub document store that stores lexemes by ID.
    /// </summary>
    private sealed class StubDocumentStore : IDocumentStore
    {
        private readonly Dictionary<string, Lexeme> _lexemes;

        public StubDocumentStore(IEnumerable<Lexeme> lexemes)
        {
            _lexemes = lexemes.ToDictionary(l => l.Id, StringComparer.Ordinal);
        }

        public Task<T?> GetAsync<T>(string collection, string id, CancellationToken ct = default) where T : class
        {
            if (collection == "lexemes" && _lexemes.TryGetValue(id, out var lexeme) && lexeme is T typed)
            {
                return Task.FromResult<T?>(typed);
            }
            return Task.FromResult<T?>(null);
        }

        public IAsyncEnumerable<T> QueryAsync<T>(string collection, System.Linq.Expressions.Expression<Func<T, bool>>? predicate = null, QueryOptions? options = null, CancellationToken ct = default) where T : class
            => throw new NotImplementedException();

        public IAsyncEnumerable<T> QueryAsync<T>(string collection, ISpecification<T> specification, QueryOptions? options = null, CancellationToken ct = default) where T : class
            => throw new NotImplementedException();

        public Task UpsertAsync<T>(string collection, string id, T document, CancellationToken ct = default) where T : class
            => throw new NotImplementedException();

        public Task<bool> DeleteAsync(string collection, string id, CancellationToken ct = default)
            => throw new NotImplementedException();

        public Task<int> CountAsync<T>(string collection, System.Linq.Expressions.Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default) where T : class
            => throw new NotImplementedException();

        public Task<int> CountAsync<T>(string collection, ISpecification<T> specification, CancellationToken ct = default) where T : class
            => throw new NotImplementedException();

        public Task<bool> ExistsAsync(string collection, string id, CancellationToken ct = default)
            => throw new NotImplementedException();

        public Task BulkInsertAsync<T>(string collection, IEnumerable<KeyValuePair<string, T>> documents, CancellationToken ct = default) where T : class
            => throw new NotImplementedException();
    }

    /// <summary>
    /// Stub graph store for testing etymology service.
    /// </summary>
    private sealed class StubGraphStore : IGraphStore
    {
        private sealed class EdgeIndex
        {
            public Dictionary<string, HashSet<string>> Outbound { get; } = new(StringComparer.Ordinal);
            public Dictionary<string, HashSet<string>> Inbound { get; } = new(StringComparer.Ordinal);
        }

        private readonly Dictionary<string, EdgeIndex> _edgeCollections = new(StringComparer.Ordinal);
        private readonly StubDocumentStore? _docStore;

        public StubGraphStore(StubDocumentStore? docStore = null)
        {
            _docStore = docStore;
        }

        public async IAsyncEnumerable<T> TraverseOutboundAsync<T>(
            string startVertex,
            string edgeCollection,
            int minDepth,
            int maxDepth,
            [EnumeratorCancellation] CancellationToken ct = default) where T : class
        {
            await foreach (var v in TraverseAsync<T>(startVertex, edgeCollection, minDepth, maxDepth, GraphDirection.Outbound, ct))
            {
                yield return v;
            }
        }

        public async IAsyncEnumerable<T> TraverseInboundAsync<T>(
            string startVertex,
            string edgeCollection,
            int minDepth,
            int maxDepth,
            [EnumeratorCancellation] CancellationToken ct = default) where T : class
        {
            await foreach (var v in TraverseAsync<T>(startVertex, edgeCollection, minDepth, maxDepth, GraphDirection.Inbound, ct))
            {
                yield return v;
            }
        }

        public IAsyncEnumerable<T> TraverseAnyAsync<T>(
            string startVertex,
            string edgeCollection,
            int minDepth,
            int maxDepth,
            CancellationToken ct = default) where T : class
            => TraverseAsync<T>(startVertex, edgeCollection, minDepth, maxDepth, GraphDirection.Any, ct);

        public Task<IReadOnlyList<T>> ShortestPathAsync<T>(
            string fromVertex,
            string toVertex,
            string edgeCollection,
            GraphDirection direction = GraphDirection.Outbound,
            CancellationToken ct = default) where T : class
            => throw new NotImplementedException();

        public IAsyncEnumerable<T> GetNeighborsAsync<T>(
            string vertex,
            string edgeCollection,
            GraphDirection direction = GraphDirection.Any,
            CancellationToken ct = default) where T : class
            => TraverseAsync<T>(vertex, edgeCollection, 1, 1, direction, ct);

        public Task CreateEdgeAsync(
            string edgeCollection,
            string fromVertex,
            string toVertex,
            object? edgeData = null,
            CancellationToken ct = default)
        {
            var index = GetOrCreateIndex(edgeCollection);

            if (!index.Outbound.TryGetValue(fromVertex, out var outSet))
            {
                outSet = new HashSet<string>(StringComparer.Ordinal);
                index.Outbound[fromVertex] = outSet;
            }
            outSet.Add(toVertex);

            if (!index.Inbound.TryGetValue(toVertex, out var inSet))
            {
                inSet = new HashSet<string>(StringComparer.Ordinal);
                index.Inbound[toVertex] = inSet;
            }
            inSet.Add(fromVertex);

            return Task.CompletedTask;
        }

        public Task<bool> DeleteEdgeAsync(
            string edgeCollection,
            string fromVertex,
            string toVertex,
            CancellationToken ct = default)
            => throw new NotImplementedException();

        private async IAsyncEnumerable<T> TraverseAsync<T>(
            string startVertex,
            string edgeCollection,
            int minDepth,
            int maxDepth,
            GraphDirection direction,
            [EnumeratorCancellation] CancellationToken ct) where T : class
        {
            var index = GetOrCreateIndex(edgeCollection);
            var visited = new HashSet<string>(StringComparer.Ordinal);
            var queue = new Queue<(string vertex, int depth)>();

            queue.Enqueue((startVertex, 0));
            visited.Add(startVertex);

            while (queue.Count > 0)
            {
                ct.ThrowIfCancellationRequested();
                var (current, depth) = queue.Dequeue();

                if (depth >= minDepth && depth <= maxDepth && depth > 0)
                {
                    var resolved = await ResolveVertexAsync<T>(current, ct);
                    if (resolved != null)
                    {
                        yield return resolved;
                    }
                }

                if (depth < maxDepth)
                {
                    foreach (var neighbor in GetNeighbors(index, current, direction))
                    {
                        if (visited.Add(neighbor))
                        {
                            queue.Enqueue((neighbor, depth + 1));
                        }
                    }
                }
            }
        }

        private IEnumerable<string> GetNeighbors(EdgeIndex index, string vertex, GraphDirection direction)
        {
            if (direction == GraphDirection.Outbound || direction == GraphDirection.Any)
            {
                if (index.Outbound.TryGetValue(vertex, out var outSet))
                {
                    foreach (var v in outSet) yield return v;
                }
            }

            if (direction == GraphDirection.Inbound || direction == GraphDirection.Any)
            {
                if (index.Inbound.TryGetValue(vertex, out var inSet))
                {
                    foreach (var v in inSet) yield return v;
                }
            }
        }

        private async Task<T?> ResolveVertexAsync<T>(string vertexId, CancellationToken ct) where T : class
        {
            // Parse "collection/id" format
            var slashIndex = vertexId.IndexOf('/');
            if (slashIndex <= 0) return null;

            var collection = vertexId[..slashIndex];
            var id = vertexId[(slashIndex + 1)..];

            if (_docStore != null)
            {
                return await _docStore.GetAsync<T>(collection, id, ct);
            }

            // Return a placeholder Lexeme if no document store is provided
            if (typeof(T) == typeof(Lexeme))
            {
                var lexeme = new Lexeme
                {
                    Id = id,
                    LanguageId = "test",
                    Gloss = "test",
                    SemanticField = SemanticField.Water,
                    PartOfSpeech = PartOfSpeech.Noun,
                    AbstractPhonology = "test",
                    EtymologyId = null,
                    CompoundComponents = null,
                    CreatedTick = CanonicalTick.FromLong(0),
                    DerivationHistory = Array.Empty<string>(),
                    OrthFormIds = Array.Empty<string>(),
                    GlyphIds = Array.Empty<string>()
                };
                return lexeme as T;
            }

            return null;
        }

        private EdgeIndex GetOrCreateIndex(string edgeCollection)
        {
            if (!_edgeCollections.TryGetValue(edgeCollection, out var index))
            {
                index = new EdgeIndex();
                _edgeCollections[edgeCollection] = index;
            }
            return index;
        }
    }
}
