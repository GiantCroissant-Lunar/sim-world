using System;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using SimWorld.Abstractions.Storage;
using SimWorld.Species.Abstractions;
using SimWorld.Species.Abstractions.Readers;
using SimWorld.Species.Specifications;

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
        // NOTE: Species model doesn't have Status or ExtinctTick fields
        // Returning all species for now until model is updated
        await foreach (var species in _documentStore.QueryAsync<SimWorld.Species.Abstractions.Species>(
            CollectionName,
            (System.Linq.Expressions.Expression<Func<SimWorld.Species.Abstractions.Species, bool>>?)null,
            ct: ct).ConfigureAwait(false))
        {
            yield return species;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SimWorld.Species.Abstractions.Species> GetExtinctSpeciesAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        // NOTE: Species model doesn't have Status or ExtinctTick fields
        // Returning empty for now until model is updated
        yield break;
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
        // Type-safe: Use specification
        var spec = new SpeciesByHabitatSpec(habitat);
        await foreach (var species in _documentStore.QueryAsync(CollectionName, spec, ct: ct).ConfigureAwait(false))
        {
            yield return species;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SimWorld.Species.Abstractions.Species> GetIntelligentSpeciesAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        // Type-safe: Use specification
        var spec = new IntelligentSpeciesSpec();
        await foreach (var species in _documentStore.QueryAsync(CollectionName, spec, ct: ct).ConfigureAwait(false))
        {
            yield return species;
        }
    }

    /// <inheritdoc />
    public async Task<int> CountAsync(bool? extantOnly = null, CancellationToken ct = default)
    {
        // NOTE: Species model doesn't have Status or ExtinctTick fields
        // Count all species for now until model is updated
        return await _documentStore.CountAsync<SimWorld.Species.Abstractions.Species>(
            CollectionName,
            (Expression<Func<SimWorld.Species.Abstractions.Species, bool>>?)null,
            ct).ConfigureAwait(false);
    }
}
