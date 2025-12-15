using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.EventSourcing;

namespace SimWorld.Window.Avalonia.Services.InMemory;

public sealed class InMemoryEventStore : SimWorld.Storage.IEventStore
{
    private readonly List<WorldEvent> _events = new();
    private readonly object _lock = new();

    public Task<WorldEvent> AppendAsync(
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

        if (payload is null)
        {
            throw new ArgumentNullException(nameof(payload));
        }

        lock (_lock)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var previousHash = _events
                .Where(e => string.Equals(e.WorldId, worldId, StringComparison.Ordinal)
                            && string.Equals(e.DomainLayer, domainLayer, StringComparison.Ordinal))
                .OrderByDescending(e => e.Tick)
                .ThenByDescending(e => e.RecordedAt)
                .FirstOrDefault()
                ?.Hash;

            var now = DateTimeOffset.UtcNow;
            var evt = new WorldEvent
            {
                Id = Guid.NewGuid().ToString("N"),
                WorldId = worldId,
                SchemaVersion = 1,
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

            var hash = HashComputer.ComputeHash(evt, previousHash);
            evt = evt with { Hash = hash };

            _events.Add(evt);
            return Task.FromResult(evt);
        }
    }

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

        lock (_lock)
        {
            cancellationToken.ThrowIfCancellationRequested();

            IEnumerable<WorldEvent> query = _events.Where(e => string.Equals(e.WorldId, worldId, StringComparison.Ordinal));

            if (fromTick.HasValue)
            {
                query = query.Where(e => e.Tick >= fromTick.Value);
            }

            if (toTick.HasValue)
            {
                query = query.Where(e => e.Tick <= toTick.Value);
            }

            if (!string.IsNullOrWhiteSpace(domainLayer))
            {
                query = query.Where(e => string.Equals(e.DomainLayer, domainLayer, StringComparison.Ordinal));
            }

            if (!string.IsNullOrWhiteSpace(entityType))
            {
                query = query.Where(e => string.Equals(e.EntityType, entityType, StringComparison.Ordinal));
            }

            if (!string.IsNullOrWhiteSpace(entityId))
            {
                query = query.Where(e => string.Equals(e.EntityId, entityId, StringComparison.Ordinal));
            }

            var ordered = query
                .OrderBy(e => e.Tick)
                .ThenBy(e => e.RecordedAt)
                .ToList()
                .AsReadOnly();

            return Task.FromResult<IReadOnlyList<WorldEvent>>(ordered);
        }
    }

    public Task<WorldEvent?> GetLatestEventAsync(string worldId, string? domainLayer = null, CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        lock (_lock)
        {
            cancellationToken.ThrowIfCancellationRequested();

            IEnumerable<WorldEvent> query = _events.Where(e => string.Equals(e.WorldId, worldId, StringComparison.Ordinal));

            if (!string.IsNullOrWhiteSpace(domainLayer))
            {
                query = query.Where(e => string.Equals(e.DomainLayer, domainLayer, StringComparison.Ordinal));
            }

            var latest = query
                .OrderByDescending(e => e.Tick)
                .ThenByDescending(e => e.RecordedAt)
                .FirstOrDefault();

            return Task.FromResult(latest);
        }
    }

    public async Task<bool> VerifyChainAsync(string worldId, string? domainLayer = null, CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        if (!string.IsNullOrWhiteSpace(domainLayer))
        {
            var events = await GetEventsAsync(worldId, domainLayer: domainLayer, cancellationToken: cancellationToken).ConfigureAwait(false);
            return HashChainVerifier.Verify(events, worldId, domainLayer).IsValid;
        }

        var allEvents = await GetEventsAsync(worldId, cancellationToken: cancellationToken).ConfigureAwait(false);
        foreach (var group in allEvents.GroupBy(e => e.DomainLayer, StringComparer.Ordinal))
        {
            var ordered = group
                .OrderBy(e => e.Tick)
                .ThenBy(e => e.RecordedAt)
                .ToList();

            if (!HashChainVerifier.Verify(ordered, worldId, group.Key).IsValid)
            {
                return false;
            }
        }

        return true;
    }

    public Task<IReadOnlyDictionary<string, string>> GetChainHeadsAsync(string worldId, CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        lock (_lock)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var heads = _events
                .Where(e => string.Equals(e.WorldId, worldId, StringComparison.Ordinal))
                .GroupBy(e => e.DomainLayer, StringComparer.Ordinal)
                .Select(g => g
                    .OrderByDescending(e => e.Tick)
                    .ThenByDescending(e => e.RecordedAt)
                    .First())
                .Where(e => !string.IsNullOrWhiteSpace(e.Hash))
                .ToDictionary(e => e.DomainLayer, e => e.Hash, StringComparer.Ordinal);

            return Task.FromResult<IReadOnlyDictionary<string, string>>(heads);
        }
    }

    public Task<IReadOnlyList<SimWorld.Storage.DomainHead>> GetDomainHeadsAsync(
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

        lock (_lock)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var heads = _events
                .Where(e => string.Equals(e.WorldId, worldId, StringComparison.Ordinal)
                            && e.Tick <= canonicalTick)
                .GroupBy(e => e.DomainLayer, StringComparer.Ordinal)
                .Select(g => g
                    .OrderByDescending(e => e.Tick)
                    .ThenByDescending(e => e.RecordedAt)
                    .First())
                .Where(e => !string.IsNullOrWhiteSpace(e.Hash))
                .Select(e => new SimWorld.Storage.DomainHead
                {
                    DomainLayer = e.DomainLayer,
                    HeadHash = e.Hash,
                    HeadTick = e.Tick
                })
                .OrderBy(h => h.DomainLayer, StringComparer.Ordinal)
                .ToList();

            return Task.FromResult<IReadOnlyList<SimWorld.Storage.DomainHead>>(heads);
        }
    }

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

        var leafHashes = new List<byte[]>(chainHeads.Count);
        foreach (var kvp in chainHeads.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            try
            {
                leafHashes.Add(Convert.FromHexString(kvp.Value));
            }
            catch (FormatException)
            {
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

                nextLevel.Add(SHA256.HashData(combined));
            }

            leafHashes = nextLevel;
        }

        return Convert.ToHexString(leafHashes[0]).ToLowerInvariant();
    }

    public async Task<WorldEvent> CreateGenesisAsync(string worldId, ulong seed, JsonDocument parameters, CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        lock (_lock)
        {
            if (_events.Any(e => string.Equals(e.WorldId, worldId, StringComparison.Ordinal) && string.Equals(e.EventType, "Genesis", StringComparison.Ordinal)))
            {
                throw new InvalidOperationException($"Genesis event already exists for world '{worldId}'.");
            }
        }

        return await AppendAsync(
            worldId: worldId,
            eventType: "Genesis",
            domainLayer: "World",
            entityType: "World",
            entityId: worldId,
            payload: parameters,
            tick: 0,
            causalEventId: null,
            causalChainId: null,
            description: "Genesis event",
            significanceScore: 10,
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }
}
