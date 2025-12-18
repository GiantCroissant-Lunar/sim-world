using System;
using System.Linq;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using SimWorld.Abstractions.Readers;
using SimWorld.Abstractions.Storage;
using CultureModel = SimWorld.Culture.Abstractions.Culture;

namespace SimWorld.Infrastructure.Materialization.Readers;

/// <summary>
/// ArangoDB-backed implementation of ICultureReader.
/// </summary>
public sealed class ArangoCultureReader : ICultureReader
{
    private readonly IDocumentStore _documentStore;
    private readonly IGraphStore _graphStore;
    private readonly string _worldId;

    private const string CollectionName = "cultures";
    private const string EvolvesFromEdge = "evolves_from";

    /// <summary>
    /// Creates a new ArangoCultureReader.
    /// </summary>
    public ArangoCultureReader(
        IDocumentStore documentStore,
        IGraphStore graphStore,
        string worldId)
    {
        _documentStore = documentStore ?? throw new ArgumentNullException(nameof(documentStore));
        _graphStore = graphStore ?? throw new ArgumentNullException(nameof(graphStore));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
    }

    /// <inheritdoc />
    public async Task<CultureModel?> GetByIdAsync(string cultureId, CancellationToken ct = default)
    {
        return await _documentStore.GetAsync<CultureModel>(CollectionName, cultureId, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<CultureModel> GetActiveAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var culture in _documentStore.QueryAsync<CultureModel>(
            CollectionName,
            predicate: c => c.EndTick == null,
            ct: ct).ConfigureAwait(false))
        {
            yield return culture;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<CultureModel> GetExtinctAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var culture in _documentStore.QueryAsync<CultureModel>(
            CollectionName,
            predicate: c => c.EndTick != null,
            ct: ct).ConfigureAwait(false))
        {
            yield return culture;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<CultureModel> GetDescendantsAsync(
        string parentCultureId,
        int maxDepth = 10,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var culture in _graphStore.TraverseOutboundAsync<CultureModel>(
            $"{CollectionName}/{parentCultureId}",
            EvolvesFromEdge,
            1,
            maxDepth,
            ct).ConfigureAwait(false))
        {
            yield return culture;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<CultureModel> GetAncestryAsync(
        string cultureId,
        int maxDepth = 10,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var culture in _graphStore.TraverseInboundAsync<CultureModel>(
            $"{CollectionName}/{cultureId}",
            EvolvesFromEdge,
            1,
            maxDepth,
            ct).ConfigureAwait(false))
        {
            yield return culture;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<CultureModel> GetByRegionAsync(string regionId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var culture in _documentStore.QueryAsync<CultureModel>(
            CollectionName,
            predicate: c => c.PrimaryRegionId == regionId || c.PresentRegionIds.Contains(regionId),
            ct: ct).ConfigureAwait(false))
        {
            yield return culture;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<CultureModel> GetByTraitAsync(string trait, [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var culture in _documentStore.QueryAsync<CultureModel>(
            CollectionName,
            predicate: c => c.Traits.Any(t => t.Name == trait),
            ct: ct).ConfigureAwait(false))
        {
            yield return culture;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<CultureModel> GetByLanguageAsync(string languageId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var culture in _documentStore.QueryAsync<CultureModel>(
            CollectionName,
            predicate: c => c.LanguageId == languageId,
            ct: ct).ConfigureAwait(false))
        {
            yield return culture;
        }
    }

    /// <inheritdoc />
    public async Task<int> CountAsync(bool? activeOnly = null, CancellationToken ct = default)
    {
        if (activeOnly == true)
        {
            return await _documentStore.CountAsync<CultureModel>(CollectionName, c => c.EndTick == null, ct).ConfigureAwait(false);
        }
        else if (activeOnly == false)
        {
            return await _documentStore.CountAsync<CultureModel>(CollectionName, c => c.EndTick != null, ct).ConfigureAwait(false);
        }

        // Count all cultures
        return await _documentStore.CountAsync<CultureModel>(CollectionName, (Expression<Func<CultureModel, bool>>?)null, ct).ConfigureAwait(false);
    }
}
