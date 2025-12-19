using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Events.Materialization;
using SimWorld.Events.Materialization.Models;
using SimWorld.Events.Versioning;
using SimWorld.Time;
using StorageEventStore = SimWorld.Storage.IEventStore;

namespace SimWorld.Infrastructure.Materialization.Snapshots;

/// <summary>
/// Orchestrates snapshot creation and verification by combining
/// reconstruction, hashing, compression, and storage components.
/// </summary>
public class SnapshotService
{
    private readonly ISnapshotStore _snapshotStore;
    private readonly SnapshotCompressor _compressor;
    private readonly CollectionHasher _collectionHasher;
    private readonly IWorldStateReconstructor _reconstructor;
    private readonly IReadOnlyList<string> _collectionsToHash;
    private readonly Func<DateTimeOffset> _clock;
    private readonly string _simWorldVersion;
    private readonly StorageEventStore? _eventStore;
    private readonly IEventVersionProvider? _versionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="SnapshotService"/> class.
    /// </summary>
    /// <param name="snapshotStore">Snapshot store used to persist compressed payloads.</param>
    /// <param name="compressor">Compressor used to compress raw snapshot payloads.</param>
    /// <param name="collectionHasher">Hasher used to compute per-collection hashes.</param>
    /// <param name="reconstructor">Reconstructor used to obtain world state at a given tick.</param>
    /// <param name="collectionsToHash">Collection names to include in <see cref="WorldSnapshot.CollectionHashes"/>.</param>
    /// <param name="clock">Clock used for <see cref="WorldSnapshot.CreatedAt"/> timestamps.</param>
    /// <param name="simWorldVersion">Version string recorded in snapshot metadata.</param>
    /// <param name="eventStore">Optional event store used to compute the world hash for <see cref="WorldSnapshot.LastEventHash"/>.</param>
    /// <param name="versionProvider">Optional version provider for collection schema versions.</param>
    /// <exception cref="ArgumentNullException">Thrown when required arguments are null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="collectionsToHash"/> is empty.</exception>
    /// <remarks>
    /// When <paramref name="eventStore"/> is provided, the snapshot's <see cref="WorldSnapshot.LastEventHash"/>
    /// will be set to the world hash computed via <see cref="StorageEventStore.ComputeWorldHashAsync"/>.
    /// This ensures the snapshot hash matches the aggregate state of all domain chains at the snapshot tick.
    /// When <paramref name="versionProvider"/> is provided, <see cref="WorldSnapshot.CollectionSchemaVersions"/>
    /// will be populated with the current schema versions for each collection.
    /// </remarks>
    public SnapshotService(
        ISnapshotStore snapshotStore,
        SnapshotCompressor compressor,
        CollectionHasher collectionHasher,
        IWorldStateReconstructor reconstructor,
        IEnumerable<string> collectionsToHash,
        Func<DateTimeOffset>? clock = null,
        string simWorldVersion = "0.0.0",
        StorageEventStore? eventStore = null,
        IEventVersionProvider? versionProvider = null)
    {
        _snapshotStore = snapshotStore ?? throw new ArgumentNullException(nameof(snapshotStore));
        _compressor = compressor ?? throw new ArgumentNullException(nameof(compressor));
        _collectionHasher = collectionHasher ?? throw new ArgumentNullException(nameof(collectionHasher));
        _reconstructor = reconstructor ?? throw new ArgumentNullException(nameof(reconstructor));

        if (collectionsToHash is null)
        {
            throw new ArgumentNullException(nameof(collectionsToHash));
        }

        var list = new List<string>();
        foreach (var name in collectionsToHash)
        {
            if (!string.IsNullOrWhiteSpace(name))
            {
                list.Add(name);
            }
        }

        if (list.Count == 0)
        {
            throw new ArgumentException("At least one collection must be specified for hashing.", nameof(collectionsToHash));
        }

        _collectionsToHash = list.AsReadOnly();
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
        _simWorldVersion = simWorldVersion;
        _eventStore = eventStore;
        _versionProvider = versionProvider;
    }

    /// <summary>
    /// Reconstructs world state at the specified tick, computes per-collection
    /// hashes, compresses a minimal payload, and persists it via <see cref="ISnapshotStore"/>.
    /// Returns a <see cref="WorldSnapshot"/> containing the computed hashes.
    /// </summary>
    /// <param name="worldId">Identifier of the world.</param>
    /// <param name="targetTick">Tick to snapshot.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task<WorldSnapshot> CreateSnapshotAsync(
        string worldId,
        CanonicalTick targetTick,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));

        cancellationToken.ThrowIfCancellationRequested();

        var baselineSnapshot = await _snapshotStore
            .GetNearestSnapshotAsync(worldId, targetTick, cancellationToken)
            .ConfigureAwait(false);

        var reconstructed = await _reconstructor.ReconstructAtTickAsync(
            worldId,
            targetTick,
            options: new ReconstructionOptions { Persist = false, VerifyHashes = false },
            cancellationToken: cancellationToken).ConfigureAwait(false);

        var state = reconstructed.State;

        var collectionHashes = await ComputeCollectionHashesAsync(state, cancellationToken).ConfigureAwait(false);

        var payload = await BuildSnapshotPayloadAsync(
                worldId,
                targetTick,
                state,
                cancellationToken)
            .ConfigureAwait(false);

        await using var rawPayload = new MemoryStream();
        await JsonSerializer.SerializeAsync(
                rawPayload,
                payload,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        rawPayload.Position = 0;

        var compressed = await _compressor.CompressAsync(rawPayload, cancellationToken).ConfigureAwait(false);

        await _snapshotStore.SaveSnapshotAsync(worldId, targetTick, compressed, cancellationToken)
            .ConfigureAwait(false);

        // Compute world hash from event store if available; otherwise use empty string.
        // When set, LastEventHash represents the Merkle-style root of all domain chain heads
        // at the snapshot tick, matching the output of IEventStore.ComputeWorldHashAsync.
        var lastEventHash = string.Empty;
        if (_eventStore is not null)
        {
            lastEventHash = await _eventStore.ComputeWorldHashAsync(worldId, cancellationToken)
                .ConfigureAwait(false);
        }

        // Populate collection schema versions if version provider is available
        var collectionSchemaVersions = new Dictionary<string, int>();
        if (_versionProvider is not null)
        {
            foreach (var collection in _collectionsToHash)
            {
                collectionSchemaVersions[collection] = _versionProvider.GetEntityVersion(collection);
            }
        }

        var totalEventCount = (baselineSnapshot?.EventCount ?? 0) + reconstructed.EventsReplayed;

        var snapshot = new WorldSnapshot
        {
            Id = BuildSnapshotId(worldId, targetTick),
            WorldId = worldId,
            Tick = targetTick,
            CreatedAt = _clock(),
            LastEventHash = lastEventHash,
            EventCount = totalEventCount,
            CollectionHashes = collectionHashes,
            Type = SnapshotType.Full,
            CompressedSizeBytes = compressed.CanSeek ? compressed.Length : 0,
            SimWorldVersion = _versionProvider?.ApplicationVersion ?? _simWorldVersion,
            CollectionSchemaVersions = collectionSchemaVersions
        };

        return snapshot;
    }

    /// <summary>
    /// Recomputes collection hashes from reconstructed state at the snapshot's
    /// tick and compares them to the stored hashes, returning a
    /// <see cref="VerificationResult"/>.
    /// </summary>
    /// <param name="snapshot">Snapshot metadata containing expected collection hashes.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public virtual async Task<VerificationResult> VerifySnapshotAsync(
        WorldSnapshot snapshot,
        CancellationToken cancellationToken = default)
    {
        if (snapshot is null) throw new ArgumentNullException(nameof(snapshot));

        cancellationToken.ThrowIfCancellationRequested();

        var reconstructed = await _reconstructor.ReconstructAtTickAsync(
            snapshot.WorldId,
            snapshot.Tick,
            options: new ReconstructionOptions { Persist = false, VerifyHashes = false },
            cancellationToken: cancellationToken).ConfigureAwait(false);

        var state = reconstructed.State;

        var errors = new List<string>();

        foreach (var kvp in snapshot.CollectionHashes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var collection = kvp.Key;
            var expected = kvp.Value;

            var docs = state.QueryAsync<object>(collection, filter: null, cancellationToken);
            var actual = await _collectionHasher.ComputeHashAsync(docs, cancellationToken).ConfigureAwait(false);

            if (!string.Equals(actual, expected, StringComparison.Ordinal))
            {
                errors.Add(
                    $"Collection '{collection}' hash mismatch at tick {snapshot.Tick.Value}. " +
                    $"Expected={expected}, Actual={actual}");
            }
        }

        return new VerificationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors.ToArray()
        };
    }

    private async Task<Dictionary<string, string>> ComputeCollectionHashesAsync(
        IWorldStateReader state,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var collection in _collectionsToHash)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var docs = state.QueryAsync<object>(collection, filter: null, cancellationToken);
            var hash = await _collectionHasher.ComputeHashAsync(docs, cancellationToken).ConfigureAwait(false);

            result[collection] = hash;
        }

        return result;
    }

    private async Task<SnapshotPayload> BuildSnapshotPayloadAsync(
        string worldId,
        CanonicalTick tick,
        IWorldStateReader state,
        CancellationToken cancellationToken)
    {
        var payload = new SnapshotPayload
        {
            WorldId = worldId,
            Tick = tick.Value
        };

        foreach (var collection in _collectionsToHash)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var documents = new List<SnapshotDocument>();

            await foreach (var doc in state.QueryAsync<object>(collection, filter: null, cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (doc is null)
                {
                    continue;
                }

                var type = doc.GetType();
                var typeName = type.AssemblyQualifiedName ?? type.FullName ?? string.Empty;
                if (string.IsNullOrEmpty(typeName))
                {
                    continue;
                }

                var data = JsonSerializer.SerializeToElement(doc, type);

                documents.Add(new SnapshotDocument
                {
                    Type = typeName,
                    Data = data
                });
            }

            if (documents.Count > 0)
            {
                payload.Collections[collection] = documents;
            }
        }

        return payload;
    }

    private static string BuildSnapshotId(string worldId, CanonicalTick tick)
        => $"snapshot_{worldId}_{tick.Value}";

    private sealed class SnapshotPayload
    {
        public string WorldId { get; set; } = string.Empty;

        public long Tick { get; set; }

        public Dictionary<string, List<SnapshotDocument>> Collections { get; } =
            new(StringComparer.Ordinal);
    }

    private sealed class SnapshotDocument
    {
        public string Type { get; set; } = string.Empty;

        public JsonElement Data { get; set; }
    }
}
