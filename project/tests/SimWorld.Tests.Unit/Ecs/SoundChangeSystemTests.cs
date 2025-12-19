using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Ecs;
using SimWorld.Time;
using Xunit;
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;

namespace SimWorld.Tests.Unit.Ecs;

public sealed class SoundChangeSystemTests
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
        private readonly List<Lexeme> _lexemes;

        public InMemoryLexemeRepository(IEnumerable<Lexeme> lexemes)
        {
            _lexemes = new List<Lexeme>(lexemes);
        }

        public Task<Lexeme?> GetAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult<Lexeme?>(_lexemes.FirstOrDefault(l => l.Id == id));

        public Task<IReadOnlyList<Lexeme>> GetByLanguageAsync(string languageId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Lexeme> result = _lexemes.Where(l => l.LanguageId == languageId).ToList().AsReadOnly();
            return Task.FromResult(result);
        }

        public Task<Lexeme> CreateAsync(Lexeme lexeme, CancellationToken cancellationToken = default)
        {
            _lexemes.Add(lexeme);
            return Task.FromResult(lexeme);
        }

        public Task UpdateAsync(Lexeme lexeme, CancellationToken cancellationToken = default)
        {
            var index = _lexemes.FindIndex(l => l.Id == lexeme.Id);
            if (index >= 0)
            {
                _lexemes[index] = lexeme;
            }
            return Task.CompletedTask;
        }

        public Task UpdateBatchAsync(IReadOnlyList<Lexeme> lexemes, CancellationToken cancellationToken = default)
        {
            foreach (var lexeme in lexemes)
            {
                var index = _lexemes.FindIndex(l => l.Id == lexeme.Id);
                if (index >= 0)
                {
                    _lexemes[index] = lexeme;
                }
            }

            return Task.CompletedTask;
        }

        public IReadOnlyList<Lexeme> Snapshot() => _lexemes.AsReadOnly();
    }

    private sealed class FakeSoundChangeEngine : ISoundChangeEngine
    {
        public string ApplyRule(string input, SoundChangeRule rule) => input + "_X";

        public string ApplyRuleSet(string input, IReadOnlyList<SoundChangeRule> rules) => input + "_X";

        public bool RuleMatches(string input, SoundChangeRule rule) => true;

        public IReadOnlyList<int> GetMatchPositions(string input, SoundChangeRule rule) => Array.Empty<int>();
    }

    private static Lexeme CreateLexeme(string id, string phonology)
    {
        return new Lexeme
        {
            Id = id,
            LanguageId = "lang_sound",
            Gloss = "test",
            SemanticField = SemanticField.Water,
            PartOfSpeech = PartOfSpeech.Noun,
            AbstractPhonology = phonology,
            EtymologyId = null,
            CompoundComponents = null,
            CreatedTick = AbstractionsCanonicalTick.FromLong(0),
            DerivationHistory = Array.Empty<string>(),
            OrthFormIds = Array.Empty<string>(),
            GlyphIds = Array.Empty<string>()
        };
    }

    [Fact]
    public async Task UpdateAsync_emits_SoundShift_event_with_correct_payload()
    {
        using var world = SimulationWorld.Create();
        var store = new RecordingEventStore();
        var clock = new NoOpClock();

        var lex1 = CreateLexeme("lex1", "aa");
        var lex2 = CreateLexeme("lex2", "bb");
        var lexRepo = new InMemoryLexemeRepository(new[] { lex1, lex2 });
        var engine = new FakeSoundChangeEngine();

        var rule = new SoundChangeRule
        {
            Id = "rule1",
            Name = "TestRule",
            Pattern = "a",
            Replacement = "e",
            EnvironmentBefore = null,
            EnvironmentAfter = null,
            RequiredEra = null,
            RequiredFamily = null,
            Probability = 1.0
        };

        Func<CancellationToken, Task<IReadOnlyList<SoundChangeRule>>> rulesProvider =
            _ => Task.FromResult<IReadOnlyList<SoundChangeRule>>(new[] { rule });

        var system = new SoundChangeSystem(
            world,
            store,
            clock,
            lexRepo,
            engine,
            worldId: "world_sound",
            languageId: "lang_sound",
            rulesProvider: rulesProvider);

        await system.UpdateAsync();

        // Verify that lexemes changed as expected
        var updated = lexRepo.Snapshot();
        Assert.All(updated, l => Assert.EndsWith("_X", l.AbstractPhonology));

        // Verify event and payload
        Assert.Single(store.AppendedEvents);
        var evt = store.AppendedEvents[0];
        Assert.Equal("SoundShift", evt.EventType);
        Assert.Equal("Language", evt.DomainLayer);
        Assert.Equal("Language", evt.EntityType);
        Assert.Equal("lang_sound", evt.EntityId);

        var root = evt.Payload.RootElement;
        Assert.Equal("lang_sound", root.GetProperty("languageId").GetString());

        var ruleIds = root.GetProperty("ruleIds").EnumerateArray().Select(e => e.GetString()).ToArray();
        Assert.Contains("rule1", ruleIds);

        var affectedLexemeIds = root.GetProperty("affectedLexemeIds").EnumerateArray().Select(e => e.GetString()).ToArray();
        Assert.Contains("lex1", affectedLexemeIds);
        Assert.Contains("lex2", affectedLexemeIds);

        var examples = root.GetProperty("examples").EnumerateArray().ToArray();
        Assert.Equal(root.GetProperty("exampleCount").GetInt32(), examples.Length);

        var example1 = examples.Single(e => e.GetProperty("lexemeId").GetString() == "lex1");
        Assert.Equal("aa", example1.GetProperty("before").GetString());
        Assert.Equal("aa_X", example1.GetProperty("after").GetString());

        var example2 = examples.Single(e => e.GetProperty("lexemeId").GetString() == "lex2");
        Assert.Equal("bb", example2.GetProperty("before").GetString());
        Assert.Equal("bb_X", example2.GetProperty("after").GetString());
    }
}
