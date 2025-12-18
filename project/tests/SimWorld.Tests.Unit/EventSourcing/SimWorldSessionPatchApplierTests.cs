using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.EventSourcing;
using SimWorld.Storage;
using IEventStore = SimWorld.Storage.IEventStore;
using Xunit;

namespace SimWorld.Tests.Unit.EventSourcing;

public sealed class SimWorldSessionPatchApplierTests
{
    private sealed class InMemoryEventStore : IEventStore, IDisposable
    {
        private readonly List<WorldEvent> _events = new();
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

        public Task<IReadOnlyList<WorldEvent>> GetEventsAsync(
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

            return Task.FromResult<IReadOnlyList<WorldEvent>>(result);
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

        public Task<IReadOnlyDictionary<string, string>> GetChainHeadsAsync(string worldId, CancellationToken cancellationToken = default)
        {
            if (worldId is null) throw new ArgumentNullException(nameof(worldId));

            cancellationToken.ThrowIfCancellationRequested();

            var events = _events.Where(e => e.WorldId == worldId).ToList();
            if (events.Count == 0)
            {
                return Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>());
            }

            var heads = events
                .GroupBy(e => e.DomainLayer, StringComparer.Ordinal)
                .Select(g => g
                    .OrderByDescending(e => e.Tick)
                    .ThenByDescending(e => e.RecordedAt)
                    .First())
                .Where(e => !string.IsNullOrWhiteSpace(e.Hash))
                .ToDictionary(e => e.DomainLayer, e => e.Hash, StringComparer.Ordinal);

            return Task.FromResult<IReadOnlyDictionary<string, string>>(heads);
        }

        public Task<IReadOnlyList<DomainHead>> GetDomainHeadsAsync(string worldId, long canonicalTick, CancellationToken cancellationToken = default)
        {
            if (worldId is null) throw new ArgumentNullException(nameof(worldId));
            if (canonicalTick < 0) throw new ArgumentOutOfRangeException(nameof(canonicalTick), "Canonical tick must be non-negative.");

            cancellationToken.ThrowIfCancellationRequested();

            var events = _events
                .Where(e => e.WorldId == worldId && e.Tick <= canonicalTick)
                .ToList();

            if (events.Count == 0)
            {
                return Task.FromResult<IReadOnlyList<DomainHead>>(Array.Empty<DomainHead>());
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

            return Task.FromResult<IReadOnlyList<DomainHead>>(heads);
        }

        public async Task<string> ComputeWorldHashAsync(string worldId, CancellationToken cancellationToken = default)
        {
            if (worldId is null) throw new ArgumentNullException(nameof(worldId));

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
    public async Task ApplyAsync_valid_patch_appends_events_and_heads_match()
    {
        using var store = new InMemoryEventStore();
        var worldId = $"world_patch_{Guid.NewGuid():N}";

        using var empty = JsonDocument.Parse("{}");

        var world0 = await store.AppendAsync(worldId, "Genesis", "World", "World", worldId, empty, 0);
        var language0 = await store.AppendAsync(worldId, "DomainInitialized", "Language", "World", worldId, empty, 0);

        var anchorTick = 0L;
        var anchorHeads = await store.GetDomainHeadsAsync(worldId, anchorTick);

        var patchEventTick = 5L;
        var patchEventType = "TestEvent";
        var patchEntityType = "World";
        var patchEntityId = worldId;

        var anchorLanguage = anchorHeads.Single(h => h.DomainLayer == "Language");

        using var patchPayloadDoc = JsonDocument.Parse("{\"x\": 1}");
        var expectedHash = global::Plate.TimeDete.Traceability.HashChain.CanonicalJsonHashComputer.ComputeHash(
            schemaVersion: 1,
            tick: patchEventTick,
            eventType: patchEventType,
            domainLayer: "Language",
            entityType: patchEntityType,
            entityId: patchEntityId,
            payload: patchPayloadDoc,
            previousHash: anchorLanguage.HeadHash);

        var patch = new SimWorldSessionPatch
        {
            SchemaVersion = 1,
            PatchId = Guid.NewGuid(),
            SessionId = Guid.NewGuid(),
            WorldId = worldId,
            Anchor = new SimWorldAnchor
            {
                WorldId = worldId,
                CanonicalTick = anchorTick,
                DomainHeads = anchorHeads
            },
            EndDomainHeads = new List<DomainHead>
            {
                new()
                {
                    DomainLayer = "World",
                    HeadHash = world0.Hash,
                    HeadTick = world0.Tick
                },
                new()
                {
                    DomainLayer = "Language",
                    HeadHash = expectedHash,
                    HeadTick = patchEventTick
                }
            },
            DomainPatches = new List<SimWorldDomainPatch>
            {
                new()
                {
                    DomainLayer = "Language",
                    Events = new List<SimWorldPatchEvent>
                    {
                        new()
                        {
                            SchemaVersion = 1,
                            Tick = patchEventTick,
                            EventType = patchEventType,
                            DomainLayer = "Language",
                            EntityType = patchEntityType,
                            EntityId = patchEntityId,
                            Payload = patchPayloadDoc.RootElement.Clone(),
                            PreviousHash = anchorLanguage.HeadHash,
                            Hash = expectedHash
                        }
                    }
                }
            },
            ExportedAt = DateTimeOffset.UtcNow
        };

        var applier = new SimWorldSessionPatchApplier(store);
        var result = await applier.ApplyAsync(patch);

        Assert.True(result.IsApplied, result.Message);

        var heads = await store.GetChainHeadsAsync(worldId);
        Assert.Equal(expectedHash, heads["Language"]);
        Assert.Equal(world0.Hash, heads["World"]);

        Assert.True(await store.VerifyChainAsync(worldId));
    }

    [Fact]
    public async Task ApplyAsync_fails_when_anchor_heads_do_not_match()
    {
        using var store = new InMemoryEventStore();
        var worldId = $"world_patch_{Guid.NewGuid():N}";

        using var empty = JsonDocument.Parse("{}");

        _ = await store.AppendAsync(worldId, "Genesis", "World", "World", worldId, empty, 0);
        _ = await store.AppendAsync(worldId, "DomainInitialized", "Language", "World", worldId, empty, 0);

        var anchorTick = 0L;
        var anchorHeads = await store.GetDomainHeadsAsync(worldId, anchorTick);

        var tampered = anchorHeads
            .Select(h => h.DomainLayer == "Language"
                ? h with { HeadHash = new string('a', h.HeadHash.Length) }
                : h)
            .ToArray();

        var patch = new SimWorldSessionPatch
        {
            SchemaVersion = 1,
            PatchId = Guid.NewGuid(),
            WorldId = worldId,
            Anchor = new SimWorldAnchor
            {
                WorldId = worldId,
                CanonicalTick = anchorTick,
                DomainHeads = tampered
            },
            EndDomainHeads = anchorHeads,
            DomainPatches = Array.Empty<SimWorldDomainPatch>()
        };

        var applier = new SimWorldSessionPatchApplier(store);
        var result = await applier.ApplyAsync(patch);

        Assert.False(result.IsApplied);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));
    }
}
