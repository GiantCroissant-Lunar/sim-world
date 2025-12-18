using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Verification;
using SimWorld.Core.Verification;
using SimWorld.EventSourcing;
using Xunit;

namespace SimWorld.Tests.Unit.Verification;

public sealed class ChainVerificationServiceTests
{
    private static WorldEvent CreateEvent(
        string id,
        string worldId,
        string domainLayer,
        long tick,
        string? previousHash)
    {
        var payload = JsonDocument.Parse("{\"value\":" + tick + "}");

        var baseEvent = new WorldEvent
        {
            Id = id,
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UnixEpoch,
            EventType = "TestEvent",
            DomainLayer = domainLayer,
            EntityType = "TestEntity",
            EntityId = "1",
            Payload = payload,
            PreviousHash = previousHash,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };

        var hash = HashComputer.ComputeHash(baseEvent, previousHash);
        return baseEvent with { Hash = hash };
    }

    private sealed class FakeEventStore : SimWorld.Storage.IEventStore
    {
        public List<WorldEvent> Events { get; } = new();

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
            System.Threading.CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<WorldEvent>> GetEventsAsync(
            string worldId,
            long? fromTick = null,
            long? toTick = null,
            string? domainLayer = null,
            string? entityType = null,
            string? entityId = null,
            System.Threading.CancellationToken cancellationToken = default)
        {
            IReadOnlyList<WorldEvent> result = Events
                .FindAll(e => string.Equals(e.WorldId, worldId, StringComparison.Ordinal))
                .AsReadOnly();

            return Task.FromResult(result);
        }

        public Task<WorldEvent?> GetLatestEventAsync(
            string worldId,
            string? domainLayer = null,
            System.Threading.CancellationToken cancellationToken = default)
            => Task.FromResult<WorldEvent?>(null);

        public Task<bool> VerifyChainAsync(
            string worldId,
            string? domainLayer = null,
            System.Threading.CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public Task<IReadOnlyDictionary<string, string>> GetChainHeadsAsync(
            string worldId,
            System.Threading.CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>());

        public Task<IReadOnlyList<SimWorld.Storage.DomainHead>> GetDomainHeadsAsync(
            string worldId,
            long canonicalTick,
            System.Threading.CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<SimWorld.Storage.DomainHead>>(Array.Empty<SimWorld.Storage.DomainHead>());

        public Task<string> ComputeWorldHashAsync(
            string worldId,
            System.Threading.CancellationToken cancellationToken = default)
            => Task.FromResult(string.Empty);

        public Task<WorldEvent> CreateGenesisAsync(
            string worldId,
            ulong seed,
            JsonDocument parameters,
            System.Threading.CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    [Fact]
    public async Task VerifyWorldAsync_ReturnsValid_WhenAllChainsValid()
    {
        var store = new FakeEventStore();
        var worldId = $"world_{Guid.NewGuid():N}";

        var worldGenesis = CreateEvent(Guid.NewGuid().ToString("N"), worldId, "World", 0, null);
        var worldE1 = CreateEvent(Guid.NewGuid().ToString("N"), worldId, "World", 1, worldGenesis.Hash);

        var langGenesis = CreateEvent(Guid.NewGuid().ToString("N"), worldId, "Language", 0, null);
        var langE1 = CreateEvent(Guid.NewGuid().ToString("N"), worldId, "Language", 1, langGenesis.Hash);

        store.Events.AddRange(new[] { worldGenesis, worldE1, langGenesis, langE1 });

        var service = new ChainVerificationService(store);

        var result = await service.VerifyWorldAsync(worldId);

        Assert.True(result.IsValid);
        Assert.Equal(4, result.TotalEvents);
        Assert.Equal(4, result.VerifiedEvents);
        Assert.Null(result.FirstInvalidEventId);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public async Task VerifyWorldAsync_ReturnsInvalid_WhenChainBroken()
    {
        var store = new FakeEventStore();
        var worldId = $"world_{Guid.NewGuid():N}";

        var worldGenesis = CreateEvent(Guid.NewGuid().ToString("N"), worldId, "World", 0, null);
        var worldE1 = CreateEvent(Guid.NewGuid().ToString("N"), worldId, "World", 1, worldGenesis.Hash);

        // Corrupt hash on second event
        var corrupted = worldE1 with { Hash = new string('0', 64) };

        store.Events.AddRange(new[] { worldGenesis, corrupted });

        var service = new ChainVerificationService(store);

        var result = await service.VerifyWorldAsync(worldId);

        Assert.False(result.IsValid);
        Assert.Equal(2, result.TotalEvents);
        Assert.True(result.VerifiedEvents >= 1);
        Assert.NotNull(result.ErrorMessage);
    }

    [Fact]
    public async Task VerifyEventAsync_ReturnsTrue_ForValidEvent()
    {
        var store = new FakeEventStore();
        var worldId = $"world_{Guid.NewGuid():N}";

        var genesis = CreateEvent(Guid.NewGuid().ToString("N"), worldId, "World", 0, null);
        var e1 = CreateEvent(Guid.NewGuid().ToString("N"), worldId, "World", 1, genesis.Hash);

        store.Events.AddRange(new[] { genesis, e1 });

        var service = new ChainVerificationService(store);

        var valid = await service.VerifyEventAsync(worldId, e1.Id);

        Assert.True(valid);
    }

    [Fact]
    public async Task VerifyEventAsync_ReturnsFalse_ForTamperedEvent()
    {
        var store = new FakeEventStore();
        var worldId = $"world_{Guid.NewGuid():N}";

        var genesis = CreateEvent(Guid.NewGuid().ToString("N"), worldId, "World", 0, null);
        var e1 = CreateEvent(Guid.NewGuid().ToString("N"), worldId, "World", 1, genesis.Hash);

        // Tamper with hash
        var tampered = e1 with { Hash = new string('f', 64) };

        store.Events.AddRange(new[] { genesis, tampered });

        var service = new ChainVerificationService(store);

        var valid = await service.VerifyEventAsync(worldId, tampered.Id);

        Assert.False(valid);
    }

    [Fact]
    public async Task GetMerkleProofAsync_ReturnsNonEmptyProof_ForValidEvent()
    {
        var store = new FakeEventStore();
        var worldId = $"world_{Guid.NewGuid():N}";

        var worldGenesis = CreateEvent(Guid.NewGuid().ToString("N"), worldId, "World", 0, null);
        var langGenesis = CreateEvent(Guid.NewGuid().ToString("N"), worldId, "Language", 0, null);

        store.Events.AddRange(new[] { worldGenesis, langGenesis });

        var service = new ChainVerificationService(store);

        var proof = await service.GetMerkleProofAsync(worldId, worldGenesis.Id);

        Assert.False(string.IsNullOrWhiteSpace(proof));
        Assert.Contains(worldId, proof);
        Assert.Contains(worldGenesis.Id, proof);
    }
}
