using System;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using SimWorld.Abstractions.Readers;
using SimWorld.Spatial.Abstractions;
using SimWorld.Abstractions.Storage;
using SimWorld.Abstractions.Specifications;

namespace SimWorld.Infrastructure.Materialization.Readers;

/// <summary>
/// ArangoDB-backed implementation of IRegionReader.
/// </summary>
public sealed class ArangoRegionReader : IRegionReader
{
    private readonly IDocumentStore _documentStore;
    private readonly IGraphStore _graphStore;
    private readonly string _worldId;

    private const string CollectionName = "regions";
    private const string BordersEdge = "borders";
    private const string ContainsEdge = "contains";

    /// <summary>
    /// Creates a new ArangoRegionReader.
    /// </summary>
    public ArangoRegionReader(
        IDocumentStore documentStore,
        IGraphStore graphStore,
        string worldId)
    {
        _documentStore = documentStore ?? throw new ArgumentNullException(nameof(documentStore));
        _graphStore = graphStore ?? throw new ArgumentNullException(nameof(graphStore));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
    }

    /// <inheritdoc />
    public async Task<Region?> GetByIdAsync(string regionId, CancellationToken ct = default)
    {
        return await _documentStore.GetAsync<Region>(CollectionName, regionId, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<Region> GetAllAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        // Type-safe: Use specification
        var spec = new ActiveRegionsSpec();
        await foreach (var region in _documentStore.QueryAsync(CollectionName, spec, ct: ct).ConfigureAwait(false))
        {
            yield return region;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<Region> GetByTypeAsync(RegionType type, [EnumeratorCancellation] CancellationToken ct = default)
    {
        // Type-safe: Use specification
        var spec = new RegionByTypeSpec(type);
        await foreach (var region in _documentStore.QueryAsync(CollectionName, spec, ct: ct).ConfigureAwait(false))
        {
            yield return region;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<Region> GetChildrenAsync(string parentRegionId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        // Use graph traversal to find direct children (depth 1)
        await foreach (var region in _graphStore.TraverseOutboundAsync<Region>(
            $"{CollectionName}/{parentRegionId}",
            ContainsEdge,
            1,
            1,
            ct).ConfigureAwait(false))
        {
            yield return region;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<Region> GetAncestryAsync(
        string regionId,
        int maxDepth = 10,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        // Traverse the "contains" edge in reverse to find parents
        await foreach (var region in _graphStore.TraverseInboundAsync<Region>(
            $"{CollectionName}/{regionId}",
            ContainsEdge,
            1,
            maxDepth,
            ct).ConfigureAwait(false))
        {
            yield return region;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<Region> GetNeighborsAsync(string regionId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        // Use the borders edge collection to find adjacent regions
        await foreach (var region in _graphStore.GetNeighborsAsync<Region>(
            $"{CollectionName}/{regionId}",
            BordersEdge,
            GraphDirection.Any,
            ct).ConfigureAwait(false))
        {
            yield return region;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<Region> GetByBiomeAsync(string biome, [EnumeratorCancellation] CancellationToken ct = default)
    {
        // Type-safe: Use specification
        var spec = new RegionByBiomeSpec(biome);
        await foreach (var region in _documentStore.QueryAsync(CollectionName, spec, ct: ct).ConfigureAwait(false))
        {
            yield return region;
        }
    }

    /// <inheritdoc />
    public async Task<int> CountAsync(RegionType? type = null, CancellationToken ct = default)
    {
        // Type-safe: Use specification or expression
        if (type.HasValue)
        {
            var spec = new RegionByTypeSpec(type.Value);
            return await _documentStore.CountAsync(CollectionName, spec, ct).ConfigureAwait(false);
        }

        // Count all regions
        return await _documentStore.CountAsync<Region>(CollectionName, (Expression<Func<Region, bool>>?)null, ct).ConfigureAwait(false);
    }
}
