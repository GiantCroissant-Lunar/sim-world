using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SimWorld.Abstractions;
using SimWorld.Storage;
using SimWorld.Storage.Provider.RocksDb.Infrastructure;

namespace SimWorld.Storage.Provider.RocksDb.Events;

/// <summary>
/// LMDB-backed implementation of IEventStore for sim-world.
/// Implements RFC-026 §10 event store design with hash-chained events.
/// </summary>
public sealed class LmdbEventStore : IEventStore, IDisposable
{
    private readonly IKeyValueStore _store;
    private readonly ILogger<LmdbEventStore>? _logger;
    private readonly string _worldId;
    private readonly SemaphoreSlim _appendLock = new(1, 1);
    private bool _disposed;

    // JSON serialization options for deterministic output
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    /// <summary>
    /// Creates a new LMDB-backed event store for a specific world.
    /// </summary>
    /// <param name="store">Underlying key-value store.</param>
    /// <param name="worldId">World identifier this store manages.</param>
    /// <param name="logger">Optional logger.</param>
    public LmdbEventStore(
        IKeyValueStore store,
        string worldId,
        ILogger<LmdbEventStore>? logger = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<WorldEvent> AppendAsync(
        string worldId,
        string eventType,
        string domainLayer,
        string entityType,
        string entityId,
        JsonDocument payload,
        long tick,
        string? causalEventId = null,
        string? causalChainId = null,
        string? description = null,
        int? significanceScore = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ValidateWorldId(worldId);

        await _appendLock.WaitAsync(cancellationToken);
        try
        {
            // Get previous hash for this domain layer
            var head = GetChainHead(domainLayer);
            var previousHash = head?.Hash;
            var nextSeq = (head?.Seq ?? 0) + 1;

            // Enforce tick monotonicity - new events must have tick >= current head tick
            // This maintains parity with InMemory/ArangoDB where GetLatestEventAsync
            // semantics assume ticks always move forward
            if (head != null && tick < head.Tick)
            {
                throw new InvalidOperationException(
                    $"Tick monotonicity violation: cannot append event at tick {tick} " +
                    $"when domain layer '{domainLayer}' head is at tick {head.Tick}. " +
                    $"Events must be appended in non-decreasing tick order.");
            }

            var eventId = Guid.NewGuid().ToString("N");
            var recordedAt = DateTimeOffset.UtcNow;

            // Create event with temporary hash
            var evt = new WorldEvent
            {
                Id = eventId,
                WorldId = worldId,
                SchemaVersion = 1,
                Tick = tick,
                RecordedAt = recordedAt,
                EventType = eventType,
                DomainLayer = domainLayer,
                EntityType = entityType,
                EntityId = entityId,
                Payload = payload,
                PreviousHash = previousHash,
                Hash = "", // Will be computed
                CausalEventId = causalEventId,
                CausalChainId = causalChainId,
                Description = description,
                SignificanceScore = significanceScore
            };

            // Compute hash
            var hash = ComputeEventHash(evt, previousHash);
            evt = evt with { Hash = hash };

            // Persist atomically
            using var batch = _store.CreateWriteBatch();

            // Store event record
            var eventKey = EventKeySchema.EventRecordKey(domainLayer, tick, nextSeq);
            var eventRecord = new StoredEventRecord(evt, nextSeq);
            var eventBytes = JsonSerializer.SerializeToUtf8Bytes(eventRecord, SerializerOptions);
            batch.Put(eventKey, eventBytes);

            // Update chain head - track max tick for GetLatestEventAsync semantics
            var headKey = EventKeySchema.ChainHeadKey(domainLayer);
            var newHead = new ChainHead(tick, nextSeq, eventId, hash);
            var headBytes = JsonSerializer.SerializeToUtf8Bytes(newHead, SerializerOptions);
            batch.Put(headKey, headBytes);

            _store.Write(batch);

            _logger?.LogDebug("Appended event {EventId} to {DomainLayer} at tick {Tick}", eventId, domainLayer, tick);
            return evt;
        }
        finally
        {
            _appendLock.Release();
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<WorldEvent>> GetEventsAsync(
        string worldId,
        long? fromTick = null,
        long? toTick = null,
        string? domainLayer = null,
        string? entityType = null,
        string? entityId = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ValidateWorldId(worldId);

        var results = new List<WorldEvent>();

        if (domainLayer != null)
        {
            // Scan specific domain layer
            ScanDomainEvents(domainLayer, fromTick, toTick, entityType, entityId, results);
        }
        else
        {
            // Scan all domain layers
            foreach (var layer in GetAllDomainLayers())
            {
                ScanDomainEvents(layer, fromTick, toTick, entityType, entityId, results);
            }
        }

        // Sort by tick, then by recorded time
        results.Sort((a, b) =>
        {
            var tickCompare = a.Tick.CompareTo(b.Tick);
            if (tickCompare != 0) return tickCompare;
            return a.RecordedAt.CompareTo(b.RecordedAt);
        });

        return Task.FromResult<IReadOnlyList<WorldEvent>>(results);
    }

    /// <inheritdoc />
    public Task<WorldEvent?> GetLatestEventAsync(
        string worldId,
        string? domainLayer = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ValidateWorldId(worldId);

        if (domainLayer != null)
        {
            var head = GetChainHead(domainLayer);
            if (head != null)
            {
                return Task.FromResult<WorldEvent?>(GetEventByKey(domainLayer, head.Tick, head.Seq));
            }
            return Task.FromResult<WorldEvent?>(null);
        }

        // Find latest across all domain layers
        WorldEvent? latest = null;
        foreach (var layer in GetAllDomainLayers())
        {
            var head = GetChainHead(layer);
            if (head != null)
            {
                var evt = GetEventByKey(layer, head.Tick, head.Seq);
                if (evt != null && (latest == null || evt.Tick > latest.Tick ||
                    (evt.Tick == latest.Tick && evt.RecordedAt > latest.RecordedAt)))
                {
                    latest = evt;
                }
            }
        }

        return Task.FromResult(latest);
    }

    /// <inheritdoc />
    public Task<bool> VerifyChainAsync(
        string worldId,
        string? domainLayer = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ValidateWorldId(worldId);

        var layers = domainLayer != null
            ? new[] { domainLayer }
            : GetAllDomainLayers().ToArray();

        foreach (var layer in layers)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var events = new List<WorldEvent>();
            ScanDomainEvents(layer, null, null, null, null, events);
            events.Sort((a, b) =>
            {
                var tickCompare = a.Tick.CompareTo(b.Tick);
                if (tickCompare != 0) return tickCompare;
                return a.RecordedAt.CompareTo(b.RecordedAt);
            });

            string? expectedPrevHash = null;
            foreach (var evt in events)
            {
                if (evt.PreviousHash != expectedPrevHash)
                {
                    _logger?.LogWarning("Chain verification failed for {DomainLayer}: expected previous hash {Expected}, got {Actual}",
                        layer, expectedPrevHash, evt.PreviousHash);
                    return Task.FromResult(false);
                }

                var computedHash = ComputeEventHash(evt, evt.PreviousHash);
                if (evt.Hash != computedHash)
                {
                    _logger?.LogWarning("Chain verification failed for {DomainLayer}: hash mismatch on event {EventId}",
                        layer, evt.Id);
                    return Task.FromResult(false);
                }

                expectedPrevHash = evt.Hash;
            }
        }

        return Task.FromResult(true);
    }

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<string, string>> GetChainHeadsAsync(
        string worldId,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ValidateWorldId(worldId);

        var heads = new Dictionary<string, string>();
        foreach (var layer in GetAllDomainLayers())
        {
            var head = GetChainHead(layer);
            if (head != null)
            {
                heads[layer] = head.Hash;
            }
        }

        return Task.FromResult<IReadOnlyDictionary<string, string>>(heads);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<DomainHead>> GetDomainHeadsAsync(
        string worldId,
        long canonicalTick,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ValidateWorldId(worldId);

        var domainHeads = new List<DomainHead>();
        foreach (var layer in GetAllDomainLayers())
        {
            // Find the latest event at or before the canonical tick
            var events = new List<WorldEvent>();
            ScanDomainEvents(layer, null, canonicalTick, null, null, events);

            if (events.Count > 0)
            {
                events.Sort((a, b) =>
                {
                    var tickCompare = b.Tick.CompareTo(a.Tick); // Descending
                    if (tickCompare != 0) return tickCompare;
                    return b.RecordedAt.CompareTo(a.RecordedAt);
                });

                var latest = events[0];
                domainHeads.Add(new DomainHead
                {
                    DomainLayer = layer,
                    HeadHash = latest.Hash,
                    HeadTick = latest.Tick
                });
            }
        }

        return Task.FromResult<IReadOnlyList<DomainHead>>(domainHeads);
    }

    /// <inheritdoc />
    public async Task<string> ComputeWorldHashAsync(
        string worldId,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ValidateWorldId(worldId);

        var heads = await GetChainHeadsAsync(worldId, cancellationToken);
        if (heads.Count == 0)
        {
            return string.Empty;
        }

        // Use Merkle-tree style hashing for parity with InMemory/ArangoDB
        var leafHashes = new List<byte[]>(heads.Count);
        foreach (var kvp in heads.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            try
            {
                leafHashes.Add(Convert.FromHexString(kvp.Value));
            }
            catch (FormatException)
            {
                // Skip invalid hashes
            }
        }

        if (leafHashes.Count == 0)
        {
            return string.Empty;
        }

        // Build Merkle tree root
        while (leafHashes.Count > 1)
        {
            var nextLevel = new List<byte[]>((leafHashes.Count + 1) / 2);

            for (var i = 0; i < leafHashes.Count; i += 2)
            {
                var left = leafHashes[i];
                var right = i + 1 < leafHashes.Count ? leafHashes[i + 1] : left;

                var combined = new byte[left.Length + right.Length];
                Buffer.BlockCopy(left, 0, combined, 0, left.Length);
                Buffer.BlockCopy(right, 0, combined, left.Length, right.Length);

                nextLevel.Add(SHA256.HashData(combined));
            }

            leafHashes = nextLevel;
        }

        return Convert.ToHexString(leafHashes[0]).ToLowerInvariant();
    }

    /// <inheritdoc />
    public async Task<WorldEvent> CreateGenesisAsync(
        string worldId,
        ulong seed,
        JsonDocument parameters,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ValidateWorldId(worldId);

        await _appendLock.WaitAsync(cancellationToken);
        try
        {
            // Check if genesis already exists (under lock for atomicity)
            var genesisKey = EventKeySchema.GetGenesisKey();
            if (_store.TryGet(genesisKey, out _))
            {
                throw new InvalidOperationException($"Genesis event already exists for world {worldId}");
            }

            // Get previous hash for World domain layer
            const string domainLayer = "World";
            var head = GetChainHead(domainLayer);
            var previousHash = head?.Hash;
            var nextSeq = (head?.Seq ?? 0) + 1;

            var eventId = Guid.NewGuid().ToString("N");
            var recordedAt = DateTimeOffset.UtcNow;

            // Create genesis payload
            var genesisPayload = JsonDocument.Parse(JsonSerializer.Serialize(new
            {
                seed = seed,
                parameters = parameters
            }));

            // Create event with temporary hash
            var evt = new WorldEvent
            {
                Id = eventId,
                WorldId = worldId,
                SchemaVersion = 1,
                Tick = 0,
                RecordedAt = recordedAt,
                EventType = "Genesis",
                DomainLayer = domainLayer,
                EntityType = "World",
                EntityId = worldId,
                Payload = genesisPayload,
                PreviousHash = previousHash,
                Hash = "", // Will be computed
                CausalEventId = null,
                CausalChainId = null,
                Description = null,
                SignificanceScore = null
            };

            // Compute hash
            var hash = ComputeEventHash(evt, previousHash);
            evt = evt with { Hash = hash };

            // Persist EVERYTHING atomically in single batch
            using var batch = _store.CreateWriteBatch();

            // Store event record
            var eventKey = EventKeySchema.EventRecordKey(domainLayer, 0, nextSeq);
            var eventRecord = new StoredEventRecord(evt, nextSeq);
            var eventBytes = JsonSerializer.SerializeToUtf8Bytes(eventRecord, SerializerOptions);
            batch.Put(eventKey, eventBytes);

            // Update chain head
            var headKey = EventKeySchema.ChainHeadKey(domainLayer);
            var newHead = new ChainHead(0, nextSeq, eventId, hash);
            var headBytes = JsonSerializer.SerializeToUtf8Bytes(newHead, SerializerOptions);
            batch.Put(headKey, headBytes);

            // Mark genesis (in same batch for atomicity)
            batch.Put(genesisKey, Encoding.UTF8.GetBytes(eventId));

            _store.Write(batch);

            _logger?.LogInformation("Created genesis event {EventId} for world {WorldId}", eventId, worldId);
            return evt;
        }
        finally
        {
            _appendLock.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _appendLock.Dispose();
        // Note: We don't own _store, so we don't dispose it
        _logger?.LogDebug("LMDB event store disposed");
    }

    private void ValidateWorldId(string worldId)
    {
        if (worldId != _worldId)
        {
            throw new ArgumentException($"World ID mismatch: expected {_worldId}, got {worldId}", nameof(worldId));
        }
    }

    private ChainHead? GetChainHead(string domainLayer)
    {
        var headKey = EventKeySchema.ChainHeadKey(domainLayer);
        if (_store.TryGet(headKey, out var value))
        {
            return JsonSerializer.Deserialize<ChainHead>(value, SerializerOptions);
        }
        return null;
    }

    private WorldEvent? GetEventByKey(string domainLayer, long tick, long seq)
    {
        var key = EventKeySchema.EventRecordKey(domainLayer, tick, seq);
        if (_store.TryGet(key, out var value))
        {
            var record = JsonSerializer.Deserialize<StoredEventRecord>(value, SerializerOptions);
            return record?.Event;
        }
        return null;
    }

    private IEnumerable<string> GetAllDomainLayers()
    {
        var prefix = Encoding.UTF8.GetBytes("H:");
        using var iterator = _store.CreateIterator();
        iterator.Seek(prefix);

        while (iterator.Valid && EventKeySchema.StartsWith(iterator.Key, prefix))
        {
            yield return EventKeySchema.ParseChainHeadDomain(iterator.Key);
            iterator.Next();
        }
    }

    private void ScanDomainEvents(
        string domainLayer,
        long? fromTick,
        long? toTick,
        string? entityType,
        string? entityId,
        List<WorldEvent> results)
    {
        byte[] prefix;
        if (fromTick.HasValue)
        {
            prefix = EventKeySchema.EventDomainTickPrefix(domainLayer, fromTick.Value);
        }
        else
        {
            prefix = EventKeySchema.EventDomainPrefix(domainLayer);
        }

        using var iterator = _store.CreateIterator();
        iterator.Seek(prefix);

        var domainPrefix = EventKeySchema.EventDomainPrefix(domainLayer);
        var domainLayerLength = Encoding.UTF8.GetByteCount(domainLayer);

        while (iterator.Valid && EventKeySchema.StartsWith(iterator.Key, domainPrefix))
        {
            // Check tick bounds
            var tick = EventKeySchema.ParseTick(iterator.Key, domainLayerLength);
            if (toTick.HasValue && tick > toTick.Value)
            {
                break; // Past the end
            }

            var record = JsonSerializer.Deserialize<StoredEventRecord>(iterator.Value.ToArray(), SerializerOptions);
            if (record?.Event != null)
            {
                var evt = record.Event;

                // Apply filters
                var matches = true;
                if (entityType != null && evt.EntityType != entityType)
                    matches = false;
                if (entityId != null && evt.EntityId != entityId)
                    matches = false;

                if (matches)
                {
                    results.Add(evt);
                }
            }

            iterator.Next();
        }
    }

    private static string ComputeEventHash(WorldEvent evt, string? previousHash)
    {
        // Use the same canonical hash computation as the main EventSourcing module
        return global::Plate.TimeDete.Traceability.HashChain.CanonicalJsonHashComputer.ComputeHash(
            schemaVersion: evt.SchemaVersion,
            tick: evt.Tick,
            eventType: evt.EventType,
            domainLayer: evt.DomainLayer,
            entityType: evt.EntityType,
            entityId: evt.EntityId,
            payload: evt.Payload,
            previousHash: previousHash);
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(LmdbEventStore));
        }
    }

    // Internal storage records
    private sealed record ChainHead(long Tick, long Seq, string EventId, string Hash);
    private sealed record StoredEventRecord(WorldEvent Event, long Seq);
}
