using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Ecs;
using SimWorld.Time;
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;
using SimWorld.Language.Abstractions.Models;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs;

public sealed class LanguageEvolutionSystemTests
{
    private sealed class NoOpEventStore : IEventStore
    {
        public Task<WorldEvent> AppendEvent(WorldEvent @event, CancellationToken cancellationToken = default)
            => Task.FromResult(@event);

        public Task<WorldEvent?> GetLastEvent(string worldId, CancellationToken cancellationToken = default)
            => Task.FromResult<WorldEvent?>(null);

        public Task<IReadOnlyList<WorldEvent>> QueryEvents(EventQuery query, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<WorldEvent>>(Array.Empty<WorldEvent>());

        public Task<HashChainVerificationResult> VerifyIntegrity(string worldId, CancellationToken cancellationToken = default)
            => Task.FromResult(new HashChainVerificationResult { WorldId = worldId, IsValid = true, EventsChecked = 0 });
    }

    private sealed class NoOpClock : ICanonicalClock
    {
        public CanonicalTick CurrentTick { get; private set; } = new(0);

        public EpochMarker CurrentEpoch { get; private set; } = new()
        {
            Name = "Test",
            StartTick = new CanonicalTick(0),
            EndTickExclusive = null
        };

        public void Advance(long ticks = 1)
        {
            CurrentTick = CurrentTick + ticks;
        }
    }

    private sealed class RecordingSystem : BaseSystem
    {
        private readonly string _name;
        private readonly List<string> _log;

        public RecordingSystem(string name, SimulationWorld world, IEventStore eventStore, ICanonicalClock clock, List<string> log)
            : base(world, eventStore, clock)
        {
            _name = name;
            _log = log;
        }

        public override Task UpdateAsync(CancellationToken cancellationToken = default)
        {
            _log.Add(_name);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task UpdateAsync_executes_inner_systems_in_order()
    {
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();
        var log = new List<string>();

        var first = new RecordingSystem("first", world, store, clock, log);
        var second = new RecordingSystem("second", world, store, clock, log);

        var orchestrator = new LanguageEvolutionSystem(world, store, clock, new BaseSystem[] { first, second });

        await orchestrator.UpdateAsync();

        Assert.Equal(new[] { "first", "second" }, log);
    }

    [Fact]
    public async Task UpdateAsync_honors_cancellation_token()
    {
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();
        var log = new List<string>();

        // First system records, second should never run when cancellation is requested.
        var first = new RecordingSystem("first", world, store, clock, log);
        var second = new RecordingSystem("second", world, store, clock, log);

        var orchestrator = new LanguageEvolutionSystem(world, store, clock, new BaseSystem[] { first, second });

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => orchestrator.UpdateAsync(cts.Token));
        Assert.Empty(log);
    }

    private static LanguageModel CreateLanguage()
    {
        return new LanguageModel
        {
            Id = "lang_test",
            Name = "Test Language",
            Family = "TestFamily",
            ParentLanguageId = null,
            BranchTick = AbstractionsCanonicalTick.FromLong(0),
            Phonemes = new PhonemeInventory
            {
                Consonants = new[] { "p" },
                Vowels = new[] { "a" },
                Diphthongs = Array.Empty<string>()
            },
            SyllableTemplates = new[]
            {
                new SyllableTemplate
                {
                    Pattern = "CV",
                    Weight = 1.0
                }
            },
            LexemeIds = Array.Empty<string>(),
            ScriptIds = Array.Empty<string>(),
            CultureId = "culture_test",
            Status = LanguageStatus.Living
        };
    }

    [Fact]
    public async Task EvolveLanguageAsync_executes_inner_systems_via_UpdateAsync()
    {
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();
        var log = new List<string>();

        var first = new RecordingSystem("first", world, store, clock, log);
        var second = new RecordingSystem("second", world, store, clock, log);

        var orchestrator = new LanguageEvolutionSystem(world, store, clock, new BaseSystem[] { first, second });

        var language = CreateLanguage();
        var context = new WorldContext { WorldId = "world_test" };

        await orchestrator.EvolveLanguageAsync(language, context, tick: 10);

        Assert.Equal(new[] { "first", "second" }, log);
    }

    [Fact]
    public async Task EvolveLanguageAsync_honors_cancellation_token()
    {
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();
        var log = new List<string>();

        var first = new RecordingSystem("first", world, store, clock, log);
        var second = new RecordingSystem("second", world, store, clock, log);

        var orchestrator = new LanguageEvolutionSystem(world, store, clock, new BaseSystem[] { first, second });

        var language = CreateLanguage();
        var context = new WorldContext { WorldId = "world_test" };

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => orchestrator.EvolveLanguageAsync(language, context, tick: 10, cts.Token));
        Assert.Empty(log);
    }
}
