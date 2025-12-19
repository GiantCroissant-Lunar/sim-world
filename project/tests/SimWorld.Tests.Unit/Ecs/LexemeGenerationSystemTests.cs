using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Language.Abstractions;
using SimWorld.Ecs;
using SimWorld.Time;
using Xunit;
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;

namespace SimWorld.Tests.Unit.Ecs;

public sealed class LexemeGenerationSystemTests
{
    private sealed class RecordingEventStore : IEventStore
    {
        public List<WorldEvent> AppendedEvents { get; } = new();

        public Task<WorldEvent> AppendEvent(WorldEvent @event, CancellationToken cancellationToken = default)
        {
            AppendedEvents.Add(@event);
            return Task.FromResult(@event);
        }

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

        public void Advance(long ticks = 1) => CurrentTick = CurrentTick + ticks;
    }

    private sealed class InMemoryLexemeRepository : ILexemeRepository
    {
        private readonly List<Lexeme> _lexemes = new();

        public IReadOnlyList<Lexeme> Lexemes => _lexemes.AsReadOnly();

        public Task<Lexeme?> GetAsync(string id, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyList<Lexeme>> GetByLanguageAsync(string languageId, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<Lexeme> CreateAsync(Lexeme lexeme, CancellationToken cancellationToken = default)
        {
            _lexemes.Add(lexeme);
            return Task.FromResult(lexeme);
        }

        public Task UpdateAsync(Lexeme lexeme, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task UpdateBatchAsync(IReadOnlyList<Lexeme> lexemes, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }

    private static Lexeme CreateParentLexeme(string id)
    {
        return new Lexeme
        {
            Id = id,
            LanguageId = "lang_test",
            Gloss = "river",
            SemanticField = SemanticField.Water,
            PartOfSpeech = PartOfSpeech.Noun,
            AbstractPhonology = "riv",
            EtymologyId = null,
            CompoundComponents = null,
            CreatedTick = AbstractionsCanonicalTick.FromLong(0),
            DerivationHistory = Array.Empty<string>(),
            OrthFormIds = Array.Empty<string>(),
            GlyphIds = Array.Empty<string>()
        };
    }

    [Fact]
    public async Task CreateDerivedLexemeAsync_creates_lexeme_and_emits_event()
    {
        using var world = SimulationWorld.Create();
        var store = new RecordingEventStore();
        var clock = new NoOpClock();
        var repo = new InMemoryLexemeRepository();

        var system = new LexemeGenerationSystem(world, store, clock, repo, "world_lex", "lang_test");

        var parent = CreateParentLexeme("lex_parent");
        var derived = await system.CreateDerivedLexemeAsync(parent, "riv_new", tick: 42);

        Assert.Equal("lang_test", derived.LanguageId);
        Assert.Equal(parent.Gloss, derived.Gloss);
        Assert.Equal(parent.SemanticField, derived.SemanticField);
        Assert.Equal(parent.PartOfSpeech, derived.PartOfSpeech);
        Assert.Equal("riv_new", derived.AbstractPhonology);
        Assert.Equal(parent.Id, derived.EtymologyId);
        Assert.Equal(42, derived.CreatedTick.Value);

        Assert.Single(repo.Lexemes);
        Assert.Equal(derived.Id, repo.Lexemes[0].Id);

        Assert.Single(store.AppendedEvents);
        var evt = store.AppendedEvents[0];
        Assert.Equal("LexemeCreated", evt.EventType);
        Assert.Equal("Language", evt.DomainLayer);
        Assert.Equal("Lexeme", evt.EntityType);
        Assert.Equal(derived.Id, evt.EntityId);

        var root = evt.Payload.RootElement;
        Assert.Equal("lang_test", root.GetProperty("languageId").GetString());
        Assert.Equal("river", root.GetProperty("gloss").GetString());
        Assert.Equal("riv_new", root.GetProperty("abstractPhonology").GetString());
        Assert.Equal("Water", root.GetProperty("semanticField").GetString());
        Assert.Equal("Derived", root.GetProperty("creationType").GetString());
        Assert.Equal(0, root.GetProperty("compoundComponents").GetArrayLength());
    }

    [Fact]
    public async Task CreateCompoundLexemeAsync_creates_compound_and_emits_event()
    {
        using var world = SimulationWorld.Create();
        var store = new RecordingEventStore();
        var clock = new NoOpClock();
        var repo = new InMemoryLexemeRepository();

        var system = new LexemeGenerationSystem(world, store, clock, repo, "world_lex", "lang_test");

        var comp1 = CreateParentLexeme("lex_a");
        var comp2 = CreateParentLexeme("lex_b");

        var compound = await system.CreateCompoundLexemeAsync(new[] { comp1, comp2 }, tick: 100);

        Assert.Equal("lang_test", compound.LanguageId);
        Assert.Equal("river-river", compound.Gloss);
        Assert.Null(compound.EtymologyId);
        Assert.NotNull(compound.CompoundComponents);
        Assert.Equal(2, compound.CompoundComponents!.Count);
        Assert.Contains("lex_a", compound.CompoundComponents);
        Assert.Contains("lex_b", compound.CompoundComponents);
        Assert.Equal(100, compound.CreatedTick.Value);

        Assert.Single(repo.Lexemes);
        Assert.Equal(compound.Id, repo.Lexemes[0].Id);

        Assert.Single(store.AppendedEvents);
        var evt = store.AppendedEvents[0];
        Assert.Equal("LexemeCreated", evt.EventType);
        Assert.Equal("Language", evt.DomainLayer);
        Assert.Equal("Lexeme", evt.EntityType);
        Assert.Equal(compound.Id, evt.EntityId);

        var root = evt.Payload.RootElement;
        Assert.Equal("lang_test", root.GetProperty("languageId").GetString());
        Assert.Equal("river-river", root.GetProperty("gloss").GetString());
        Assert.Equal("Compound", root.GetProperty("creationType").GetString());

        var components = root.GetProperty("compoundComponents").EnumerateArray().Select(e => e.GetString()).ToArray();
        Assert.Contains("lex_a", components);
        Assert.Contains("lex_b", components);
    }

    [Fact]
    public async Task CreateDerivedLexemeAsync_throws_when_tick_negative()
    {
        using var world = SimulationWorld.Create();
        var store = new RecordingEventStore();
        var clock = new NoOpClock();
        var repo = new InMemoryLexemeRepository();

        var system = new LexemeGenerationSystem(world, store, clock, repo, "world_lex", "lang_test");

        var parent = CreateParentLexeme("lex_parent");

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => system.CreateDerivedLexemeAsync(parent, "riv_new", tick: -1));
    }

    [Fact]
    public async Task CreateCompoundLexemeAsync_throws_when_tick_negative()
    {
        using var world = SimulationWorld.Create();
        var store = new RecordingEventStore();
        var clock = new NoOpClock();
        var repo = new InMemoryLexemeRepository();

        var system = new LexemeGenerationSystem(world, store, clock, repo, "world_lex", "lang_test");

        var comp1 = CreateParentLexeme("lex_a");
        var comp2 = CreateParentLexeme("lex_b");

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => system.CreateCompoundLexemeAsync(new[] { comp1, comp2 }, tick: -1));
    }

    [Fact]
    public async Task CreateDerivedLexemeAsync_throws_when_parent_language_mismatch()
    {
        using var world = SimulationWorld.Create();
        var store = new RecordingEventStore();
        var clock = new NoOpClock();
        var repo = new InMemoryLexemeRepository();

        // System configured for a different language than the parent lexeme.
        var system = new LexemeGenerationSystem(world, store, clock, repo, "world_lex", "lang_other");

        var parent = CreateParentLexeme("lex_parent");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => system.CreateDerivedLexemeAsync(parent, "riv_new", tick: 42));
    }

    [Fact]
    public async Task CreateCompoundLexemeAsync_throws_when_component_language_mismatch()
    {
        using var world = SimulationWorld.Create();
        var store = new RecordingEventStore();
        var clock = new NoOpClock();
        var repo = new InMemoryLexemeRepository();

        // System configured for a different language than the components.
        var system = new LexemeGenerationSystem(world, store, clock, repo, "world_lex", "lang_other");

        var comp1 = CreateParentLexeme("lex_a");
        var comp2 = CreateParentLexeme("lex_b");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => system.CreateCompoundLexemeAsync(new[] { comp1, comp2 }, tick: 100));
    }
}
