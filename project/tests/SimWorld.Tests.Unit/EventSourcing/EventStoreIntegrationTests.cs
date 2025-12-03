using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.EventSourcing;
using Xunit;

namespace SimWorld.Tests.Integration.EventSourcing;

/// <summary>
/// Integration-style tests that exercise EventStore together with its
/// hash computation and VerifyIntegrity pipeline over a repository.
/// </summary>
public class EventStoreIntegrationTests
{
    private sealed class IntegrationEventStoreRepository : IEventStoreRepository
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

        public IList<WorldEvent> Events => _events;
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
    public async Task AppendAndVerify_ValidChain_ReturnsValidResult()
    {
        var repo = new IntegrationEventStoreRepository();
        var store = new EventStore(repo);

        for (var i = 0; i < 5; i++)
        {
            await store.AppendEvent(CreateEvent(i));
        }

        var result = await store.VerifyIntegrity("world_001");

        Assert.True(result.IsValid);
        Assert.Equal(5, result.EventsChecked);
        Assert.Null(result.FirstCorruptedEventId);
    }

    [Fact]
    public async Task AppendAndVerify_TamperedEvent_IsDetected()
    {
        var repo = new IntegrationEventStoreRepository();
        var store = new EventStore(repo);

        for (var i = 0; i < 5; i++)
        {
            await store.AppendEvent(CreateEvent(i));
        }

        // Tamper with the third event's hash to break integrity
        var tampered = repo.Events[2];
        repo.Events[2] = tampered with { Hash = new string('0', 64) };

        var result = await store.VerifyIntegrity("world_001");

        Assert.False(result.IsValid);
        Assert.Equal(repo.Events[2].Id, result.FirstCorruptedEventId);
    }

    [Fact]
    public async Task AppendAndVerify_BrokenLink_IsDetected()
    {
        var repo = new IntegrationEventStoreRepository();
        var store = new EventStore(repo);

        for (var i = 0; i < 5; i++)
        {
            await store.AppendEvent(CreateEvent(i));
        }

        // Break the previous-hash link for the fourth event
        var broken = repo.Events[3];
        repo.Events[3] = broken with { PreviousHash = "invalid_previous_hash" };

        var result = await store.VerifyIntegrity("world_001");

        Assert.False(result.IsValid);
        Assert.Equal(repo.Events[3].Id, result.FirstCorruptedEventId);
    }
}
