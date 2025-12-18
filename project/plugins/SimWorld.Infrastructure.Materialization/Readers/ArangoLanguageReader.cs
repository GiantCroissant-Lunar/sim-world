using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using SimWorld.Abstractions.Readers;
using SimWorld.Abstractions.Storage;
using CultureModel = SimWorld.Culture.Abstractions.Culture;
using SimWorld.Language.Abstractions.Models;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;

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
    private const string CultureCollection = "cultures";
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
        await foreach (var language in _documentStore.QueryAsync<LanguageModel>(
            LanguageCollection,
            predicate: l => l.Status == LanguageStatus.Living || l.Status == LanguageStatus.Endangered,
            ct: ct).ConfigureAwait(false))
        {
            yield return language;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<LanguageModel> GetExtinctLanguagesAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var language in _documentStore.QueryAsync<LanguageModel>(
            LanguageCollection,
            predicate: l => l.Status == LanguageStatus.Extinct,
            ct: ct).ConfigureAwait(false))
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
        await foreach (var language in _documentStore.QueryAsync<LanguageModel>(
            LanguageCollection,
            predicate: l => l.Family == familyId,
            ct: ct).ConfigureAwait(false))
        {
            yield return language;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<LanguageModel> GetByRegionAsync(string regionId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        if (regionId is null)
        {
            throw new ArgumentNullException(nameof(regionId));
        }

        var languageIds = new HashSet<string>(StringComparer.Ordinal);
        await foreach (var culture in _documentStore.QueryAsync<CultureModel>(
            CultureCollection,
            predicate: c => c.PrimaryRegionId == regionId,
            ct: ct).ConfigureAwait(false))
        {
            languageIds.Add(culture.LanguageId);
        }

        foreach (var languageId in languageIds)
        {
            ct.ThrowIfCancellationRequested();

            var language = await _documentStore.GetAsync<LanguageModel>(LanguageCollection, languageId, ct).ConfigureAwait(false);
            if (language is not null)
            {
                yield return language;
            }
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<Lexeme> GetLexemesAsync(string languageId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var lexeme in _documentStore.QueryAsync<Lexeme>(
            LexemeCollection,
            predicate: l => l.LanguageId == languageId,
            ct: ct).ConfigureAwait(false))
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
        if (livingOnly == true)
        {
            return await _documentStore.CountAsync<LanguageModel>(
                LanguageCollection,
                l => l.Status == LanguageStatus.Living || l.Status == LanguageStatus.Endangered,
                ct).ConfigureAwait(false);
        }
        else if (livingOnly == false)
        {
            return await _documentStore.CountAsync<LanguageModel>(
                LanguageCollection,
                l => l.Status == LanguageStatus.Extinct,
                ct).ConfigureAwait(false);
        }

        return await _documentStore.CountAsync<LanguageModel>(LanguageCollection, (Expression<Func<LanguageModel, bool>>?)null, ct).ConfigureAwait(false);
    }
}
