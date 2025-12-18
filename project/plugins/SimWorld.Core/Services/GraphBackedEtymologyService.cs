using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Storage;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;

namespace SimWorld.Core.Services;

/// <summary>
/// Provider-agnostic implementation of <see cref="IEtymologyService"/> using
/// <see cref="IGraphStore"/> for edge traversal and <see cref="IDocumentStore"/>
/// for lexeme document lookups.
/// </summary>
/// <remarks>
/// This implementation uses the "derived_from" edge collection where edges point
/// from child lexeme to parent lexeme (following the EtymologyId relationship).
/// Vertex IDs use the format "lexemes/{id}".
/// </remarks>
public sealed class GraphBackedEtymologyService : IEtymologyService
{
    private const string LexemeCollection = "lexemes";
    private const string DerivedFromEdge = "derived_from";

    private readonly IGraphStore _graphStore;
    private readonly IDocumentStore _documentStore;

    public GraphBackedEtymologyService(IGraphStore graphStore, IDocumentStore documentStore)
    {
        _graphStore = graphStore ?? throw new ArgumentNullException(nameof(graphStore));
        _documentStore = documentStore ?? throw new ArgumentNullException(nameof(documentStore));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Lexeme>> GetEtymologyChainAsync(
        string lexemeId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(lexemeId))
        {
            throw new ArgumentException("Lexeme ID cannot be null or whitespace.", nameof(lexemeId));
        }

        var result = new List<Lexeme>();
        var visited = new HashSet<string>(StringComparer.Ordinal);

        // Start with the requested lexeme
        var startLexeme = await _documentStore.GetAsync<Lexeme>(LexemeCollection, lexemeId, cancellationToken)
            .ConfigureAwait(false);

        if (startLexeme is null)
        {
            return result;
        }

        result.Add(startLexeme);
        visited.Add(lexemeId);

        // Walk OUTBOUND through derived_from edges (child -> parent)
        // This follows the etymology chain backward to the root
        var vertexId = FormatVertexId(lexemeId);

        await foreach (var ancestor in _graphStore.TraverseOutboundAsync<Lexeme>(
            vertexId,
            DerivedFromEdge,
            minDepth: 1,
            maxDepth: 100, // Reasonable max depth for etymology chains
            cancellationToken).ConfigureAwait(false))
        {
            if (visited.Add(ancestor.Id))
            {
                result.Add(ancestor);
            }
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Lexeme>> FindCognatesAsync(
        string protoLexemeId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(protoLexemeId))
        {
            throw new ArgumentException("Proto lexeme ID cannot be null or whitespace.", nameof(protoLexemeId));
        }

        var result = new List<Lexeme>();
        var visited = new HashSet<string>(StringComparer.Ordinal)
        {
            protoLexemeId // Exclude the proto-lexeme itself from results
        };

        // Walk INBOUND through derived_from edges (parent <- child)
        // This finds all descendants (cognates) of the proto-lexeme
        var vertexId = FormatVertexId(protoLexemeId);

        await foreach (var descendant in _graphStore.TraverseInboundAsync<Lexeme>(
            vertexId,
            DerivedFromEdge,
            minDepth: 1,
            maxDepth: 100, // Reasonable max depth for cognate trees
            cancellationToken).ConfigureAwait(false))
        {
            if (visited.Add(descendant.Id))
            {
                result.Add(descendant);
            }
        }

        return result;
    }

    private static string FormatVertexId(string lexemeId)
    {
        // Check if already in collection/id format
        if (lexemeId.Contains('/'))
        {
            return lexemeId;
        }

        return $"{LexemeCollection}/{lexemeId}";
    }
}
