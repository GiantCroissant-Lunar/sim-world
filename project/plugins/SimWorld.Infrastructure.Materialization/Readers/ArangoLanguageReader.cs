using System.Runtime.CompilerServices;
using SimWorld.Abstractions.Readers;
using SimWorld.Abstractions.Storage;
using SimWorld.Abstractions.Language.Models;
using LanguageModel = SimWorld.Abstractions.Language.Models.Language;

namespace SimWorld.Infrastructure.Materialization.Readers;

/// <summary>
/// ArangoDB-backed implementation of ILanguageReader.
/// </summary>
public sealed class ArangoLanguageReader : ILanguageReader
{
    private readonly IDocumentStore _documentStore;
    private readonly IGraphStore _graphStore;
    private readonly string _worldId;

    private const string LanguageCollection = "languages";
    private const string LexemeCollection = "lexemes";
    private const string DerivedFromEdge = "derived_from";
    private const string EvolvesFromEdge = "evolves_from";

    /// <summary>
    /// Creates a new ArangoLanguageReader.
    /// </summary>
    public ArangoLanguageReader(
        IDocumentStore documentStore,
        IGraphStore graphStore,
        string worldId)
    {
        _documentStore = documentStore ?? throw new ArgumentNullException(nameof(documentStore));
        _graphStore = graphStore ?? throw new ArgumentNullException(nameof(graphStore));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
    }

    /// <inheritdoc />
    public async Task<LanguageModel?> GetByIdAsync(string languageId, CancellationToken ct = default)
    {
        return await _documentStore.GetAsync<LanguageModel>(LanguageCollection, languageId, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<LanguageModel> GetLivingLanguagesAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        var filter = "doc.Status == 'Living' OR doc.Status == 'Endangered'";
        await foreach (var language in _documentStore.QueryAsync<LanguageModel>(LanguageCollection, filter, ct).ConfigureAwait(false))
        {
            yield return language;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<LanguageModel> GetExtinctLanguagesAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        var filter = "doc.Status == 'Extinct'";
        await foreach (var language in _documentStore.QueryAsync<LanguageModel>(LanguageCollection, filter, ct).ConfigureAwait(false))
        {
            yield return language;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<LanguageModel> GetDescendantsAsync(
        string protoLanguageId,
        int maxDepth = 10,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var language in _graphStore.TraverseOutboundAsync<LanguageModel>(
            $"{LanguageCollection}/{protoLanguageId}",
            EvolvesFromEdge,
            1,
            maxDepth,
            ct).ConfigureAwait(false))
        {
            yield return language;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<LanguageModel> GetAncestryAsync(
        string languageId,
        int maxDepth = 10,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var language in _graphStore.TraverseInboundAsync<LanguageModel>(
            $"{LanguageCollection}/{languageId}",
            EvolvesFromEdge,
            1,
            maxDepth,
            ct).ConfigureAwait(false))
        {
            yield return language;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<LanguageModel> GetByFamilyAsync(string familyId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        var filter = $"doc.Family == '{familyId}'";
        await foreach (var language in _documentStore.QueryAsync<LanguageModel>(LanguageCollection, filter, ct).ConfigureAwait(false))
        {
            yield return language;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<LanguageModel> GetByRegionAsync(string regionId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        // Languages are linked to regions via cultures, so this may require a join
        // For now, filter on a RegionIds field if present
        var filter = $"'{regionId}' IN doc.RegionIds";
        await foreach (var language in _documentStore.QueryAsync<LanguageModel>(LanguageCollection, filter, ct).ConfigureAwait(false))
        {
            yield return language;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<Lexeme> GetLexemesAsync(string languageId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        var filter = $"doc.LanguageId == '{languageId}'";
        await foreach (var lexeme in _documentStore.QueryAsync<Lexeme>(LexemeCollection, filter, ct).ConfigureAwait(false))
        {
            yield return lexeme;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<Lexeme> GetEtymologyAsync(
        string lexemeId,
        int maxDepth = 20,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var lexeme in _graphStore.TraverseOutboundAsync<Lexeme>(
            $"{LexemeCollection}/{lexemeId}",
            DerivedFromEdge,
            1,
            maxDepth,
            ct).ConfigureAwait(false))
        {
            yield return lexeme;
        }
    }

    /// <inheritdoc />
    public async Task<int> CountAsync(bool? livingOnly = null, CancellationToken ct = default)
    {
        string? filter = null;
        if (livingOnly == true)
        {
            filter = "doc.Status == 'Living' OR doc.Status == 'Endangered'";
        }
        else if (livingOnly == false)
        {
            filter = "doc.Status == 'Extinct'";
        }

        return await _documentStore.CountAsync(LanguageCollection, filter, ct).ConfigureAwait(false);
    }
}
