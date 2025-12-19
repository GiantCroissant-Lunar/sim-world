using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Events.Materialization;
using SimWorld.Events.Materialization.Models;
using SimWorld.Infrastructure.Materialization.Snapshots;
using SimWorld.Time;
using StorageEventStore = SimWorld.Storage.IEventStore;

namespace SimWorld.Infrastructure.Materialization;

/// <summary>
/// Default implementation of <see cref="IWorldStateReconstructor"/> that
/// replays events from the configured <see cref="StorageEventStore"/>
/// into an in-memory projection context using registered
/// <see cref="IEventProjector"/> instances.
/// </summary>
public sealed class WorldStateReconstructor : IWorldStateReconstructor
{
    private readonly StorageEventStore _eventStore;
    private readonly ISnapshotStore _snapshotStore;
    private readonly IBatchProjector _batchProjector;
    private readonly Func<DateTimeOffset> _clock;

    /// <summary>
    /// Initializes a new instance of the <see cref="WorldStateReconstructor"/> class.
    /// </summary>
    /// <param name="eventStore">Event store providing the source events for reconstruction.</param>
    /// <param name="snapshotStore">Snapshot store used to locate the nearest snapshot for metadata.</param>
    /// <param name="projectors">Registered projectors that transform events into materialized state.</param>
    /// <param name="batchProjector">
    /// Optional batch projector. When <c>null</c>, a default <see cref="BatchProjector"/>
    /// instance is created from the provided <paramref name="projectors"/>.
    /// </param>
    /// <param name="clock">Clock used for <see cref="ReconstructedWorld.ReconstructionTime"/> measurement.</param>
    /// <exception cref="ArgumentNullException">Thrown when required arguments are null.</exception>
    public WorldStateReconstructor(
        StorageEventStore eventStore,
        ISnapshotStore snapshotStore,
        IEnumerable<IEventProjector> projectors,
        IBatchProjector? batchProjector = null,
        Func<DateTimeOffset>? clock = null)
    {
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
        _snapshotStore = snapshotStore ?? throw new ArgumentNullException(nameof(snapshotStore));
        if (projectors is null) throw new ArgumentNullException(nameof(projectors));

        _batchProjector = batchProjector ?? new BatchProjector(projectors);
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    /// <inheritdoc />
    public async Task<ReconstructedWorld> ReconstructAtTickAsync(
        string worldId,
        CanonicalTick targetTick,
        ReconstructionOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));

        cancellationToken.ThrowIfCancellationRequested();

        var stopwatch = Stopwatch.StartNew();
        var effectiveOptions = options ?? new ReconstructionOptions();
        var layers = effectiveOptions.Layers;

        // Locate nearest snapshot at or before the target tick.
        var nearestSnapshot = await _snapshotStore.GetNearestSnapshotAsync(
                worldId,
                targetTick,
                cancellationToken)
            .ConfigureAwait(false);

        var state = new InMemoryWorldState(worldId, targetTick);

        CanonicalTick snapshotSourceTick;
        long fromTick;

        if (nearestSnapshot is not null && nearestSnapshot.Tick.Value <= targetTick.Value)
        {
            await LoadSnapshotStateAsync(nearestSnapshot, state, cancellationToken)
                .ConfigureAwait(false);

            snapshotSourceTick = nearestSnapshot.Tick;
            fromTick = nearestSnapshot.Tick.Value + 1;
        }
        else
        {
            snapshotSourceTick = CanonicalTick.FromLong(0);
            fromTick = 0;
        }

        // Retrieve events from the snapshot tick (or genesis) up to the target tick.
        var events = await _eventStore.GetEventsAsync(
                worldId,
                fromTick: fromTick,
                toTick: targetTick.Value,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        List<WorldEvent> replayEvents;
        if (layers is not null && layers.Count > 0)
        {
            replayEvents = events
                .Where(e => layers.Contains(e.DomainLayer))
                .ToList();
        }
        else
        {
            replayEvents = events.ToList();
        }

        if (replayEvents.Count > 0)
        {
            await _batchProjector
                .ApplyBatchAsync(replayEvents, state, cancellationToken)
                .ConfigureAwait(false);
        }

        stopwatch.Stop();

        var result = new ReconstructedWorld
        {
            WorldId = worldId,
            Tick = targetTick,
            SnapshotSourceTick = snapshotSourceTick,
            EventsReplayed = replayEvents.Count,
            ReconstructionTime = stopwatch.Elapsed,
            State = state
        };

        return result;
    }

    /// <inheritdoc />
    public async Task<VerificationResult> VerifyStateIntegrityAsync(
        string worldId,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));

        cancellationToken.ThrowIfCancellationRequested();

        // Delegate to the underlying event store's hash chain verification.
        var hashValid = await _eventStore
            .VerifyChainAsync(worldId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (hashValid)
        {
            return new VerificationResult
            {
                IsValid = true,
                Errors = Array.Empty<string>()
            };
        }

        return new VerificationResult
        {
            IsValid = false,
            Errors = new[]
            {
                $"Event hash chain verification failed for world '{worldId}'."
            }
        };
    }

    private async Task LoadSnapshotStateAsync(
        WorldSnapshot snapshot,
        InMemoryWorldState state,
        CancellationToken cancellationToken)
    {
        if (snapshot is null) throw new ArgumentNullException(nameof(snapshot));
        if (state is null) throw new ArgumentNullException(nameof(state));

        cancellationToken.ThrowIfCancellationRequested();

        using var compressed = await _snapshotStore
            .LoadSnapshotAsync(snapshot.Id, cancellationToken)
            .ConfigureAwait(false);

        await using var raw = new MemoryStream();
        var compressor = new SnapshotCompressor();
        await compressor.DecompressAsync(compressed, raw, cancellationToken).ConfigureAwait(false);

        if (raw.Length == 0)
        {
            return;
        }

        raw.Position = 0;

        SnapshotPayload? payload;
        try
        {
            payload = await JsonSerializer.DeserializeAsync<SnapshotPayload>(
                    raw,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        catch (JsonException)
        {
            return;
        }

        if (payload?.Collections is null || payload.Collections.Count == 0)
        {
            return;
        }

        foreach (var (collection, documents) in payload.Collections)
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (var document in documents)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (string.IsNullOrWhiteSpace(document.Type))
                {
                    continue;
                }

                var type = Type.GetType(document.Type, throwOnError: false);
                if (type is null)
                {
                    continue;
                }

                if (document.Data.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
                {
                    continue;
                }

                object? deserialized;
                try
                {
                    deserialized = JsonSerializer.Deserialize(document.Data, type);
                }
                catch (JsonException)
                {
                    continue;
                }

                if (deserialized is null)
                {
                    continue;
                }

                var upsertMethod = typeof(IProjectionContext)
                    .GetMethod(nameof(IProjectionContext.UpsertAsync))?
                    .MakeGenericMethod(type);

                if (upsertMethod is null)
                {
                    continue;
                }

                var taskObject = upsertMethod.Invoke(
                    state,
                    new object[] { collection, deserialized, cancellationToken });

                if (taskObject is Task upsertTask)
                {
                    await upsertTask.ConfigureAwait(false);
                }
            }
        }
    }

    /// <summary>
    /// Simple in-memory implementation that acts as both <see cref="IProjectionContext"/>
    /// and <see cref="IWorldStateReader"/> for reconstruction scenarios.
    /// </summary>
    private sealed class InMemoryWorldState : IProjectionContext, IWorldStateReader
    {
        private readonly Dictionary<string, Dictionary<string, object>> _collections =
            new(StringComparer.Ordinal);

        public InMemoryWorldState(string worldId, CanonicalTick tick)
        {
            WorldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
            CurrentTick = tick;
        }

        public string WorldId { get; }

        public CanonicalTick CurrentTick { get; }

        CanonicalTick IWorldStateReader.Tick => CurrentTick;

        public Task<T?> GetAsync<T>(
            string collection,
            string id,
            CancellationToken cancellationToken = default)
        {
            if (collection is null) throw new ArgumentNullException(nameof(collection));
            if (id is null) throw new ArgumentNullException(nameof(id));

            cancellationToken.ThrowIfCancellationRequested();

            if (_collections.TryGetValue(collection, out var documents) &&
                documents.TryGetValue(id, out var value) &&
                value is T typed)
            {
                return Task.FromResult<T?>(typed);
            }

            return Task.FromResult<T?>(default);
        }

        public Task UpsertAsync<T>(
            string collection,
            T document,
            CancellationToken cancellationToken = default)
        {
            if (collection is null) throw new ArgumentNullException(nameof(collection));
            if (document is null) throw new ArgumentNullException(nameof(document));

            cancellationToken.ThrowIfCancellationRequested();

            var id = GetDocumentId(document);
            if (string.IsNullOrEmpty(id))
            {
                throw new InvalidOperationException(
                    $"Document of type '{typeof(T).FullName}' does not have a readable string Id/Key/_key property.");
            }

            if (!_collections.TryGetValue(collection, out var documents))
            {
                documents = new Dictionary<string, object>(StringComparer.Ordinal);
                _collections[collection] = documents;
            }

            documents[id] = document!;

            return Task.CompletedTask;
        }

        public Task DeleteAsync<T>(
            string collection,
            string id,
            CancellationToken cancellationToken = default)
        {
            if (collection is null) throw new ArgumentNullException(nameof(collection));
            if (id is null) throw new ArgumentNullException(nameof(id));

            cancellationToken.ThrowIfCancellationRequested();

            if (_collections.TryGetValue(collection, out var documents))
            {
                documents.Remove(id);
            }

            return Task.CompletedTask;
        }

        public async IAsyncEnumerable<T> QueryAsync<T>(
            string collection,
            string? filter = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            if (collection is null) throw new ArgumentNullException(nameof(collection));

            cancellationToken.ThrowIfCancellationRequested();

            if (_collections.TryGetValue(collection, out var documents))
            {
                foreach (var value in documents.Values)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (value is T typed)
                    {
                        yield return typed;
                    }

                    await Task.Yield();
                }
            }
        }

        private static string? GetDocumentId(object? document)
        {
            if (document is null)
            {
                return null;
            }

            var type = document.GetType();

            var idProperty = type.GetProperty("Id")
                             ?? type.GetProperty("Key")
                             ?? type.GetProperty("_key");

            if (idProperty is null || idProperty.PropertyType != typeof(string))
            {
                return null;
            }

            var value = idProperty.GetValue(document);
            return value as string;
        }
    }

    private sealed class SnapshotPayload
    {
        public string WorldId { get; set; } = string.Empty;

        public long Tick { get; set; }

        public Dictionary<string, List<SnapshotDocument>> Collections { get; set; } =
            new(StringComparer.Ordinal);
    }

    private sealed class SnapshotDocument
    {
        public string Type { get; set; } = string.Empty;

        public JsonElement Data { get; set; }
    }
}
