using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Abstractions;
using SimWorld.Events.Versioning;
using SimWorld.EventSourcing;
using SimWorld.Storage;

namespace SimWorld.Storage.ArangoDB.Repositories;

/// <summary>
/// ArangoDB-backed implementation of <see cref="SimWorld.Storage.IEventStore"/> that
/// persists <see cref="WorldEvent"/> documents in the <c>events</c> collection using
/// <see cref="ArangoWorldEventDocument"/> as the stored representation.
/// </summary>
public sealed class ArangoEventStore : IEventStore, IDisposable
{
    private readonly IArangoDatabase _database;
    private readonly SemaphoreSlim _appendSemaphore = new(1, 1);
    private readonly IEventVersionProvider? _versionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="ArangoEventStore"/> class.
    /// </summary>
    /// <param name="database">The ArangoDB database instance to use for all operations.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="database"/> is <c>null</c>.</exception>
    public ArangoEventStore(IArangoDatabase database)
        : this(database, null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ArangoEventStore"/> class with versioning support.
    /// </summary>
    /// <param name="database">The ArangoDB database instance to use for all operations.</param>
    /// <param name="versionProvider">Optional provider for schema version assignment.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="database"/> is <c>null</c>.</exception>
    public ArangoEventStore(IArangoDatabase database, IEventVersionProvider? versionProvider)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
        _versionProvider = versionProvider;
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
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        if (eventType is null)
        {
            throw new ArgumentNullException(nameof(eventType));
        }

        if (domainLayer is null)
        {
            throw new ArgumentNullException(nameof(domainLayer));
        }

        if (entityType is null)
        {
            throw new ArgumentNullException(nameof(entityType));
        }

        if (entityId is null)
        {
            throw new ArgumentNullException(nameof(entityId));
        }

        await _appendSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Determine previous hash for this (worldId, domainLayer) chain
            var lastDocument = await Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                return _database.Query<ArangoWorldEventDocument>()
                    .Where(e => e.WorldId == worldId && e.DomainLayer == domainLayer)
                    .OrderByDescending(e => e.Tick)
                    .ThenByDescending(e => e.RecordedAt)
                    .FirstOrDefault();
            }, cancellationToken).ConfigureAwait(false);

            var previousHash = lastDocument?.Hash;

            // Use version provider if available, otherwise default to version 1
            var schemaVersion = _versionProvider?.GetCurrentVersion(eventType) ?? 1;

            var now = DateTimeOffset.UtcNow;
            var @event = new WorldEvent
            {
                Id = Guid.NewGuid().ToString("N"),
                WorldId = worldId,
                SchemaVersion = schemaVersion,
                Tick = tick,
                RecordedAt = now,
                EventType = eventType,
                DomainLayer = domainLayer,
                EntityType = entityType,
                EntityId = entityId,
                Payload = payload,
                PreviousHash = previousHash,
                Hash = string.Empty,
                CausalEventId = causalEventId,
                CausalChainId = causalChainId,
                Description = description,
                SignificanceScore = significanceScore
            };

            var hash = HashComputer.ComputeHash(@event, previousHash);
            @event = @event with { Hash = hash };

            await Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                var document = ToDocument(@event);
                _database.Insert<ArangoWorldEventDocument>(document);
            }, cancellationToken).ConfigureAwait(false);

            return @event;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to append world event to ArangoDB.", ex);
        }
        finally
        {
            _appendSemaphore.Release();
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
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        return Task.Run<IReadOnlyList<WorldEvent>>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            IQueryable<ArangoWorldEventDocument> query = _database.Query<ArangoWorldEventDocument>();

            query = query.Where(e => e.WorldId == worldId);

            if (fromTick.HasValue)
            {
                var from = fromTick.Value;
                query = query.Where(e => e.Tick >= from);
            }

            if (toTick.HasValue)
            {
                var to = toTick.Value;
                query = query.Where(e => e.Tick <= to);
            }

            if (!string.IsNullOrWhiteSpace(domainLayer))
            {
                query = query.Where(e => e.DomainLayer == domainLayer);
            }

            if (!string.IsNullOrWhiteSpace(entityType))
            {
                query = query.Where(e => e.EntityType == entityType);
            }

            if (!string.IsNullOrWhiteSpace(entityId))
            {
                query = query.Where(e => e.EntityId == entityId);
            }

            query = query.OrderBy(e => e.Tick).ThenBy(e => e.RecordedAt);

            var documents = query.ToList();
            var result = new List<WorldEvent>(documents.Count);
            foreach (var document in documents)
            {
                result.Add(ToDomain(document));
            }

            return (IReadOnlyList<WorldEvent>)result;
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<WorldEvent?> GetLatestEventAsync(
        string worldId,
        string? domainLayer = null,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        return Task.Run<WorldEvent?>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            var query = _database.Query<ArangoWorldEventDocument>()
                .Where(e => e.WorldId == worldId);

            if (!string.IsNullOrWhiteSpace(domainLayer))
            {
                query = query.Where(e => e.DomainLayer == domainLayer);
            }

            query = query
                .OrderByDescending(e => e.Tick)
                .ThenByDescending(e => e.RecordedAt);

            var document = query.FirstOrDefault();
            return document is null ? null : ToDomain(document);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> VerifyChainAsync(
        string worldId,
        string? domainLayer = null,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        if (!string.IsNullOrWhiteSpace(domainLayer))
        {
            var domainEvents = await GetEventsAsync(
                worldId,
                domainLayer: domainLayer,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            var domainResult = HashChainVerifier.Verify(domainEvents, worldId, domainLayer);
            return domainResult.IsValid;
        }

        // No domain layer specified: verify all domain chains independently.
        var allEvents = await GetEventsAsync(worldId, cancellationToken: cancellationToken).ConfigureAwait(false);

        var groups = allEvents
            .GroupBy(e => e.DomainLayer, StringComparer.Ordinal);

        foreach (var group in groups)
        {
            var ordered = group
                .OrderBy(e => e.Tick)
                .ThenBy(e => e.RecordedAt)
                .ToList();

            var groupDomainLayer = group.Key;
            if (string.IsNullOrWhiteSpace(groupDomainLayer))
            {
                return false;
            }

            var result = HashChainVerifier.Verify(ordered, worldId, groupDomainLayer);
            if (!result.IsValid)
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc />
    public async Task<WorldEvent> CreateGenesisAsync(
        string worldId,
        ulong seed,
        JsonDocument parameters,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        await _appendSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Ensure no existing genesis event for this world
            var existingGenesis = await Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                var query = _database.Query<ArangoWorldEventDocument>()
                    .Where(e => e.WorldId == worldId && e.EventType == "Genesis")
                    .Take(1);

                return query.ToList();
            }, cancellationToken).ConfigureAwait(false);

            if (existingGenesis.Count > 0)
            {
                throw new InvalidOperationException($"Genesis event already exists for world '{worldId}'.");
            }

            var now = DateTimeOffset.UtcNow;

            // Use version provider if available, otherwise default to version 1
            var schemaVersion = _versionProvider?.GetCurrentVersion("Genesis") ?? 1;

            // For genesis, we record the provided parameters as the payload. The
            // seed is carried in the parameters document by convention.
            var genesisEvent = new WorldEvent
            {
                Id = Guid.NewGuid().ToString("N"),
                WorldId = worldId,
                SchemaVersion = schemaVersion,
                Tick = 0,
                RecordedAt = now,
                EventType = "Genesis",
                DomainLayer = "World",
                EntityType = "World",
                EntityId = worldId,
                Payload = parameters,
                PreviousHash = null,
                Hash = string.Empty,
                CausalEventId = null,
                CausalChainId = null,
                Description = "Genesis event",
                SignificanceScore = 10
            };

            var hash = HashComputer.ComputeHash(genesisEvent, null);
            genesisEvent = genesisEvent with { Hash = hash };

            await Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                var document = ToDocument(genesisEvent);
                _database.Insert<ArangoWorldEventDocument>(document);
            }, cancellationToken).ConfigureAwait(false);

            return genesisEvent;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to create genesis event for world '{worldId}'.", ex);
        }
        finally
        {
            _appendSemaphore.Release();
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<string, string>> GetChainHeadsAsync(
        string worldId,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        return Task.Run<IReadOnlyDictionary<string, string>>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            var events = _database.Query<ArangoWorldEventDocument>()
                .Where(e => e.WorldId == worldId)
                .ToList();

            if (events.Count == 0)
            {
                return new Dictionary<string, string>();
            }

            var chainHeads = events
                .GroupBy(e => e.DomainLayer, StringComparer.Ordinal)
                .Select(g => g
                    .OrderByDescending(e => e.Tick)
                    .ThenByDescending(e => e.RecordedAt)
                    .First())
                .Where(e => !string.IsNullOrWhiteSpace(e.DomainLayer) && !string.IsNullOrWhiteSpace(e.Hash))
                .ToDictionary(
                    e => e.DomainLayer,
                    e => e.Hash,
                    StringComparer.Ordinal);

            return chainHeads;
        }, cancellationToken);
    }

    public Task<IReadOnlyList<DomainHead>> GetDomainHeadsAsync(
        string worldId,
        long canonicalTick,
        CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        if (canonicalTick < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(canonicalTick), "Canonical tick must be non-negative.");
        }

        return Task.Run<IReadOnlyList<DomainHead>>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            var events = _database.Query<ArangoWorldEventDocument>()
                .Where(e => e.WorldId == worldId && e.Tick <= canonicalTick)
                .ToList();

            if (events.Count == 0)
            {
                return (IReadOnlyList<DomainHead>)Array.Empty<DomainHead>();
            }

            var heads = events
                .GroupBy(e => e.DomainLayer, StringComparer.Ordinal)
                .Select(g => g
                    .OrderByDescending(e => e.Tick)
                    .ThenByDescending(e => e.RecordedAt)
                    .First())
                .Where(e => !string.IsNullOrWhiteSpace(e.DomainLayer) && !string.IsNullOrWhiteSpace(e.Hash))
                .Select(e => new DomainHead
                {
                    DomainLayer = e.DomainLayer,
                    HeadHash = e.Hash,
                    HeadTick = e.Tick
                })
                .OrderBy(h => h.DomainLayer, StringComparer.Ordinal)
                .ToList();

            return (IReadOnlyList<DomainHead>)heads;
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<string> ComputeWorldHashAsync(string worldId, CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        var chainHeads = await GetChainHeadsAsync(worldId, cancellationToken).ConfigureAwait(false);

        if (chainHeads.Count == 0)
        {
            return string.Empty;
        }

        // Build Merkle-style root from chain head hashes, sorted by domain name.
        var leafHashes = new List<byte[]>(chainHeads.Count);
        foreach (var kvp in chainHeads.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            try
            {
                var bytes = Convert.FromHexString(kvp.Value);
                leafHashes.Add(bytes);
            }
            catch (FormatException)
            {
                // Skip invalid hashes when computing the root; callers can
                // use VerifyChainAsync to detect corrupted chains.
            }
        }

        if (leafHashes.Count == 0)
        {
            return string.Empty;
        }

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

                var root = SHA256.HashData(combined);
                nextLevel.Add(root);
            }

            leafHashes = nextLevel;
        }

        return Convert.ToHexString(leafHashes[0]).ToLowerInvariant();
    }

    private static ArangoWorldEventDocument ToDocument(WorldEvent @event)
    {
        if (@event is null)
        {
            throw new ArgumentNullException(nameof(@event));
        }

        return new ArangoWorldEventDocument
        {
            Id = @event.Id,
            WorldId = @event.WorldId,
            SchemaVersion = @event.SchemaVersion,
            Tick = @event.Tick,
            RecordedAt = @event.RecordedAt,
            EventType = @event.EventType,
            DomainLayer = @event.DomainLayer,
            EntityType = @event.EntityType,
            EntityId = @event.EntityId,
            Payload = @event.Payload.RootElement.GetRawText(),
            PreviousHash = @event.PreviousHash,
            Hash = @event.Hash,
            CausalEventId = @event.CausalEventId,
            CausalChainId = @event.CausalChainId,
            Description = @event.Description,
            SignificanceScore = @event.SignificanceScore
        };
    }

    private static WorldEvent ToDomain(ArangoWorldEventDocument document)
    {
        if (document is null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        return new WorldEvent
        {
            Id = document.Id,
            WorldId = document.WorldId,
            SchemaVersion = document.SchemaVersion,
            Tick = document.Tick,
            RecordedAt = document.RecordedAt,
            EventType = document.EventType,
            DomainLayer = document.DomainLayer,
            EntityType = document.EntityType,
            EntityId = document.EntityId,
            Payload = JsonDocument.Parse(document.Payload),
            PreviousHash = document.PreviousHash,
            Hash = document.Hash,
            CausalEventId = document.CausalEventId,
            CausalChainId = document.CausalChainId,
            Description = document.Description,
            SignificanceScore = document.SignificanceScore
        };
    }

    public void Dispose()
    {
        _appendSemaphore.Dispose();
    }
}
