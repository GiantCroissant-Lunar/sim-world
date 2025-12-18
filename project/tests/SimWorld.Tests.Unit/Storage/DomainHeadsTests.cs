using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Events;
using SimWorld.Abstractions;
using SimWorld.EventSourcing;
using SimWorld.Storage;
using IEventStore = SimWorld.Storage.IEventStore;
using Xunit;

namespace SimWorld.Tests.Unit.Storage;

public sealed class DomainHeadsTests
{
    private sealed class InMemoryEventStore : IEventStore, IDisposable
    {
        private readonly System.Collections.Generic.List<WorldEvent> _events = new();
        private readonly SemaphoreSlim _appendSemaphore = new(1, 1);

        public void Dispose()
        {
            _appendSemaphore.Dispose();
        }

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
            if (worldId is null) throw new ArgumentNullException(nameof(worldId));
            if (eventType is null) throw new ArgumentNullException(nameof(eventType));
            if (domainLayer is null) throw new ArgumentNullException(nameof(domainLayer));
            if (entityType is null) throw new ArgumentNullException(nameof(entityType));
            if (entityId is null) throw new ArgumentNullException(nameof(entityId));
            if (payload is null) throw new ArgumentNullException(nameof(payload));

            await _appendSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var previousHash = _events
                    .Where(e => e.WorldId == worldId && e.DomainLayer == domainLayer)
                    .OrderByDescending(e => e.Tick)
                    .ThenByDescending(e => e.RecordedAt)
                    .Select(e => e.Hash)
                    .FirstOrDefault();

                var now = DateTimeOffset.UtcNow;
                var @event = new WorldEvent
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

                var hash = HashComputer.ComputeHash(@event, previousHash);
                @event = @event with { Hash = hash };

                _events.Add(@event);
                return @event;
            }
            finally
            {
                _appendSemaphore.Release();
            }
        }

        public Task<System.Collections.Generic.IReadOnlyList<WorldEvent>> GetEventsAsync(
            string worldId,
            long? fromTick = null,
            long? toTick = null,
            string? domainLayer = null,
            string? entityType = null,
            string? entityId = null,
            CancellationToken cancellationToken = default)
        {
            if (worldId is null) throw new ArgumentNullException(nameof(worldId));

            cancellationToken.ThrowIfCancellationRequested();

            var query = _events.Where(e => e.WorldId == worldId);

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

            var result = query
                .OrderBy(e => e.Tick)
                .ThenBy(e => e.RecordedAt)
                .ToList()
                .AsReadOnly();

            return Task.FromResult<System.Collections.Generic.IReadOnlyList<WorldEvent>>(result);
        }

        public Task<WorldEvent?> GetLatestEventAsync(string worldId, string? domainLayer = null, CancellationToken cancellationToken = default)
        {
            if (worldId is null) throw new ArgumentNullException(nameof(worldId));

            cancellationToken.ThrowIfCancellationRequested();

            var query = _events.Where(e => e.WorldId == worldId);
            if (!string.IsNullOrWhiteSpace(domainLayer))
            {
                query = query.Where(e => e.DomainLayer == domainLayer);
            }

            var latest = query
                .OrderByDescending(e => e.Tick)
                .ThenByDescending(e => e.RecordedAt)
                .FirstOrDefault();

            return Task.FromResult(latest);
        }

        public async Task<bool> VerifyChainAsync(string worldId, string? domainLayer = null, CancellationToken cancellationToken = default)
        {
            if (worldId is null) throw new ArgumentNullException(nameof(worldId));

            if (!string.IsNullOrWhiteSpace(domainLayer))
            {
                var domainEvents = await GetEventsAsync(worldId, domainLayer: domainLayer, cancellationToken: cancellationToken)
                    .ConfigureAwait(false);

                return HashChainVerifier.Verify(domainEvents, worldId, domainLayer).IsValid;
            }

            var allEvents = await GetEventsAsync(worldId, cancellationToken: cancellationToken).ConfigureAwait(false);
            var groups = allEvents.GroupBy(e => e.DomainLayer, StringComparer.Ordinal);

            foreach (var group in groups)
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

        public Task<System.Collections.Generic.IReadOnlyDictionary<string, string>> GetChainHeadsAsync(string worldId, CancellationToken cancellationToken = default)
        {
            if (worldId is null) throw new ArgumentNullException(nameof(worldId));

            cancellationToken.ThrowIfCancellationRequested();

            var events = _events.Where(e => e.WorldId == worldId).ToList();
            if (events.Count == 0)
            {
                return Task.FromResult<System.Collections.Generic.IReadOnlyDictionary<string, string>>(new System.Collections.Generic.Dictionary<string, string>());
            }

            var heads = events
                .GroupBy(e => e.DomainLayer, StringComparer.Ordinal)
                .Select(g => g
                    .OrderByDescending(e => e.Tick)
                    .ThenByDescending(e => e.RecordedAt)
                    .First())
                .Where(e => !string.IsNullOrWhiteSpace(e.Hash))
                .ToDictionary(e => e.DomainLayer, e => e.Hash, StringComparer.Ordinal);

            return Task.FromResult<System.Collections.Generic.IReadOnlyDictionary<string, string>>(heads);
        }

        public Task<System.Collections.Generic.IReadOnlyList<DomainHead>> GetDomainHeadsAsync(string worldId, long canonicalTick, CancellationToken cancellationToken = default)
        {
            if (worldId is null) throw new ArgumentNullException(nameof(worldId));
            if (canonicalTick < 0) throw new ArgumentOutOfRangeException(nameof(canonicalTick), "Canonical tick must be non-negative.");

            cancellationToken.ThrowIfCancellationRequested();

            var events = _events
                .Where(e => e.WorldId == worldId && e.Tick <= canonicalTick)
                .ToList();

            if (events.Count == 0)
            {
                return Task.FromResult<System.Collections.Generic.IReadOnlyList<DomainHead>>(Array.Empty<DomainHead>());
            }

            var heads = events
                .GroupBy(e => e.DomainLayer, StringComparer.Ordinal)
                .Select(g => g
                    .OrderByDescending(e => e.Tick)
                    .ThenByDescending(e => e.RecordedAt)
                    .First())
                .Where(e => !string.IsNullOrWhiteSpace(e.Hash))
                .Select(e => new DomainHead { DomainLayer = e.DomainLayer, HeadHash = e.Hash, HeadTick = e.Tick })
                .OrderBy(h => h.DomainLayer, StringComparer.Ordinal)
                .ToList();

            return Task.FromResult<System.Collections.Generic.IReadOnlyList<DomainHead>>(heads);
        }

        public async Task<string> ComputeWorldHashAsync(string worldId, CancellationToken cancellationToken = default)
        {
            if (worldId is null) throw new ArgumentNullException(nameof(worldId));

            var chainHeads = await GetChainHeadsAsync(worldId, cancellationToken).ConfigureAwait(false);
            if (chainHeads.Count == 0)
            {
                return string.Empty;
            }

            var leafHashes = new System.Collections.Generic.List<byte[]>(chainHeads.Count);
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
                var nextLevel = new System.Collections.Generic.List<byte[]>((leafHashes.Count + 1) / 2);
                for (var i = 0; i < leafHashes.Count; i += 2)
                {
                    var left = leafHashes[i];
                    var right = i + 1 < leafHashes.Count ? leafHashes[i + 1] : left;

                    var combined = new byte[left.Length + right.Length];
                    Buffer.BlockCopy(left, 0, combined, 0, left.Length);
                    Buffer.BlockCopy(right, 0, combined, left.Length, right.Length);

                    nextLevel.Add(System.Security.Cryptography.SHA256.HashData(combined));
                }

                leafHashes = nextLevel;
            }

            return Convert.ToHexString(leafHashes[0]).ToLowerInvariant();
        }

        public async Task<WorldEvent> CreateGenesisAsync(string worldId, ulong seed, JsonDocument parameters, CancellationToken cancellationToken = default)
        {
            if (worldId is null) throw new ArgumentNullException(nameof(worldId));
            if (parameters is null) throw new ArgumentNullException(nameof(parameters));

            var alreadyExists = _events.Any(e => e.WorldId == worldId && e.EventType == "Genesis");
            if (alreadyExists)
            {
                throw new InvalidOperationException($"Genesis event already exists for world '{worldId}'.");
            }

            return await AppendAsync(
                worldId: worldId,
                eventType: "Genesis",
                domainLayer: "World",
                entityType: "World",
                entityId: worldId,
                payload: parameters,
                tick: 0,
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }
    }

    [Fact]
    public async Task GetDomainHeadsAsync_ReturnsPerDomainHeadAtOrBeforeCanonicalTick()
    {
        using var store = new InMemoryEventStore();
        var worldId = $"world_heads_{Guid.NewGuid():N}";

        using var payload = JsonDocument.Parse("{}");

        // Establish two domain chains with events at different ticks.
        var world0 = await store.AppendAsync(worldId, Rfc020EventTypes.WorldEvents.Genesis, "World", "World", worldId, payload, 0);
        var language0 = await store.AppendAsync(worldId, "DomainInitialized", "Language", "World", worldId, payload, 0);

        var world5 = await store.AppendAsync(worldId, "WorldTick5", "World", "World", worldId, payload, 5);
        var language2 = await store.AppendAsync(worldId, "LanguageTick2", "Language", "World", worldId, payload, 2);

        var headsAt1 = await store.GetDomainHeadsAsync(worldId, canonicalTick: 1);

        Assert.Contains(headsAt1, h => h.DomainLayer == "World" && h.HeadHash == world0.Hash && h.HeadTick == 0);
        Assert.Contains(headsAt1, h => h.DomainLayer == "Language" && h.HeadHash == language0.Hash && h.HeadTick == 0);

        var headsAt5 = await store.GetDomainHeadsAsync(worldId, canonicalTick: 5);

        var worldHead = headsAt5.Single(h => h.DomainLayer == "World");
        Assert.Equal(world5.Hash, worldHead.HeadHash);
        Assert.Equal(5, worldHead.HeadTick);

        var languageHead = headsAt5.Single(h => h.DomainLayer == "Language");
        Assert.Equal(language2.Hash, languageHead.HeadHash);
        Assert.Equal(2, languageHead.HeadTick);
    }
}
