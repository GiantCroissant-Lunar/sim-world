using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.EventSourcing;
using Xunit;

namespace SimWorld.Tests.Unit.EventSourcing;

public class EventStoreTests
{
    private sealed class InMemoryEventStoreRepository : IEventStoreRepository
    {
        private readonly List<WorldEvent> _events = new();

        public Task<WorldEvent?> GetLastEventAsync(string worldId, CancellationToken cancellationToken = default)
        {
            var last = _events.LastOrDefault(e => e.WorldId == worldId);
            return Task.FromResult<WorldEvent?>(last);
        }

        public Task<IReadOnlyList<WorldEvent>> QueryAsync(EventQuery query, CancellationToken cancellationToken = default)
        {
            var result = _events
                .Where(e => e.WorldId == query.WorldId)
                .OrderBy(e => e.Tick)
                .ThenBy(e => e.RecordedAt)
                .ToList()
                .AsReadOnly();

            return Task.FromResult<IReadOnlyList<WorldEvent>>(result);
        }

        public Task<WorldEvent> AppendAsync(WorldEvent @event, CancellationToken cancellationToken = default)
        {
            _events.Add(@event);
            return Task.FromResult(@event);
        }

        public IReadOnlyList<WorldEvent> Events => _events.AsReadOnly();
    }

    private static WorldEvent CreateEvent(long tick)
    {
        var payload = JsonDocument.Parse("{\"value\":42}");

        return new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = "world_001",
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UnixEpoch.AddSeconds(tick),
            EventType = "TestEvent",
            DomainLayer = "World",
            EntityType = "World",
            EntityId = "world_001",
            Payload = payload,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };
    }

    [Fact]
    public async Task AppendEvent_Genesis_HasNullPreviousHashAndNonEmptyHash()
    {
        var repo = new InMemoryEventStoreRepository();
        var store = new EventStore(repo);

        var evt = CreateEvent(0);
        var appended = await store.AppendEvent(evt);

        Assert.Null(appended.PreviousHash);
        Assert.False(string.IsNullOrWhiteSpace(appended.Hash));
        Assert.Equal(64, appended.Hash.Length);
    }

    [Fact]
    public async Task AppendEvent_SecondEvent_ReferencesGenesisHash()
    {
        var repo = new InMemoryEventStoreRepository();
        var store = new EventStore(repo);

        var genesis = await store.AppendEvent(CreateEvent(0));
        var second = await store.AppendEvent(CreateEvent(1));

        Assert.Null(genesis.PreviousHash);
        Assert.Equal(genesis.Hash, second.PreviousHash);
    }

    [Fact]
    public async Task AppendEvent_ConcurrentAppends_MaintainsChainIntegrity()
    {
        var repo = new InMemoryEventStoreRepository();
        var store = new EventStore(repo);

        var tasks = Enumerable.Range(0, 20)
            .Select(i => store.AppendEvent(CreateEvent(i)))
            .ToArray();

        await Task.WhenAll(tasks);

        var ordered = repo.Events
            .OrderBy(e => e.Tick)
            .ThenBy(e => e.RecordedAt)
            .ToList();

        string? expectedPrevious = null;
        foreach (var evt in ordered)
        {
            Assert.Equal(expectedPrevious, evt.PreviousHash);
            var computed = HashComputer.ComputeHash(evt, expectedPrevious);
            Assert.Equal(computed, evt.Hash, ignoreCase: true);
            expectedPrevious = evt.Hash;
        }
    }

    [Fact]
    public void Constructor_Throws_WhenRepositoryIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new EventStore(null!));
    }

    [Fact]
    public async Task AppendEvent_Throws_WhenEventIsNull()
    {
        var repo = new InMemoryEventStoreRepository();
        var store = new EventStore(repo);

        await Assert.ThrowsAsync<ArgumentNullException>(() => store.AppendEvent(null!));
    }

    [Fact]
    public async Task GetLastEvent_Throws_WhenWorldIdIsNull()
    {
        var repo = new InMemoryEventStoreRepository();
        var store = new EventStore(repo);

        await Assert.ThrowsAsync<ArgumentNullException>(() => store.GetLastEvent(null!));
    }

    [Fact]
    public async Task QueryEvents_Throws_WhenQueryIsNull()
    {
        var repo = new InMemoryEventStoreRepository();
        var store = new EventStore(repo);

        await Assert.ThrowsAsync<ArgumentNullException>(() => store.QueryEvents(null!));
    }

    [Fact]
    public async Task VerifyIntegrity_Throws_WhenWorldIdIsNull()
    {
        var repo = new InMemoryEventStoreRepository();
        var store = new EventStore(repo);

        await Assert.ThrowsAsync<ArgumentNullException>(() => store.VerifyIntegrity(null!));
    }

    [Fact]
    public async Task GetLastEvent_ReturnsLastEventForSpecificWorld()
    {
        var repo = new InMemoryEventStoreRepository();
        var store = new EventStore(repo);

        await store.AppendEvent(CreateEvent(0));
        await store.AppendEvent(CreateEvent(1));

        var other1 = CreateEvent(2) with { WorldId = "world_002", EntityId = "world_002" };
        var other2 = CreateEvent(3) with { WorldId = "world_002", EntityId = "world_002" };
        await store.AppendEvent(other1);
        await store.AppendEvent(other2);

        var lastForWorld1 = await store.GetLastEvent("world_001");

        Assert.NotNull(lastForWorld1);
        Assert.Equal("world_001", lastForWorld1!.WorldId);
        Assert.Equal(1, lastForWorld1.Tick);
    }
}
