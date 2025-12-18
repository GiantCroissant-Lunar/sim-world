using System;
using System.Linq.Expressions;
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
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(
            CollectionName,
            predicate: s => s.EndTick == null,
            ct: ct).ConfigureAwait(false))
        {
            yield return settlement;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetAbandonedAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(
            CollectionName,
            predicate: s => s.EndTick != null,
            ct: ct).ConfigureAwait(false))
        {
            yield return settlement;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetByRegionAsync(string regionId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(
            CollectionName,
            predicate: s => s.RegionId == regionId,
            ct: ct).ConfigureAwait(false))
        {
            yield return settlement;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetByCultureAsync(string cultureId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(
            CollectionName,
            predicate: s => s.DominantCultureId == cultureId,
            ct: ct).ConfigureAwait(false))
        {
            yield return settlement;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetByStateAsync(string stateId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(
            CollectionName,
            predicate: s => s.ControllingStateId == stateId,
            ct: ct).ConfigureAwait(false))
        {
            yield return settlement;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetByTypeAsync(SettlementType type, [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(
            CollectionName,
            predicate: s => s.Type == type,
            ct: ct).ConfigureAwait(false))
        {
            yield return settlement;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetCapitalsAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(
            CollectionName,
            predicate: s => s.IsCapital,
            ct: ct).ConfigureAwait(false))
        {
            yield return settlement;
        }
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetByLanguageAsync(string languageId, [EnumeratorCancellation] CancellationToken ct = default)
    {
        yield break;
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SettlementModel> GetByMinPopulationAsync(long minPopulation, [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(
            CollectionName,
            predicate: s => s.Population >= minPopulation,
            ct: ct).ConfigureAwait(false))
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
        await foreach (var settlement in _documentStore.QueryAsync<SettlementModel>(
            CollectionName,
            predicate: s => s.EndTick == null,
            ct: ct).ConfigureAwait(false))
        {
            total += settlement.Population;
        }
        return total;
    }

    /// <inheritdoc />
    public async Task<int> CountAsync(bool? activeOnly = null, CancellationToken ct = default)
    {
        if (activeOnly == true)
        {
            return await _documentStore.CountAsync<SettlementModel>(CollectionName, s => s.EndTick == null, ct).ConfigureAwait(false);
        }
        else if (activeOnly == false)
        {
            return await _documentStore.CountAsync<SettlementModel>(CollectionName, s => s.EndTick != null, ct).ConfigureAwait(false);
        }

        return await _documentStore.CountAsync<SettlementModel>(CollectionName, (Expression<Func<SettlementModel, bool>>?)null, ct).ConfigureAwait(false);
    }
}
