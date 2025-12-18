using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.EventSourcing;
using SimWorld.Projectors;
using SimWorld.Tests.Oracle.EventSourcing.Fixtures;
using Xunit;

namespace SimWorld.Tests.Oracle.EventSourcing;

[Trait("Category", "Oracle")]
public sealed class EventReplayTests : IClassFixture<EventReplayFixture>
{
    private sealed class InMemoryEventStoreRepository : IEventStoreRepository
    {
        public List<WorldEvent> Events { get; } = new();

        public Task<WorldEvent?> GetLastEventAsync(string worldId, CancellationToken cancellationToken = default)
        {
            var last = Events
                .Where(e => string.Equals(e.WorldId, worldId, StringComparison.Ordinal))
                .OrderByDescending(e => e.Tick)
                .ThenByDescending(e => e.RecordedAt)
                .FirstOrDefault();

            return Task.FromResult<WorldEvent?>(last);
        }

        public Task<IReadOnlyList<WorldEvent>> QueryAsync(EventQuery query, CancellationToken cancellationToken = default)
        {
            if (query is null)
            {
                throw new ArgumentNullException(nameof(query));
            }

            IEnumerable<WorldEvent> filtered = Events
                .Where(e => string.Equals(e.WorldId, query.WorldId, StringComparison.Ordinal))
                .Where(e => !query.FromTick.HasValue || e.Tick >= query.FromTick.Value)
                .Where(e => !query.ToTick.HasValue || e.Tick <= query.ToTick.Value);

            if (!string.IsNullOrWhiteSpace(query.DomainLayer))
            {
                filtered = filtered.Where(e => string.Equals(e.DomainLayer, query.DomainLayer, StringComparison.Ordinal));
            }

            if (!string.IsNullOrWhiteSpace(query.EntityType))
            {
                filtered = filtered.Where(e => string.Equals(e.EntityType, query.EntityType, StringComparison.Ordinal));
            }

            if (!string.IsNullOrWhiteSpace(query.EntityId))
            {
                filtered = filtered.Where(e => string.Equals(e.EntityId, query.EntityId, StringComparison.Ordinal));
            }

            if (query.EventTypes is { Count: > 0 })
            {
                filtered = filtered.Where(e => query.EventTypes.Contains(e.EventType));
            }

            var result = filtered
                .OrderBy(e => e.Tick)
                .ThenBy(e => e.RecordedAt)
                .ToList()
                .AsReadOnly();

            return Task.FromResult<IReadOnlyList<WorldEvent>>(result);
        }

        public Task<WorldEvent> AppendAsync(WorldEvent @event, CancellationToken cancellationToken = default)
        {
            Events.Add(@event);
            return Task.FromResult(@event);
        }
    }

    private readonly EventReplayFixture _fixture;

    public EventReplayTests(EventReplayFixture fixture)
    {
        _fixture = fixture ?? throw new ArgumentNullException(nameof(fixture));
    }

    private static (EventStore store, InMemoryEventStoreRepository repo) CreateEventStore(
        string worldId,
        int seed,
        int eventCount)
    {
        var baseEvents = new List<WorldEvent>(_fixtureStatic.GenerateDeterministicEvents(worldId, seed, eventCount));
        var repo = new InMemoryEventStoreRepository();
        var store = new EventStore(repo);

        foreach (var evt in baseEvents)
        {
            // Let the production EventStore compute hash chain fields.
            store.AppendEvent(evt).GetAwaiter().GetResult();
        }

        return (store, repo);
    }

    // Static indirection so CreateEventStore can be static while still reusing fixture logic.
    private static EventReplayFixture _fixtureStatic = new();

    [Fact]
    public async Task DeterministicSimulation_ProducesBitIdenticalEvents_ForSameSeedAndLength()
    {
        const string worldId = "world_oracle_determinism";
        const int seed = 12345;
        const int eventCount = 10;

        var (store1, repo1) = CreateEventStore(worldId, seed, eventCount);
        var (store2, repo2) = CreateEventStore(worldId, seed, eventCount);

        Assert.Equal(repo1.Events.Count, repo2.Events.Count);

        for (var i = 0; i < repo1.Events.Count; i++)
        {
            var e1 = repo1.Events[i];
            var e2 = repo2.Events[i];

            Assert.Equal(e1.Id, e2.Id);
            Assert.Equal(e1.WorldId, e2.WorldId);
            Assert.Equal(e1.Tick, e2.Tick);
            Assert.Equal(e1.RecordedAt, e2.RecordedAt);
            Assert.Equal(e1.EventType, e2.EventType);
            Assert.Equal(e1.DomainLayer, e2.DomainLayer);
            Assert.Equal(e1.EntityType, e2.EntityType);
            Assert.Equal(e1.EntityId, e2.EntityId);
            Assert.Equal(e1.PreviousHash, e2.PreviousHash);
            Assert.Equal(e1.Hash, e2.Hash);
            Assert.Equal(e1.Payload.RootElement.GetRawText(), e2.Payload.RootElement.GetRawText());
        }

        var result1 = await store1.VerifyIntegrity(worldId);
        var result2 = await store2.VerifyIntegrity(worldId);

        Assert.True(result1.IsValid, result1.Message);
        Assert.True(result2.IsValid, result2.Message);
        Assert.Equal(result1.EventsChecked, result2.EventsChecked);
    }

    [Fact]
    public async Task Replay_ReconstructsSameStateAsDirectApplication()
    {
        const string worldId = "world_oracle_replay";
        const int seed = 54321;
        const int eventCount = 12;

        var (store, repo) = CreateEventStore(worldId, seed, eventCount);
        var engine = new ReplayEngine(store);

        var directProjector = new WorldStateProjector();
        foreach (var evt in repo.Events)
        {
            directProjector.Apply(evt);
        }

        var replayedProjector = new WorldStateProjector();
        await engine.RebuildAsync(worldId, replayedProjector);

        Assert.Equal(directProjector.WorldId, replayedProjector.WorldId);
        Assert.Equal(directProjector.CurrentTick, replayedProjector.CurrentTick);
        Assert.Equal(directProjector.CurrentPhase, replayedProjector.CurrentPhase);
        Assert.Equal(directProjector.CurrentEpochName, replayedProjector.CurrentEpochName);

        var integrity = await store.VerifyIntegrity(worldId);
        Assert.True(integrity.IsValid, integrity.Message);
        Assert.Equal(repo.Events.Count, integrity.EventsChecked);
    }

    [Fact]
    public async Task Replay_IsIdempotent_AcrossMultipleRuns()
    {
        const string worldId = "world_oracle_idempotent";
        const int seed = 999;
        const int eventCount = 8;

        var (store, _) = CreateEventStore(worldId, seed, eventCount);
        var engine = new ReplayEngine(store);

        (string? worldId, long tick, string? phase, string? epoch) SnapshotState(WorldStateProjector p)
            => (p.WorldId, p.CurrentTick, p.CurrentPhase, p.CurrentEpochName);

        var snapshots = new List<(string? worldId, long tick, string? phase, string? epoch)>();

        for (var i = 0; i < 3; i++)
        {
            var projector = new WorldStateProjector();
            await engine.RebuildAsync(worldId, projector);
            snapshots.Add(SnapshotState(projector));
        }

        var first = snapshots[0];
        foreach (var snapshot in snapshots.Skip(1))
        {
            Assert.Equal(first.worldId, snapshot.worldId);
            Assert.Equal(first.tick, snapshot.tick);
            Assert.Equal(first.phase, snapshot.phase);
            Assert.Equal(first.epoch, snapshot.epoch);
        }
    }

    [Fact]
    public async Task SnapshotReplay_MatchesFullReplay()
    {
        const string worldId = "world_oracle_snapshot";
        const int seed = 42;
        const int eventCount = 9;

        var (store, repo) = CreateEventStore(worldId, seed, eventCount);
        var engine = new ReplayEngine(store);

        // Full replay to obtain reference state at final tick.
        var fullProjector = new WorldStateProjector();
        await engine.RebuildAsync(worldId, fullProjector);

        // Choose a snapshot tick in the middle of the sequence.
        var middleEvent = repo.Events[eventCount / 2];
        var snapshotTick = middleEvent.Tick;

        var snapshotProjector = new WorldStateProjector();
        await engine.RebuildAsync(worldId, fromTick: null, toTick: snapshotTick, snapshotProjector);

        // Restore a second projector from the snapshot by copying internal state
        // via reflection, then replay only the tail events.
        var fromSnapshotProjector = new WorldStateProjector();
        CopyProjectorState(snapshotProjector, fromSnapshotProjector);

        await engine.RebuildAsync(worldId, fromTick: snapshotTick + 1, toTick: null, fromSnapshotProjector);

        Assert.Equal(fullProjector.WorldId, fromSnapshotProjector.WorldId);
        Assert.Equal(fullProjector.CurrentTick, fromSnapshotProjector.CurrentTick);
        Assert.Equal(fullProjector.CurrentPhase, fromSnapshotProjector.CurrentPhase);
        Assert.Equal(fullProjector.CurrentEpochName, fromSnapshotProjector.CurrentEpochName);
    }

    [Fact]
    public async Task Replay_LongChain_PreservesHashChainIntegrity()
    {
        const string worldId = "world_oracle_longchain";
        const int seed = 2025;
        const int eventCount = 100;

        var (store, repo) = CreateEventStore(worldId, seed, eventCount);

        Assert.Equal(eventCount, repo.Events.Count);

        var integrity = await store.VerifyIntegrity(worldId);

        Assert.True(integrity.IsValid, integrity.Message);
        Assert.Equal(repo.Events.Count, integrity.EventsChecked);
    }

    [Fact]
    public async Task Replay_MultiDomainEvents_PreservesWorldCausality()
    {
        const string worldId = "world_oracle_multidomain";
        const int seed = 7;
        const int eventCount = 6;

        var baseEvents = new List<WorldEvent>(_fixture.GenerateDeterministicEvents(worldId, seed, eventCount));

        // Inject some language-domain events that should not affect the world-level
        // projector state, but will be present in the stream.
        var languageEvent = new WorldEvent
        {
            Id = "lang_evt_0001",
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = 15,
            RecordedAt = DateTimeOffset.UnixEpoch.AddSeconds(15),
            EventType = "LanguageCreated",
            DomainLayer = "Language",
            EntityType = "Language",
            EntityId = "lang-1",
            Payload = JsonDocument.Parse("{\"Name\":\"TestLanguage\"}"),
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = null,
            SignificanceScore = null
        };

        baseEvents.Add(languageEvent);
        baseEvents.Sort((a, b) => a.Tick.CompareTo(b.Tick));

        var repo = new InMemoryEventStoreRepository();
        var store = new EventStore(repo);

        foreach (var evt in baseEvents)
        {
            await store.AppendEvent(evt);
        }

        var engine = new ReplayEngine(store);

        var projector = new WorldStateProjector();
        await engine.RebuildAsync(worldId, projector);

        // Ensure that the final tick matches the last world event, and that the
        // language event did not disrupt ordering or world state projection.
        var lastWorldEvent = repo.Events
            .Where(e => e.DomainLayer == "World")
            .OrderBy(e => e.Tick)
            .Last();

        Assert.Equal(lastWorldEvent.Tick, projector.CurrentTick);
        Assert.Equal(worldId, projector.WorldId);

        var integrity = await store.VerifyIntegrity(worldId);
        Assert.True(integrity.IsValid, integrity.Message);
        Assert.Equal(repo.Events.Count, integrity.EventsChecked);
    }

    private static void CopyProjectorState(WorldStateProjector source, WorldStateProjector target)
    {
        if (source is null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        if (target is null)
        {
            throw new ArgumentNullException(nameof(target));
        }

        var type = typeof(WorldStateProjector);
        foreach (var propertyName in new[] { "WorldId", "CurrentTick", "CurrentPhase", "CurrentEpochName" })
        {
            var property = type.GetProperty(
                propertyName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                           ?? throw new InvalidOperationException($"Property '{propertyName}' not found on WorldStateProjector.");

            var value = property.GetValue(source);
            var setter = property.GetSetMethod(nonPublic: true)
                         ?? throw new InvalidOperationException($"Property '{propertyName}' does not have a set accessor.");

            setter.Invoke(target, new[] { value });
        }
    }
}
