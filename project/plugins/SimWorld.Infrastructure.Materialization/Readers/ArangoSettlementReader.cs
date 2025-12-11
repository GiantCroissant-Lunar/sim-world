using System.Runtime.CompilerServices;
using SimWorld.Abstractions.Readers;
using SimWorld.Abstractions.Settlement;
using SimWorld.Abstractions.Storage;
using SettlementModel = SimWorld.Abstractions.Settlement.SettlementSummary;

namespace SimWorld.Infrastructure.Materialization.Readers;

/// <summary>
/// ArangoDB-backed implementation of ISettlementReader.
/// </summary>
public sealed class ArangoSettlementReader : ISettlementReader
{
    private readonly IDocumentStore _documentStore;
    private readonly string _worldId;

    private const string CollectionName = "settlements";

    /// <summary>
    /// Creates a new ArangoSettlementReader.
    /// </summary>
    public ArangoSettlementReader(
        IDocumentStore documentStore,
        string worldId)
    {
        _documentStore = documentStore ?? throw new ArgumentNullException(nameof(documentStore));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
    }

    /// <inheritdoc />
    public async Task<SettlementModel?> GetByIdAsync(string settlementId, CancellationToken ct = default)
    {
        return await _documentStore.GetAsync<SettlementModel>(CollectionName, settlementId, ct).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetActiveAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        var filter = "doc.Status == 'Active' OR doc.Status == 'Rebuilding'";
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(CollectionName, filter, ct).ConfigureAwait(false))
        {
            yield return settlement;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetAbandonedAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        var filter = "doc.Status == 'Abandoned' OR doc.Status == 'Destroyed'";
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(CollectionName, filter, ct).ConfigureAwait(false))
        {
            yield return settlement;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetByRegionAsync(string regionId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        var filter = $"doc.RegionId == '{regionId}'";
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(CollectionName, filter, ct).ConfigureAwait(false))
        {
            yield return settlement;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetByCultureAsync(string cultureId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        var filter = $"doc.CultureId == '{cultureId}'";
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(CollectionName, filter, ct).ConfigureAwait(false))
        {
            yield return settlement;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetByStateAsync(string stateId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        var filter = $"doc.StateId == '{stateId}'";
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(CollectionName, filter, ct).ConfigureAwait(false))
        {
            yield return settlement;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetByTypeAsync(SettlementType type, [EnumeratorCancellation] CancellationToken ct = default)
    {
        var filter = $"doc.Type == '{type}'";
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(CollectionName, filter, ct).ConfigureAwait(false))
        {
            yield return settlement;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetCapitalsAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        var filter = "doc.IsCapital == true";
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(CollectionName, filter, ct).ConfigureAwait(false))
        {
            yield return settlement;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetByLanguageAsync(string languageId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        // Languages is a dictionary, so we need to check if the key exists
        var filter = $"HAS(doc.Languages, '{languageId}')";
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(CollectionName, filter, ct).ConfigureAwait(false))
        {
            yield return settlement;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetByMinPopulationAsync(long minPopulation, [EnumeratorCancellation] CancellationToken ct = default)
    {
        var filter = $"doc.Population >= {minPopulation}";
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(CollectionName, filter, ct).ConfigureAwait(false))
        {
            yield return settlement;
        }
    }

    /// <inheritdoc />
    public async Task<long> GetTotalPopulationAsync(CancellationToken ct = default)
    {
        // This would need a custom aggregation query in a real implementation
        // For now, sum via client-side iteration
        long total = 0;
        var filter = "doc.Status == 'Active' OR doc.Status == 'Rebuilding'";
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(CollectionName, filter, ct).ConfigureAwait(false))
        {
            total += settlement.Population;
        }
        return total;
    }

    /// <inheritdoc />
    public async Task<int> CountAsync(bool? activeOnly = null, CancellationToken ct = default)
    {
        string? filter = null;
        if (activeOnly == true)
        {
            filter = "doc.Status == 'Active' OR doc.Status == 'Rebuilding'";
        }
        else if (activeOnly == false)
        {
            filter = "doc.Status == 'Abandoned' OR doc.Status == 'Destroyed'";
        }

        return await _documentStore.CountAsync(CollectionName, filter, ct).ConfigureAwait(false);
    }
}
