using System.Runtime.CompilerServices;
using SimWorld.Abstractions.Storage;
using SimWorld.Species.Abstractions;
using SimWorld.Species.Abstractions.Readers;

namespace SimWorld.Infrastructure.Materialization.Readers;

/// <summary>
/// ArangoDB-backed implementation of ISpeciesReader.
/// </summary>
public sealed class ArangoSpeciesReader : ISpeciesReader
{
    private readonly IDocumentStore _documentStore;
    private readonly IGraphStore _graphStore;
    private readonly string _worldId;

    private const string CollectionName = "species";
    private const string EvolvesFromEdge = "evolves_from";

    /// <summary>
    /// Creates a new ArangoSpeciesReader.
    /// </summary>
    /// <param name="documentStore">Document store for species documents.</param>
    /// <param name="graphStore">Graph store for ancestry traversal.</param>
    /// <param name="worldId">The world ID to scope queries to.</param>
    public ArangoSpeciesReader(
        IDocumentStore documentStore,
        IGraphStore graphStore,
        string worldId)
    {
        _documentStore = documentStore ?? throw new ArgumentNullException(nameof(documentStore));
        _graphStore = graphStore ?? throw new ArgumentNullException(nameof(graphStore));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
    }

    /// <inheritdoc />
    public async Task<SimWorld.Species.Abstractions.Species?> GetByIdAsync(string speciesId, CancellationToken ct = default)
    {
        return await _documentStore.GetAsync<SimWorld.Species.Abstractions.Species>(CollectionName, speciesId, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SimWorld.Species.Abstractions.Species> GetExtantSpeciesAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        var filter = "doc.Status == 'Extant' OR doc.ExtinctTick == null";
        await foreach (var species in _documentStore.QueryAsync<SimWorld.Species.Abstractions.Species>(CollectionName, filter, ct).ConfigureAwait(false))
        {
            yield return species;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SimWorld.Species.Abstractions.Species> GetExtinctSpeciesAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        var filter = "doc.Status == 'Extinct' OR doc.ExtinctTick != null";
        await foreach (var species in _documentStore.QueryAsync<SimWorld.Species.Abstractions.Species>(CollectionName, filter, ct).ConfigureAwait(false))
        {
            yield return species;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SimWorld.Species.Abstractions.Species> GetDescendantsAsync(
        string ancestorId,
        int maxDepth = 10,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        // Use graph traversal to find all descendants
        await foreach (var species in _graphStore.TraverseOutboundAsync<SimWorld.Species.Abstractions.Species>(
            $"{CollectionName}/{ancestorId}",
            EvolvesFromEdge,
            1,
            maxDepth,
            ct).ConfigureAwait(false))
        {
            yield return species;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SimWorld.Species.Abstractions.Species> GetAncestryAsync(
        string speciesId,
        int maxDepth = 10,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        // Use graph traversal to find all ancestors (reverse direction)
        await foreach (var species in _graphStore.TraverseInboundAsync<SimWorld.Species.Abstractions.Species>(
            $"{CollectionName}/{speciesId}",
            EvolvesFromEdge,
            1,
            maxDepth,
            ct).ConfigureAwait(false))
        {
            yield return species;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SimWorld.Species.Abstractions.Species> GetByHabitatAsync(string habitat, [EnumeratorCancellation] CancellationToken ct = default)
    {
        var filter = $"'{habitat}' IN doc.PreferredHabitats";
        await foreach (var species in _documentStore.QueryAsync<SimWorld.Species.Abstractions.Species>(CollectionName, filter, ct).ConfigureAwait(false))
        {
            yield return species;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SimWorld.Species.Abstractions.Species> GetIntelligentSpeciesAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        var filter = "doc.IsIntelligent == true";
        await foreach (var species in _documentStore.QueryAsync<SimWorld.Species.Abstractions.Species>(CollectionName, filter, ct).ConfigureAwait(false))
        {
            yield return species;
        }
    }

    /// <inheritdoc />
    public async Task<int> CountAsync(bool? extantOnly = null, CancellationToken ct = default)
    {
        string? filter = null;
        if (extantOnly == true)
        {
            filter = "doc.Status == 'Extant' OR doc.ExtinctTick == null";
        }
        else if (extantOnly == false)
        {
            filter = "doc.Status == 'Extinct' OR doc.ExtinctTick != null";
        }

        return await _documentStore.CountAsync(CollectionName, filter, ct).ConfigureAwait(false);
    }
}
