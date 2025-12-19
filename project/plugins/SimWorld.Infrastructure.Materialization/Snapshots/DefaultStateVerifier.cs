using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Events.Materialization;
using SimWorld.Events.Materialization.Models;
using SimWorld.Time;
using StorageEventStore = SimWorld.Storage.IEventStore;

namespace SimWorld.Infrastructure.Materialization.Snapshots;

public sealed class DefaultStateVerifier : IStateVerifier
{
    private readonly IWorldStateReconstructor _reconstructor;
    private readonly CollectionHasher _collectionHasher;
    private readonly StorageEventStore _eventStore;

    public DefaultStateVerifier(
        IWorldStateReconstructor reconstructor,
        CollectionHasher collectionHasher,
        StorageEventStore eventStore)
    {
        _reconstructor = reconstructor ?? throw new ArgumentNullException(nameof(reconstructor));
        _collectionHasher = collectionHasher ?? throw new ArgumentNullException(nameof(collectionHasher));
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
    }

    public async Task<string> ComputeCollectionHashAsync(
        string worldId,
        string collection,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));
        if (collection is null) throw new ArgumentNullException(nameof(collection));

        cancellationToken.ThrowIfCancellationRequested();

        var latestEvent = await _eventStore
            .GetLatestEventAsync(worldId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (latestEvent is null)
        {
            var empty = EmptyAsync<object>();
            return await _collectionHasher
                .ComputeHashAsync(empty, cancellationToken)
                .ConfigureAwait(false);
        }

        var targetTick = CanonicalTick.FromLong(latestEvent.Tick);

        var reconstructed = await _reconstructor
            .ReconstructAtTickAsync(
                worldId,
                targetTick,
                options: new ReconstructionOptions
                {
                    Persist = false,
                    VerifyHashes = false
                },
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var state = reconstructed.State;
        var documents = state.QueryAsync<object>(collection, filter: null, cancellationToken);

        var hash = await _collectionHasher
            .ComputeHashAsync(documents, cancellationToken)
            .ConfigureAwait(false);

        return hash;
    }

    public async Task<VerificationResult> VerifyReplayConsistencyAsync(
        string worldId,
        CanonicalTick tick,
        Dictionary<string, string> expectedHashes,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));
        if (expectedHashes is null) throw new ArgumentNullException(nameof(expectedHashes));

        cancellationToken.ThrowIfCancellationRequested();

        var reconstructed = await _reconstructor
            .ReconstructAtTickAsync(
                worldId,
                tick,
                options: new ReconstructionOptions
                {
                    Persist = false,
                    VerifyHashes = false
                },
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var state = reconstructed.State;
        var errors = new List<string>();

        foreach (var kvp in expectedHashes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var collection = kvp.Key;
            var expected = kvp.Value ?? string.Empty;

            var documents = state.QueryAsync<object>(collection, filter: null, cancellationToken);
            var actual = await _collectionHasher
                .ComputeHashAsync(documents, cancellationToken)
                .ConfigureAwait(false);

            if (!string.Equals(actual, expected, StringComparison.Ordinal))
            {
                errors.Add(
                    $"Collection '{collection}' hash mismatch at tick {tick.Value}. Expected={expected}, Actual={actual}");
            }
        }

        return new VerificationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors.ToArray()
        };
    }

    private static async IAsyncEnumerable<T> EmptyAsync<T>()
    {
        await Task.CompletedTask.ConfigureAwait(false);
        yield break;
    }
}
